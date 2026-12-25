using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CanapRena.AI;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Net.Game;
using CanapRena.Net.Play;
using CanapRena.Net.Session;
using CanapRena.Net.Transport;
using UnityEngine;

namespace CanapRena.Net.Dev
{
    /// <summary>
    /// Several real copies of the game on one computer, without Steam and without hands (asked by the command line only):
    ///   -netHost 47001 -netComputers 2    opens a session on 127.0.0.1 and launches once this many computers are there
    ///   -netJoin 47001                    joins it
    ///   -netPlayers 2                     players of this copy        -netTarget 1   rounds to win       -netMap RUE   -netBots 1
    ///   -netBad 50,0.02                   delay (ms, one way) and losses added to what this copy sends
    ///   -netReport file                   what happened, one line per fact; the copy quits when it is back in the lobby
    ///   -netBuild 5                       cards on each of the three spells of everybody from the start (the same number for every copy)
    ///   -netMatches 2                     matches in a row before that
    /// </summary>
    public sealed class NetRehearsal : MonoBehaviour
    {
        NetSession _session;
        BadWeather _line;
        BotBrain[] _brains;
        DraftRandom _rng;
        MatchSimulation _played;
        readonly List<string> _report = new List<string>();
        readonly List<float> _frames = new List<float>();
        readonly HashSet<string> _seen = new HashSet<string>(); // rarities and meta cards met in this match
        int _turn, _computers, _matches, _lastPrint, _filled, _stalls, _overTick = int.MaxValue;
        float _over = -1f, _longest;
        bool _host, _paused, _done;

