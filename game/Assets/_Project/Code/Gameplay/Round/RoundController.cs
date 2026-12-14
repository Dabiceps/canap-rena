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
        int[] _rerolls = Array.Empty<int>();       // by player id: rerolls left
        int[] _rerollsUsed = Array.Empty<int>();   // by player id, this match (seeds the next reroll)
        int[] _bonusCards = Array.Empty<int>();    // by player id: prime cards for the next offer
        int _firstEliminated = -1;                 // first player out of the current round (4 cards at the draft)

        // Crown (GDD 5)
        int[] _streak = Array.Empty<int>();        // by player id: rounds won in a row
        bool _votePending;
        readonly List<VoteCard> _voteCards = new List<VoteCard>(4);
        readonly List<AugmentationDefinition> _voteDefs = new List<AugmentationDefinition>(4);
        int[] _votes = Array.Empty<int>();         // by player id: card index, -1 = none
        int[] _voteCounts = new int[8];
        bool _voteResolved;
        double _voteResolvedAt;
        readonly List<AugmentationDefinition> _scratch = new List<AugmentationDefinition>(16);
        readonly List<AugmentationDefinition> _scratchMalus = new List<AugmentationDefinition>(16);
        readonly List<AugmentationDefinition> _expired = new List<AugmentationDefinition>(4);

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

        /// <summary>Player holding the crown (won enough rounds in a row), -1 = nobody.</summary>
        public int CrownHolder { get; private set; } = -1;
        /// <summary>The 4 cards of the current (or last) vote; empty before the first vote.</summary>
        public IReadOnlyList<VoteCard> VoteCards => _voteCards;
        /// <summary>Seconds left to vote (0 outside the Vote phase and once the result is out).</summary>
        public float VoteTimeLeft => Phase == RoundPhase.Vote && !_voteResolved ? Mathf.Max(0f, _tuning.voteDuration - (float)_phaseTime) : 0f;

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

        /// <summary>Rounds won in a row by a player (the crown counter).</summary>
        public int GetStreak(int playerId) => playerId >= 0 && playerId < _streak.Length ? _streak[playerId] : 0;

        /// <summary>
        /// Votes (or changes the vote) for card cardIndex during the Vote phase, until the result. Ignored outside the phase,
        /// for the crown holder, for a player who left, or for a bad index.
        /// </summary>
        public void CastVote(int voterId, int cardIndex)
        {
            if (Phase != RoundPhase.Vote || _voteResolved || voterId == CrownHolder) return;
            if (cardIndex < 0 || cardIndex >= _voteCards.Count || voterId < 0 || voterId >= _votes.Length) return;
            var p = _world.GetPlayer(voterId);
            if (p == null || p.IsRemoved) return;
            _votes[voterId] = cardIndex;
            Emit(new RoundEvent(RoundEventKind.VoteCast, RoundNumber, voterId, cardIndex: cardIndex));
        }

        /// <summary>Card index the player voted for, -1 = none.</summary>
        public int GetVoteOf(int voterId) => voterId >= 0 && voterId < _votes.Length ? _votes[voterId] : -1;

        public int RerollsLeft(int playerId) => playerId >= 0 && playerId < _rerolls.Length ? _rerolls[playerId] : 0;

        /// <summary>
        /// Spends one reroll: the offer is replaced by another one with no card in common with the old one (same size).
        /// False (nothing spent) outside the Draft phase, once chosen, without reroll, or if no other card exists.
        /// </summary>
        public bool TryReroll(int playerId)
        {
            if (Phase != RoundPhase.Draft || RerollsLeft(playerId) <= 0) return false;
            var draft = GetDraft(playerId);
            var p = _world.GetPlayer(playerId);
            if (draft == null || draft.HasChosen || draft.Cards.Count == 0 || p == null || p.IsRemoved) return false;
            _scratch.Clear();
            for (int i = 0; i < draft.Cards.Count; i++) _scratch.Add(draft.Cards[i]);
            int count = _scratch.Count;
            _rerollsUsed[playerId]++;
            ulong seed = DraftRandom.Derive(_draftSeed ^ (0x2545F491 * _rerollsUsed[playerId]), RoundNumber, playerId);
            _draftService.DrawByRarity(_draftCandidates, p.Loadout, seed, _tuning.draftExcludedRarityIds, _draftRules, draft.CardList,
                count, _tuning.BandFor(RoundNumber), _tuning.rarityTiers, GuaranteedRarity(), _scratch);
            if (draft.CardList.Count == 0)
            {
                // Nothing else to offer: keep the old offer, spend nothing.
                for (int i = 0; i < _scratch.Count; i++) draft.CardList.Add(_scratch[i]);
                return false;
            }
            _rerolls[playerId]--;
            Emit(new RoundEvent(RoundEventKind.Rerolled, RoundNumber, playerId));
            return true;
        }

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
            _streak = new int[maxId + 1];
            _votes = new int[maxId + 1];
            _rerolls = new int[maxId + 1];
            _rerollsUsed = new int[maxId + 1];
            _bonusCards = new int[maxId + 1];
            for (int i = 0; i < _ids.Length; i++)
            {
                _rerolls[_ids[i]] = _tuning.rerollsPerMatch;
                _votes[_ids[i]] = -1;
            }
            CrownHolder = -1;
            _votePending = false;
            _voteCards.Clear();
            _voteDefs.Clear();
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
                case RoundPhase.Vote:
                    StepVote();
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
            _firstEliminated = -1;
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
            int firstStamp = int.MaxValue;
            int firstId = -1;
            for (int i = 0; i < _ids.Length; i++)
            {
                var p = _world.GetPlayer(_ids[i]);
                if (p == null || p.IsRemoved) continue;
                if (p.State != PlayerLifeState.Alive)
                {
                    // First out in time (death order), not the lowest id.
                    if (_firstEliminated < 0 && p.DeathStamp >= 0 && p.DeathStamp < firstStamp)
                    {
                        firstStamp = p.DeathStamp;
                        firstId = _ids[i];
                    }
                    continue;
                }
                alive++;
                last = _ids[i];
            }
            if (_firstEliminated < 0) _firstEliminated = firstId;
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
                ResolveRoundOutcome(last);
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
            ResolveRoundOutcome(-1);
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
            if (_votePending && BeginVote()) return;
            _votePending = false;
            AfterVote();
        }

        void AfterVote()
        {
            if (DraftActive) BeginDraft();
            else BeginRound();
        }

        bool DraftActive => _tuning.draftEnabled && _draftCandidates != null && _draftCandidates.Count > 0;

        string GuaranteedRarity() =>
            _tuning.prismaticRound > 0 && RoundNumber == _tuning.prismaticRound && !string.IsNullOrEmpty(_tuning.prismaticRarityId)
                ? _tuning.prismaticRarityId : null;

        /// <summary>Hard cap of an offer (the HUD lays out 4 cards per row). Provisional decision, see DECISIONS.md.</summary>
        public const int MaxOfferCards = 4;

        void BeginDraft()
        {
            SetPhase(RoundPhase.Draft);
            if (_drafts.Length != _ids.Length)
            {
                _drafts = new PlayerDraft[_ids.Length];
                for (int i = 0; i < _drafts.Length; i++) _drafts[i] = new PlayerDraft();
            }
            string guaranteed = GuaranteedRarity();
            var band = _tuning.BandFor(RoundNumber);
            if (guaranteed != null) Emit(new RoundEvent(RoundEventKind.PrismaticRound, RoundNumber));
            for (int i = 0; i < _ids.Length; i++)
            {
                int id = _ids[i];
                var draft = _drafts[i];
                var p = _world.GetPlayer(id);
                draft.Reset(id, id < _draftManual.Length && _draftManual[id]);
                if (p == null || p.IsRemoved) continue;
                // 3 cards, +1 for the first player out of the round, +1 per prime (GDD 3.4, 5.6).
                // The first out and the prime add up to one extra card at most; the offer is capped (the HUD shows 4 per row).
                int extra = Mathf.Min(1, (id == _firstEliminated ? _tuning.firstEliminatedBonusCards : 0) + _bonusCards[id]);
                int count = Mathf.Min(MaxOfferCards, _tuning.cardsPerOffer + extra);
                _bonusCards[id] = 0;
                _draftService.DrawByRarity(_draftCandidates, p.Loadout, DraftRandom.Derive(_draftSeed, RoundNumber, id),
                    _tuning.draftExcludedRarityIds, _draftRules, draft.CardList, count, band, _tuning.rarityTiers, guaranteed);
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

        // ---- Crown, malus, prime (GDD 5) -----------------------------------------------------------------------------------

        // A round ended (winner = -1 for a draw): prime, streaks, malus expiry, crown lost or awarded, vote pending.
        void ResolveRoundOutcome(int winner)
        {
            int holder = CrownHolder;
            if (holder >= 0 && holder != winner)
            {
                var h = _world.GetPlayer(holder);
                if (h != null && !h.IsRemoved && h.State != PlayerLifeState.Alive)
                {
                    int killer = h.LastAttackerId;
                    var k = killer >= 0 && killer != holder ? _world.GetPlayer(killer) : null;
                    if (k != null && !k.IsRemoved && killer < _rerolls.Length)
                    {
                        _rerolls[killer] += _tuning.primeRerolls;
                        _bonusCards[killer] += _tuning.primeBonusCards;
                        Emit(new RoundEvent(RoundEventKind.PrimeAwarded, RoundNumber, killer, otherId: holder));
                    }
                }
            }
            for (int i = 0; i < _ids.Length; i++)
            {
                int id = _ids[i];
                _streak[id] = id == winner ? _streak[id] + 1 : 0;
                var p = _world.GetPlayer(id);
                if (p == null || p.IsRemoved) continue;
                _expired.Clear();
                p.Loadout.EndRound(id == winner, _expired);
                for (int e = 0; e < _expired.Count; e++)
                    Emit(new RoundEvent(RoundEventKind.MalusExpired, RoundNumber, id, augmentationId: _expired[e].id));
            }
            if (holder >= 0 && holder != winner)
            {
                CrownHolder = -1;
                Emit(new RoundEvent(RoundEventKind.CrownLost, RoundNumber, holder));
            }
            _votePending = false;
            if (winner >= 0 && RoundNumber >= _tuning.crownMinRound && _streak[winner] >= _tuning.CrownThreshold(_initialParticipants))
            {
                if (CrownHolder != winner)
                {
                    CrownHolder = winner;
                    Emit(new RoundEvent(RoundEventKind.CrownAwarded, RoundNumber, winner));
                }
                _votePending = true;
            }
        }

        static int TierRank(RarityDefinition rarity, IReadOnlyList<string> tiers)
        {
            if (tiers != null)
                for (int i = 0; i < tiers.Count; i++)
                    if (string.Equals(tiers[i], rarity.id, StringComparison.Ordinal)) return i;
            return tiers != null ? tiers.Count : 0; // outside the tiers (fusion): above all
        }

        // True when the Vote phase opened. False (nothing to vote on, nobody to vote) = straight to the draft.
        bool BeginVote()
        {
            _votePending = false;
            var holder = CrownHolder >= 0 ? _world.GetPlayer(CrownHolder) : null;
            if (holder == null || holder.IsRemoved || _draftCandidates == null) return false;
            int voters = 0;
            for (int i = 0; i < _ids.Length; i++)
            {
                var p = _world.GetPlayer(_ids[i]);
                if (p != null && !p.IsRemoved && _ids[i] != CrownHolder) voters++;
            }
            if (voters == 0) return false;
            BuildVoteCards(holder);
            if (_voteCards.Count == 0) return false;
            for (int i = 0; i < _votes.Length; i++) _votes[i] = -1;
            if (_voteCounts.Length < _voteCards.Count) _voteCounts = new int[_voteCards.Count];
            _voteResolved = false;
            SetPhase(RoundPhase.Vote);
            Emit(new RoundEvent(RoundEventKind.VoteOpened, RoundNumber, CrownHolder));
            return true;
        }

        // 2 augmentations of the holder (highest rarity tier first), then malus not carried yet; no augmentation to remove
        // = malus only. Shuffled by the seed so the positions say nothing.
        void BuildVoteCards(PlayerSimulation holder)
        {
            _voteCards.Clear();
            _voteDefs.Clear();
            var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ 0x3C6EF372, RoundNumber, CrownHolder));
            var tiers = _tuning.rarityTiers;
            _scratch.Clear();
            var owned = holder.Loadout.Instances;
            for (int i = 0; i < owned.Count; i++)
            {
                var def = owned[i].Definition;
                if (def.rarity != null && !def.rarity.isMalus) _scratch.Add(def);
            }
            int augCards = Math.Min(_tuning.voteAugmentationCards, _scratch.Count);
            for (int n = 0; n < augCards; n++)
            {
                int top = -1;
                for (int i = 0; i < _scratch.Count; i++) top = Math.Max(top, TierRank(_scratch[i].rarity, tiers));
                int among = 0;
                for (int i = 0; i < _scratch.Count; i++) if (TierRank(_scratch[i].rarity, tiers) == top) among++;
                int nth = rng.NextInt(among);
                for (int i = 0; i < _scratch.Count; i++)
                {
                    if (TierRank(_scratch[i].rarity, tiers) != top || nth-- > 0) continue;
                    _voteDefs.Add(_scratch[i]);
                    _scratch.RemoveAt(i);
                    break;
                }
            }
            _scratchMalus.Clear();
            for (int i = 0; i < _draftCandidates.Count; i++)
            {
                var c = _draftCandidates[i];
                if (c != null && c.rarity != null && c.rarity.isMalus && !holder.Loadout.Owns(c)) _scratchMalus.Add(c);
            }
            int malusCards = _tuning.voteMalusCards + (_tuning.voteAugmentationCards - augCards);
            for (int n = 0; n < malusCards && _scratchMalus.Count > 0; n++)
            {
                int pick = rng.NextInt(_scratchMalus.Count);
                _voteDefs.Add(_scratchMalus[pick]);
                _scratchMalus.RemoveAt(pick);
            }
            for (int i = _voteDefs.Count - 1; i > 0; i--)
            {
                int j = rng.NextInt(i + 1);
                (_voteDefs[i], _voteDefs[j]) = (_voteDefs[j], _voteDefs[i]);
            }
            for (int i = 0; i < _voteDefs.Count; i++)
                _voteCards.Add(new VoteCard(_voteDefs[i].id, _voteDefs[i].rarity != null && _voteDefs[i].rarity.isMalus));
        }

        void StepVote()
        {
            if (!_voteResolved)
            {
                if (!Reached(_phaseTime, _tuning.voteDuration)) return;
                ResolveVote();
            }
            if (!Reached(_phaseTime - _voteResolvedAt, _tuning.voteResultHold)) return;
            if (_initialParticipants >= 2 && CountParticipants() < 2)
            {
                EndMatch(SoleParticipant());
                return;
            }
            AfterVote();
        }

        void ResolveVote()
        {
            int n = _voteCards.Count;
            for (int i = 0; i < n; i++) _voteCounts[i] = 0;
            int max = 0;
            for (int i = 0; i < _ids.Length; i++)
            {
                int id = _ids[i];
                int v = _votes[id];
                var p = _world.GetPlayer(id);
                if (id == CrownHolder || v < 0 || v >= n || p == null || p.IsRemoved) continue;
                max = Math.Max(max, ++_voteCounts[v]);
            }
            // Cards with the most votes (all of them when nobody voted): more than one = seeded draw.
            int tied = 0;
            for (int i = 0; i < n; i++) if (_voteCounts[i] == max) tied++;
            var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ 0x1F83D9AB, RoundNumber, CrownHolder));
            int nth = tied > 1 ? rng.NextInt(tied) : 0;
            int chosen = 0;
            for (int i = 0; i < n; i++)
            {
                if (_voteCounts[i] != max) continue;
                if (nth-- == 0) { chosen = i; break; }
            }
            _voteResolved = true;
            _voteResolvedAt = _phaseTime;
            var def = _voteDefs[chosen];
            var holder = _world.GetPlayer(CrownHolder);
            if (holder != null && !holder.IsRemoved)
            {
                if (_voteCards[chosen].IsMalus) holder.Loadout.AcquireTemporary(def, _tuning.maxMalusRounds);
                else RemoveFromHolder(holder, def, ref rng);
            }
            Emit(new RoundEvent(RoundEventKind.VoteResolved, RoundNumber, CrownHolder, cardIndex: chosen, augmentationId: def.id, amount: tied > 1 ? 1 : 0));
        }

        // Removes the augmentation; a fusion gives back one of its two parents (at random) unless it is still owned.
        static void RemoveFromHolder(PlayerSimulation holder, AugmentationDefinition def, ref DraftRandom rng)
        {
            holder.Loadout.Remove(def);
            if (def.fusionParents == null || def.fusionParents.Count == 0) return;
            var parent = def.fusionParents[rng.NextInt(def.fusionParents.Count)];
            if (parent != null && !holder.Loadout.Owns(parent)) holder.Loadout.Acquire(parent);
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
