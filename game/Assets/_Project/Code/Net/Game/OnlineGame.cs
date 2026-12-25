using System;
using System.Collections.Generic;
using CanapRena.AI;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Match;
using CanapRena.Match.Lobby;
using CanapRena.Net.Play;
using CanapRena.Net.Session;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CanapRena.Net.Game
{
    /// <summary>
    /// Ties a session to the real game: loads the match scene when the host launches, makes its steps, brings back what the screen may show.
    /// Lives from the lobby to the end of the session, across scenes. No screen here.
    /// </summary>
    public sealed class OnlineGame : MonoBehaviour
    {
        sealed class Driver : MatchDriver
        {
            readonly OnlineGame _game;
            public Driver(OnlineGame game) => _game = game;
            public override int Seed => _game.Session.Recipe.Seed;
            public override void FillRoster(LobbyRoster roster, string[] labels) => _game.FillRoster(roster, labels);
            public override void Begin(MatchHost host, GameplayWorldHost world, RoundController round, RoundTuning tuning, int humans) => _game.Begin(host, world, round, tuning, humans);
            public override void Step(float seconds) => _game.Step();
            public override void Choose(int playerId, ChoiceCommand choice) => _game._choices[playerId] = choice;
            public override bool Hold(in RoundEvent e) { if (_game._gate == null) return false; _game._gate.OnRoundEvent(e); return true; }
            public override void AskPause(bool on) => _game.Session.SetPause(on);
            public override void AskReturn() => _game.Session.ReturnToLobby(); // the host decides, the others wait for it
            public override void SceneClosed() => _game.SceneClosed();
        }

        readonly ChoiceCommand[] _choices = new ChoiceCommand[SessionRoster.MaxPlayers];
        int[] _devices = { LobbyRoster.KeyboardDevice };
        GameplayWorldHost _world;
        EventGate _gate;
        MatchSimulation _built; // waits for the first pictures before it is announced
        int _calmFrames;
        float _builtAt;
        bool _changingScene;

        public NetSession Session { get; private set; }
        /// <summary>Tests and development: gives the commands in place of the devices.</summary>
        public Action<MatchSimulation, MatchInput[]> Fingers;
        /// <summary>Rehearsals: changes the match before its first step, in the same way on every computer.</summary>
        public Action<GameplayWorld, int> Prepare;
        readonly MatchInput[] _fingers = new MatchInput[SessionRoster.MaxPlayers];

        /// <param name="devices">Device of each player of this computer, in order (LobbyRoster.KeyboardDevice or a gamepad id).</param>
        public static OnlineGame Begin(NetSession session, params int[] devices)
        {
            var go = new GameObject("OnlineGame");
            DontDestroyOnLoad(go);
            var game = go.AddComponent<OnlineGame>();
            game.Session = session;
            if (devices.Length > 0) game._devices = devices;
            session.Launching += game.LoadMatch;
            session.Noticed += game.Heard;
            session.BackInLobby += game.LeaveMatch;
            session.Closed += r => game.LeaveMatch();
            Application.runInBackground = true; // the others go on while this window is not in front
            return game;
        }

        /// <summary>To call when the players of this computer change in the lobby.</summary>
        public void SetDevices(params int[] devices) { _devices = devices; Session.SetLocalPlayers(devices.Length); }

        void Update()
        {
            SayWhenReady();
            Session.Update(Time.realtimeSinceStartupAsDouble);
            if (Session.Phase == SessionPhase.Playing && !Session.Paused && Time.timeScale > 0f) Time.timeScale = Session.Match.Speed;
        }

        void OnDestroy()
        {
            LeaveMatch();
            Session?.Dispose();
        }

        void LoadMatch()
        {
            var recipe = Session.Recipe;
            MatchSettings.MapId = recipe.MapId;
            MatchSettings.BotCount = recipe.Bots;
            MatchSettings.EventsEnabled = recipe.Events;
            MatchSettings.TargetScore = recipe.TargetScore;
            MatchSettings.KitEnabled = true;
            _world = null;
            _gate = null;
            _built = null;
            Array.Clear(_choices, 0, _choices.Length);
            _changingScene = true;
            MatchDriver.Current = new Driver(this);
            SceneManager.LoadScene(MenuSession.MatchScene);
        }

        void FillRoster(LobbyRoster roster, string[] labels)
        {
            _changingScene = false;
            for (int i = 0; i < Session.Players.Count; i++)
            {
                var seat = Session.Players[i];
                bool here = seat.Peer == Session.LocalPeer;
                roster.TryJoin(here && seat.Local < _devices.Length ? _devices[seat.Local] : MatchDriver.RemoteDevice - i, out int slot);
                roster.SetColor(slot, seat.Color); // only the seats before it hold one: always free
                labels[i] = seat.Name;
            }
        }

        void Begin(MatchHost host, GameplayWorldHost world, RoundController round, RoundTuning tuning, int humans)
        {
            _world = world;
            var catalog = MatchFactory.Catalog(tuning, null, world, host, world.World.Ground);
            var bots = new BotBrain[world.World.Players.Count];
            for (int i = 0; i < bots.Length; i++)
            {
                catalog.AddShared(world.World.GetPlayer(i).Tuning, "player " + i); // the scene may give each its own, without a name
                if (i >= humans) bots[i] = new BotBrain(Session.Recipe.Seed + 104729 * (i + 1));
            }
            Prepare?.Invoke(world.World, Session.Recipe.Seed);
            _gate = new EventGate(world.Tell, host.TellRoundEvent, world.Tell, world.Tell);
            world.EventRelay = _gate;
            world.AugmentationRelay = _gate;
            _built = new MatchSimulation(world.World, round, bots, Session.Recipe.Seed, Time.fixedDeltaTime, catalog);
            _calmFrames = 0;
            _builtAt = Time.realtimeSinceStartup;
        }

        // The first pictures of an arena can take a second or two: the others wait for them, or the first presses would be lost.
        void SayWhenReady()
        {
            if (_built == null) return;
            _calmFrames = Time.unscaledDeltaTime < 0.1f ? _calmFrames + 1 : 0;
            if (_calmFrames < 5 && Time.realtimeSinceStartup - _builtAt < 5f) return;
            var match = _built;
            _built = null;
            Session.MatchReady(match, _gate);
        }

        void Step()
        {
            if (Session.Phase != SessionPhase.Playing || _world == null) return;
            var match = Session.Match;
            if (Fingers != null) Fingers(match.Run.Match, _fingers);
            for (int p = 0; p < Session.Players.Count; p++)
            {
                if (Session.Players[p].Peer != Session.LocalPeer) continue;
                var input = Fingers != null ? _fingers[p] : new MatchInput { Command = _world.ReadCommandOf(p), Choice = _choices[p] };
                _choices[p] = default;
                match.Press(p, input);
            }
            Session.FixedStep(Time.realtimeSinceStartupAsDouble);
            for (int i = 0; i < match.Run.Match.PlayerCount; i++)
            {
                var jump = match.Run.TakeJump(i);
                if (jump.sqrMagnitude > 1e-6f) _world.Soften(i, jump);
                if (match.Run.Match.World.GetPlayer(i).IsRemoved) _world.Hide(i);
            }
        }

        void Heard(SessionNotice notice)
        {
            if (notice.Kind == NoticeKind.Paused) Time.timeScale = 0f;
            else if (notice.Kind == NoticeKind.Resumed) Time.timeScale = 1f;
        }

        // Back in the lobby, or the session is over: the scene of the match is closed by whoever shows the next screen.
        void LeaveMatch()
        {
            Time.timeScale = 1f;
            _gate = null;
            if (_world != null) _world.Stepper = _ => { }; // the picture stays still until the scene changes
            _world = null;
            _built = null;
            if (MatchDriver.Current is Driver) MatchDriver.Current = null;
        }

        // The player quit the match on their own (pause menu): the others are told.
        void SceneClosed()
        {
            if (_changingScene || Session.Phase != SessionPhase.Playing && Session.Phase != SessionPhase.Loading) return;
            Session.Leave();
        }
    }
}
