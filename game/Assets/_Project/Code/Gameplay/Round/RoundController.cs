using System;
using System.Collections.Generic;
using CanapRena.Core;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>
    /// Match and round state in pure simulation: spawns, countdown, last one alive wins, sudden death by rings,
    /// match score (first to N). Knows only the GameplayWorld public API and ITerrain; presentation listens to
    /// <see cref="IRoundEventSink"/>.
    /// Host order each fixed step: if <see cref="AcceptsInput"/>, SetCommand for each player; world.Step(dt); round.Step(dt).
    /// The controller never steps the world. Out of the round = not Alive (Falling counts: a fall is a death) or removed.
    /// No allocation per step, deterministic.
    /// </summary>
    public sealed class RoundController
    {
        const double Tolerance = 1e-3; // accumulated float dt: 50 s must not be reached at 49.9999

        readonly GameplayWorld _world;
        ITerrain Terrain => _world.Terrain;
        readonly RoundTuning _tuning;
        readonly IRoundEventSink _events;

        int[] _ids = Array.Empty<int>();
        Vector3[] _spawns = Array.Empty<Vector3>();
        Vector3[] _spawnFacings = Array.Empty<Vector3>();
        bool _hasYaws;
        int[] _rings = Array.Empty<int>();
        int[] _scores = Array.Empty<int>();

        // Draft (optional, see ConfigureDraft)
        readonly DraftService _draftService = new DraftService();
        IReadOnlyList<AugmentationDefinition> _draftCandidates;
        IReadOnlyList<SynergyRule> _draftRules;
        IDraftChooser _draftChooser = new FirstCardChooser();
        int _draftSeed;
        PlayerDraft[] _drafts = Array.Empty<PlayerDraft>();
        bool[] _draftManual = Array.Empty<bool>();

        double _phaseTime;
        double _roundTime;
        double _suddenDeathTime;
        int _nextAnnounce;
        int _nextCollapse;
        int _aliveToEnd;
        int _initialParticipants;

        public RoundPhase Phase { get; private set; }
        /// <summary>1-based, 0 before StartMatch. Draws count as rounds.</summary>
        public int RoundNumber { get; private set; }
        /// <summary>Seconds in the current phase.</summary>
        public float PhaseTime => (float)_phaseTime;
        /// <summary>Seconds of fight (Active + SuddenDeath) in the current round.</summary>
        public float RoundTime => (float)_roundTime;
        /// <summary>Winner of the last finished round, -1 for a draw or no round finished.</summary>
        public int LastRoundWinnerId { get; private set; } = -1;
        /// <summary>-1 until the match is won (or nobody is left).</summary>
        public int MatchWinnerId { get; private set; } = -1;
        public int RingsCollapsed => _nextCollapse;
        public int RingCount => _rings.Length;
        public int RoundsToWin => Mathf.Max(1, _tuning.roundsToWin);
        /// <summary>False during the countdown and after the match: the host sends empty commands.</summary>
        public bool AcceptsInput => Phase == RoundPhase.Active || Phase == RoundPhase.SuddenDeath || Phase == RoundPhase.RoundEnd;

        /// <summary>Seconds left before the draft auto-choice (0 outside the Draft phase).</summary>
        public float DraftTimeLeft => Phase == RoundPhase.Draft ? Mathf.Max(0f, _tuning.draftTimeout - (float)_phaseTime) : 0f;

        public RoundController(GameplayWorld world, RoundTuning tuning, IRoundEventSink events = null)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _tuning = tuning != null ? tuning : throw new ArgumentNullException(nameof(tuning));
            _events = events;
        }

        /// <summary>
        /// Enables the draft between rounds: cards are drawn from candidates (registry.All), seeded by matchSeed.
        /// Without this call (or with RoundTuning.draftEnabled false, or no candidate) there is no Draft phase.
        /// chooser = auto choice strategy (default: first card).
        /// </summary>
        public void ConfigureDraft(IReadOnlyList<AugmentationDefinition> candidates, int matchSeed, IDraftChooser chooser = null,
            IReadOnlyList<SynergyRule> rules = null)
        {
            _draftCandidates = candidates;
            _draftSeed = matchSeed;
            _draftChooser = chooser ?? new FirstCardChooser();
            _draftRules = rules;
        }

        /// <summary>Manual players wait for ChooseDraftCard (until the timeout); others are auto-chosen as the draft opens.</summary>
        public void SetDraftManual(int playerId, bool manual)
        {
            if (playerId < 0) return;
            if (playerId >= _draftManual.Length) Array.Resize(ref _draftManual, playerId + 1);
            _draftManual[playerId] = manual;
        }

        /// <summary>Draft of a player for the current (or last) draft phase; null if none.</summary>
        public PlayerDraft GetDraft(int playerId)
        {
            for (int i = 0; i < _ids.Length && i < _drafts.Length; i++)
                if (_ids[i] == playerId) return _drafts[i];
            return null;
        }

        /// <summary>Picks card index 0-2 for the player during the Draft phase. False if not drafting, already chosen or bad index.</summary>
        public bool ChooseDraftCard(int playerId, int index)
        {
            if (Phase != RoundPhase.Draft) return false;
            var draft = GetDraft(playerId);
            if (draft == null || draft.HasChosen || index < 0 || index >= draft.Cards.Count) return false;
            var p = _world.GetPlayer(playerId);
            if (p == null || p.IsRemoved) return false;
            ApplyChoice(draft, p, index);
            return true;
        }

        /// <summary>Rounds won by a player id (0 if unknown).</summary>
        public int GetScore(int playerId) => playerId >= 0 && playerId < _scores.Length ? _scores[playerId] : 0;

        /// <summary>
        /// Starts a match and the first round. ids[i] spawns on spawns[i] (modulo if fewer spawns). The spawn's y is replaced
        /// by the ground height when the terrain gives one. collapseRings: ring indices in collapse order (ArenaMap.CollapseRings);
        /// null = every ring from the border down to a 4 x 4 island, outside in. Copies its inputs.
        /// </summary>
        public void StartMatch(IReadOnlyList<Vector3> spawnPositions, IReadOnlyList<int> playerIds, IReadOnlyList<int> collapseRings = null,
            IReadOnlyList<float> spawnYawsDegrees = null)
        {
            if (spawnPositions == null || spawnPositions.Count == 0) throw new ArgumentException("RoundController: no spawn", nameof(spawnPositions));
            if (playerIds == null || playerIds.Count == 0) throw new ArgumentException("RoundController: no player", nameof(playerIds));
            _spawns = new Vector3[spawnPositions.Count];
            for (int i = 0; i < _spawns.Length; i++) _spawns[i] = spawnPositions[i];
            // Yaw in degrees, 0 = +Z, clockwise seen from above (+X = 90). Missing entries: facing kept.
            _hasYaws = spawnYawsDegrees != null;
            _spawnFacings = new Vector3[_spawns.Length];
            for (int i = 0; i < _spawnFacings.Length; i++)
            {
                if (spawnYawsDegrees == null || i >= spawnYawsDegrees.Count) { _spawnFacings[i] = Vector3.zero; continue; }
                float yaw = spawnYawsDegrees[i] * Mathf.Deg2Rad;
                _spawnFacings[i] = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            }
            _ids = new int[playerIds.Count];
            int maxId = 0;
            for (int i = 0; i < _ids.Length; i++)
            {
                _ids[i] = playerIds[i];
                if (_ids[i] > maxId) maxId = _ids[i];
            }
            _scores = new int[maxId + 1];
            _rings = BuildRings(collapseRings);
            _initialParticipants = CountParticipants();
            RoundNumber = 0;
            MatchWinnerId = -1;
            LastRoundWinnerId = -1;
            BeginRound();
        }

        public void Step(float dt)
        {
            if (Phase == RoundPhase.Idle || Phase == RoundPhase.MatchEnd || dt <= 0f) return;
            _phaseTime += dt;
            switch (Phase)
            {
                case RoundPhase.Countdown:
                    if (Reached(_phaseTime, _tuning.countdownDuration)) BeginActive();
                    break;
                case RoundPhase.Active:
                case RoundPhase.SuddenDeath:
                    if (CheckRoundEnd()) break;
                    _roundTime += dt;
                    // Hard cap (end of the sudden death): more than one player still in the game = nobody scores.
                    if (_aliveToEnd >= 1 && _tuning.hardCapSeconds > 0f && Reached(_roundTime, _tuning.hardCapSeconds))
                    {
                        EndRoundDrawn();
                        break;
                    }
                    if (Phase == RoundPhase.Active && Reached(_roundTime, _tuning.suddenDeathStart)) BeginSuddenDeath();
                    else if (Phase == RoundPhase.SuddenDeath) _suddenDeathTime += dt;
                    if (Phase == RoundPhase.SuddenDeath) StepRings();
                    break;
                case RoundPhase.RoundEnd:
                    if (Reached(_phaseTime, _tuning.roundEndPause)) NextRound();
                    break;
                case RoundPhase.Draft:
                    StepDraft();
                    break;
            }
        }

        void BeginRound()
        {
            RoundNumber++;
            _world.ClearProjectiles();
            Terrain?.Reset();
            for (int i = 0; i < _ids.Length; i++)
            {
                var player = _world.GetPlayer(_ids[i]);
                if (player == null || player.IsRemoved) continue;
                int s = i % _spawns.Length;
                Vector3 spawn = _spawns[s];
                if (Terrain != null && Terrain.TryGetGroundHeight(spawn.x, spawn.z, out float y)) spawn.y = y;
                if (_hasYaws) player.ResetForRound(spawn, _spawnFacings[s]);
                else player.ResetForRound(spawn);
            }
            _roundTime = 0;
            _suddenDeathTime = 0;
            _nextAnnounce = 0;
            _nextCollapse = 0;
            SetPhase(RoundPhase.Countdown);
            Emit(new RoundEvent(RoundEventKind.RoundStarted, RoundNumber));
            if (_tuning.countdownDuration <= 0f) BeginActive();
        }

        void BeginActive()
        {
            SetPhase(RoundPhase.Active);
            // Alone from the start (solo test or everybody else left): the round ends only when nobody is left.
            _aliveToEnd = CountParticipants() >= 2 ? 1 : 0;
            Emit(new RoundEvent(RoundEventKind.RoundGo, RoundNumber));
        }

        void BeginSuddenDeath()
        {
            _phaseTime = 0;
            Phase = RoundPhase.SuddenDeath;
            _suddenDeathTime = Math.Max(0.0, _roundTime - _tuning.suddenDeathStart);
            Emit(new RoundEvent(RoundEventKind.SuddenDeathStarted, RoundNumber, roundTime: RoundTime));
        }

        void StepRings()
        {
            while (_nextAnnounce < _rings.Length && Reached(_suddenDeathTime, _nextAnnounce * _tuning.ringInterval))
            {
                Emit(new RoundEvent(RoundEventKind.RingAnnounced, RoundNumber, ring: _rings[_nextAnnounce],
                    delay: _tuning.ringAnnounceLead, roundTime: RoundTime));
                _nextAnnounce++;
            }
            while (_nextCollapse < _nextAnnounce
                   && Reached(_suddenDeathTime, _nextCollapse * _tuning.ringInterval + _tuning.ringAnnounceLead))
            {
                int k = _rings[_nextCollapse];
                int cells = Terrain != null ? Terrain.CollapseRing(k) : 0;
                _nextCollapse++;
                Emit(new RoundEvent(RoundEventKind.RingCollapsed, RoundNumber, ring: k, cells: cells, roundTime: RoundTime));
            }
        }

        bool CheckRoundEnd()
        {
            int alive = 0;
            int last = -1;
            for (int i = 0; i < _ids.Length; i++)
            {
                var p = _world.GetPlayer(_ids[i]);
                if (p == null || p.IsRemoved || p.State != PlayerLifeState.Alive) continue;
                alive++;
                last = _ids[i];
            }
            if (alive > _aliveToEnd) return false;
            if (alive == 1)
            {
                LastRoundWinnerId = last;
                _scores[last]++;
                Emit(new RoundEvent(RoundEventKind.RoundWon, RoundNumber, last, roundTime: RoundTime));
                if (_scores[last] >= RoundsToWin)
                {
                    EndMatch(last);
                    return true;
                }
            }
            else
            {
                EndRoundDrawn();
                return true;
            }
            SetPhase(RoundPhase.RoundEnd);
            return true;
        }

        void EndRoundDrawn()
        {
            LastRoundWinnerId = -1;
            Emit(new RoundEvent(RoundEventKind.RoundDrawn, RoundNumber, roundTime: RoundTime));
            SetPhase(RoundPhase.RoundEnd);
        }

        void NextRound()
        {
            // Everybody else left the game: nobody to play against, the match is over.
            if (_initialParticipants >= 2 && CountParticipants() < 2)
            {
                EndMatch(SoleParticipant());
                return;
            }
            if (DraftActive) BeginDraft();
            else BeginRound();
        }

        bool DraftActive => _tuning.draftEnabled && _draftCandidates != null && _draftCandidates.Count > 0;

        void BeginDraft()
        {
            SetPhase(RoundPhase.Draft);
            if (_drafts.Length != _ids.Length)
            {
                _drafts = new PlayerDraft[_ids.Length];
                for (int i = 0; i < _drafts.Length; i++) _drafts[i] = new PlayerDraft();
            }
            for (int i = 0; i < _ids.Length; i++)
            {
                int id = _ids[i];
                var draft = _drafts[i];
                var p = _world.GetPlayer(id);
                draft.Reset(id, id < _draftManual.Length && _draftManual[id]);
                if (p == null || p.IsRemoved) continue;
                _draftService.Draw(_draftCandidates, p.Loadout, DraftRandom.Derive(_draftSeed, RoundNumber, id),
                    _tuning.draftExcludedRarityIds, _draftRules, draft.CardList);
            }
            Emit(new RoundEvent(RoundEventKind.DraftOpened, RoundNumber));
            for (int i = 0; i < _ids.Length; i++)
            {
                var draft = _drafts[i];
                var p = _world.GetPlayer(_ids[i]);
                if (p == null || p.IsRemoved || draft.Manual || draft.Cards.Count == 0) continue;
                AutoChoose(draft, p);
            }
        }

        void StepDraft()
        {
            if (Reached(_phaseTime, _tuning.draftTimeout))
            {
                for (int i = 0; i < _ids.Length; i++)
                {
                    var draft = _drafts[i];
                    var p = _world.GetPlayer(_ids[i]);
                    if (p == null || p.IsRemoved || draft.HasChosen || draft.Cards.Count == 0) continue;
                    AutoChoose(draft, p);
                }
            }
            for (int i = 0; i < _ids.Length; i++)
            {
                var draft = _drafts[i];
                var p = _world.GetPlayer(_ids[i]);
                if (p == null || p.IsRemoved || draft.HasChosen || draft.Cards.Count == 0) continue;
                return; // somebody still has to choose
            }
            // Everybody else left during the draft: the match is over.
            if (_initialParticipants >= 2 && CountParticipants() < 2)
            {
                EndMatch(SoleParticipant());
                return;
            }
            BeginRound();
        }

        void AutoChoose(PlayerDraft draft, PlayerSimulation player)
        {
            int index = _draftChooser.Choose(draft.PlayerId, draft.Cards, RoundNumber);
            if (index < 0 || index >= draft.Cards.Count) index = 0;
            ApplyChoice(draft, player, index);
        }

        void ApplyChoice(PlayerDraft draft, PlayerSimulation player, int index)
        {
            draft.ChosenIndex = index;
            var card = draft.Cards[index];
            player.Loadout.Acquire(card);
            Emit(new RoundEvent(RoundEventKind.DraftCardChosen, RoundNumber, draft.PlayerId, cardIndex: index, augmentationId: card.id));
        }

        void EndMatch(int winnerId)
        {
            MatchWinnerId = winnerId;
            SetPhase(RoundPhase.MatchEnd);
            Emit(new RoundEvent(RoundEventKind.MatchWon, RoundNumber, winnerId));
        }

        int CountParticipants()
        {
            int n = 0;
            for (int i = 0; i < _ids.Length; i++)
            {
                var p = _world.GetPlayer(_ids[i]);
                if (p != null && !p.IsRemoved) n++;
            }
            return n;
        }

        int SoleParticipant()
        {
            for (int i = 0; i < _ids.Length; i++)
            {
                var p = _world.GetPlayer(_ids[i]);
                if (p != null && !p.IsRemoved) return _ids[i];
            }
            return -1;
        }

        int[] BuildRings(IReadOnlyList<int> given)
        {
            if (given != null)
            {
                var copy = new int[given.Count];
                for (int i = 0; i < copy.Length; i++) copy[i] = given[i];
                return copy;
            }
            if (Terrain == null) return Array.Empty<int>();
            int count = Mathf.Max(0, (Mathf.Min(Terrain.Width, Terrain.Depth) - 4) / 2);
            var rings = new int[count];
            for (int k = 0; k < count; k++) rings[k] = k;
            return rings;
        }

        void SetPhase(RoundPhase phase)
        {
            Phase = phase;
            _phaseTime = 0;
            // Burns and zones only advance while fighting (Revue 4 point 8).
            _world.HazardsEnabled = phase == RoundPhase.Active || phase == RoundPhase.SuddenDeath;
        }

        static bool Reached(double time, float threshold) => time + Tolerance >= threshold;

        void Emit(in RoundEvent e) => _events?.OnRoundEvent(e);
    }
}