        static string Arg(string name)
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        static int Number(string name, int otherwise) => int.TryParse(Arg(name), out int v) ? v : otherwise;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Arg("-netHost") == null && Arg("-netJoin") == null) return;
            var go = new GameObject("NetRehearsal");
            DontDestroyOnLoad(go);
            go.AddComponent<NetRehearsal>();
        }

        void Start()
        {
            int port = Number("-netHost", 0), players = Number("-netPlayers", 1);
            _host = port > 0;
            _computers = Number("-netComputers", 2);
            _line = new BadWeather(new LocalLoop(port), Environment.TickCount);
            var bad = (Arg("-netBad") ?? "0,0").Split(',');
            _line.Delay = double.Parse(bad[0], CultureInfo.InvariantCulture) / 1000;
            _line.Jitter = _line.Delay / 3;
            _line.Loss = double.Parse(bad[1], CultureInfo.InvariantCulture);
            string build = Application.buildGUID;
            _session = _host ? NetSession.Create(_line, build, "Hôte", players) : NetSession.Join(_line, new PeerId((ulong)Number("-netJoin", 0)), build, "Invité " + _line.Local, players);
            if (_host) _session.SetOptions(new LobbyOptions { MapId = Arg("-netMap") ?? "RUE", Bots = Number("-netBots", 0), Events = true, TargetScore = Number("-netTarget", 1) });
            _session.Noticed += n => Say($"notice {n.Kind} {n.Name}");
            _session.Closed += r => { Say("closed " + r); Finish(); };
            _session.BackInLobby += () =>
            {
                Say("back in lobby");
                if (--_matches <= 0) { Finish(); return; }
                _over = -1f; _overTick = int.MaxValue; _lastPrint = 0; // the scene of the lobby again, then another match
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            };
            _matches = Number("-netMatches", 1);
            var game = OnlineGame.Begin(_session);
            game.Fingers = Play;
            int cards = Number("-netBuild", 0);
            if (cards > 0) game.Prepare = (world, seed) => 
            {
                Say("build " + LoadedBuild.Give(world, seed, cards, _turn++) + " cards");
                Say("spells " + string.Join(" ", world.Players.SelectMany(p => Enumerable.Range(0, 3).Select(s => p.Kit.Spell(s).id))));
            };
        }

        void Say(string fact) => _report.Add(Time.realtimeSinceStartup.ToString("0.00", CultureInfo.InvariantCulture) + " " + fact);

        // Bot heads at the end of human arms: what they decide goes through the network like a real press.
        void Play(MatchSimulation match, MatchInput[] into)
        {
            if (match != _played)
            {
                _played = match;
                _brains = new BotBrain[SessionRoster.MaxPlayers];
                for (int i = 0; i < _brains.Length; i++) _brains[i] = new BotBrain(1000 * (_session.LocalPeer + 1) + i);
                _rng = new DraftRandom(DraftRandom.Derive(5, _session.LocalPeer, 0));
                Say("first step");
            }
            for (int p = 0; p < _session.Players.Count; p++)
            {
                into[p] = default;
                if (_session.Players[p].Peer != _session.LocalPeer) continue;
                into[p].Command = _brains[p].Think(match.World, match.Round, match.World.GetPlayer(p), match.StepSeconds);
                into[p].Choice = Choose(match.Round, p);
            }
        }

        ChoiceCommand Choose(RoundController round, int id)
        {
            if (_rng.NextInt(40) != 0) return default;
            if (round.Phase == RoundPhase.Vote) return new ChoiceCommand(ChoiceKind.Vote, _rng.NextInt(4));
            if (round.Phase == RoundPhase.Draft && round.RoundRarityId != null) _seen.Add(round.RoundRarityId);
            var draft = round.Phase == RoundPhase.Draft ? round.GetDraft(id) : null;
            if (draft == null) return default;
            if (draft.Step == DraftStep.Carrier || draft.Step == DraftStep.SpellSlot) return new ChoiceCommand(ChoiceKind.Carrier, 1 + _rng.NextInt(Carriers.Count - 1));
            for (int i = 0; i < draft.Cards.Count; i++) // the cards that change the draft itself are rare: always taken here
                if (!draft.HasChosen && draft.Cards[i].meta != MetaCardKind.None) { _seen.Add(draft.Cards[i].id); return new ChoiceCommand(ChoiceKind.Offer, i); }
            return _rng.NextInt(4) == 0 ? new ChoiceCommand(ChoiceKind.Reroll) : new ChoiceCommand(ChoiceKind.Offer, _rng.NextInt(3));
        }

        void Update()
        {
            if (_done) return;
            if (Time.realtimeSinceStartup > Number("-netLimit", 600)) { Say("too long"); Finish(); return; }
            if (_session.Phase == SessionPhase.Lobby)
            {
                if (!_host && !_session.Roster.Computers[_session.LocalPeer].Ready) _session.SetReady(true);
                if (_host && _session.Roster.ComputerCount == _computers && _session.CanLaunch) { Say("launch"); _session.Launch(Environment.TickCount); }
            }
            if (_session.Phase != SessionPhase.Playing) return;
            var run = _session.Match.Run;
            if (run.Tick > 100) { _frames.Add(Time.unscaledDeltaTime); _longest = Mathf.Max(_longest, Time.unscaledDeltaTime); }
            int print = run.LastFingerprintTick;
            if (print > _lastPrint && run.TryFingerprint(print, out ulong hash)) { _lastPrint = print; _report.Add($"print {print} {hash:X16}"); }
            if (_host && !_paused && run.Tick > 600) { _paused = true; _session.SetPause(true); StartCoroutine(ResumeSoon()); }
            // the podium stays a moment, then the host takes everybody back
            int filled = _session.Match.FilledInputs, stalls = _session.Match.Stalls;
            if (filled != _filled || stalls != _stalls) { Say($"step {run.Tick}: filled {filled} stalls {stalls} last frame {Time.unscaledDeltaTime * 1000:0}ms speed {_session.Match.Speed:0.00}"); _filled = filled; _stalls = stalls; }
            if (run.Match.Round.Phase != RoundPhase.MatchEnd) _overTick = int.MaxValue;
            else if (_overTick == int.MaxValue) _overTick = run.Tick;
            bool over = run.Certain >= _overTick; // a guess may see the end too early
            if (over && _over < 0f) { _over = Time.realtimeSinceStartup; Stats(); }
            if (over && _session.IsHost && Time.realtimeSinceStartup > _over + 3f) _session.ReturnToLobby();
        }

        System.Collections.IEnumerator ResumeSoon()
        {
            yield return new WaitForSecondsRealtime(2f);
            _session.SetPause(false);
        }

        void Stats()
        {
            var m = _session.Match;
            var r = m.Run;
            _frames.Sort();
            Say("met " + string.Join(" ", _seen));
            _seen.Clear();
            Say("cards " + string.Join(" ", Enumerable.Range(0, r.Match.PlayerCount).Select(i => Enumerable.Range(4, 3).Sum(c => r.Match.World.GetPlayer(i).Kit.PlacesUsed((Carrier)c)))));
            Say("podium " + string.Join(" ", Enumerable.Range(0, r.Match.PlayerCount).Select(i => r.Match.Round.GetScore(i))));
            Say($"steps {r.Tick} rollbacks {r.Rollbacks} deepest {r.DeepestRollback} delay {m.InputDelay} stalls {m.Stalls} filled {m.FilledInputs} differences {m.Differences} statesSent {m.StatesSent} statesTaken {m.StatesTaken} "
                + $"KBs {_line.SentBytes / 1024.0 / Math.Max(1, r.Tick * 0.02):0.0} frame99 {(_frames.Count > 0 ? _frames[(int)(_frames.Count * 0.99f)] * 1000 : 0):0.0}ms longest {_longest * 1000:0}ms");
        }

        void Finish()
        {
            if (_done) return;
            _done = true;
            string file = Arg("-netReport");
            if (file != null) File.WriteAllLines(file, _report);
            Application.Quit();
        }
    }
}
