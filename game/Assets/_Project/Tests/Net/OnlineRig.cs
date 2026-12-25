using System;
using System.Collections.Generic;
using CanapRena.Gameplay;
using CanapRena.Net.Dev;
using CanapRena.Net.Play;
using CanapRena.Net.Session;
using CanapRena.Net.Transport;
using UnityEngine;

namespace CanapRena.Tests.Net
{
    public struct Weather { public double Delay, Jitter, Loss; public static Weather Of(int ms, double loss) => new Weather { Delay = ms / 1000.0, Jitter = ms / 3000.0, Loss = loss }; }

    /// <summary>One "computer" of the online tests: its session, its bad line, its own clock, and scripted fingers for its players.</summary>
    public sealed class TestComputer
    {
        public readonly NetSession Session;
        public readonly BadWeather Line;
        public readonly List<string> Told = new List<string>();      // round events, as the screen hears them
        public readonly List<string> Notices = new List<string>();
        public readonly Dictionary<int, ulong> Prints = new Dictionary<int, ulong>();
        public readonly HashSet<ChoiceKind> Chosen = new HashSet<ChoiceKind>();
        public int Effects, Launches, BackInLobby;
        public CloseReason Closed;
        public bool AutoLoad = true;
        /// <summary>Cards on each spell of everybody from the start.</summary>
        public int Build;
        /// <summary>One win is enough for the crown, so that a vote surely takes place.</summary>
        public bool EarlyCrown;
        public int MostObjects;
        /// <summary>The steps at which the host decided in the place of a player, one entry per input.</summary>
        public readonly List<int> FilledAt = new List<int>();
        /// <summary>The step at which the first fight began (after the draft and the countdown).</summary>
        public int FightFrom = -1;
        ScriptedPlayers _fingers;
        readonly MatchInput[] _inputs = new MatchInput[4];
        readonly int _seed;
        double _nextStep;
        /// <summary>Breaks this computer's match on purpose, once, at this step.</summary>
        public int BreakAt = -1;

        public TestComputer(NetSession session, BadWeather line, int seed)
        {
            Session = session; Line = line; _seed = seed;
            session.Launching += () => { Launches++; if (AutoLoad) Load(); };
            session.Noticed += n => Notices.Add(n.Kind + " " + n.Name);
            session.Closed += r => Closed = r;
            session.BackInLobby += () => BackInLobby++;
        }

        public void Load()
        {
            Told.Clear();
            Prints.Clear();
            FilledAt.Clear();
            FightFrom = -1;
            _fingers = new ScriptedPlayers(Session.Recipe.Humans, _seed);
            var gate = new EventGate(e => Effects++, e => Told.Add($"{e.Kind} {e.Round} {e.PlayerId} {e.Ring} {e.CardIndex} {e.AugmentationId} {e.OtherId} {e.Amount}"));
            var tuning = RiggedMatch.Data<RoundTuning>("ROUND_TUNING_DEFAULT");
            if (EarlyCrown) { string name = tuning.name; tuning = UnityEngine.Object.Instantiate(tuning); tuning.name = name; tuning.crownWinsMulti = tuning.crownMinRound = 1; }
            var match = MatchFactory.Create(Session.Recipe, RiggedMatch.Data<PlayerTuning>("PLAYER_TUNING_DEFAULT"), tuning, RiggedMatch.Dt, gate, gate);
            if (Build > 0) LoadedBuild.Give(match.World, Session.Recipe.Seed, Build);
            Session.MatchReady(match, gate);
        }

        public MatchSimulation Match => Session.Match?.Run.Match;

        public void Frame(double now)
        {
            Session.Update(now);
            if (Session.Phase != SessionPhase.Playing) { _nextStep = now; return; }
            for (int guard = 0; now >= _nextStep && guard < 4 && Session.Phase == SessionPhase.Playing; guard++)
            {
                _fingers.Play(Match, _inputs);
                for (int p = 0; p < Session.Players.Count; p++)
                {
                    if (Session.Players[p].Peer != Session.LocalPeer) continue;
                    if (_inputs[p].Choice.Kind != ChoiceKind.None) Chosen.Add(_inputs[p].Choice.Kind);
                    Session.Match.Press(p, _inputs[p]);
                }
                Session.FixedStep(now);
                var run = Session.Match.Run;
                while (FilledAt.Count < Session.Match.FilledInputs) FilledAt.Add(run.Tick);
                if (FightFrom < 0 && Match.Round.AcceptsInput) FightFrom = run.Tick;
                MostObjects = Math.Max(MostObjects, Match.World.Projectiles.Count);
                if (BreakAt >= 0 && run.Tick >= BreakAt) { BreakAt = -1; run.WriteCertain(out int tick); run.ReadCertain(tick, run.Match.Write()); } // the state of another step
                int print = run.LastFingerprintTick;
                if (print >= 0 && run.TryFingerprint(print, out ulong hash)) Prints[print] = hash;
                _nextStep += RiggedMatch.Dt / Session.Match.Speed;
            }
        }
    }

    /// <summary>Several computers and a virtual clock: minutes of match in seconds, always the same.</summary>
    public sealed class OnlineRig : IDisposable
    {
        public readonly MemoryNetwork Network = new MemoryNetwork();
        public readonly List<TestComputer> Computers = new List<TestComputer>();
        public double Now = 1;
        /// <summary>For the computers added after.</summary>
        public int Build;
        readonly Weather _weather;

        public OnlineRig(Weather weather) => _weather = weather;

        public TestComputer Add(int localPlayers = 1, string build = "same", string name = null)
        {
            int i = Computers.Count;
            var line = new BadWeather(Network.Join((ulong)(101 + i)), 40 + i) { Delay = _weather.Delay, Jitter = _weather.Jitter, Loss = _weather.Loss, Double = _weather.Loss };
            name = name ?? "P" + (i + 1);
            var session = i == 0 ? NetSession.Create(line, build, name, localPlayers) : NetSession.Join(line, new PeerId(101), build, name, localPlayers);
            var c = new TestComputer(session, line, 900 + 50 * i) { Build = Build };
            Computers.Add(c);
            return c;
        }

        public void Run(double seconds) { double end = Now + seconds; while (Now < end) Tick(); }

        public bool Until(Func<bool> done, double seconds)
        {
            for (double end = Now + seconds; Now < end;) { if (done()) return true; Tick(); }
            return done();
        }

        void Tick()
        {
            Now += 1 / 100.0;
            for (int i = 0; i < Computers.Count; i++) Computers[i].Frame(Now + i * 0.003); // not in step with each other
        }

        public void Dispose() { foreach (var c in Computers) c.Session.Dispose(); }
    }
}
