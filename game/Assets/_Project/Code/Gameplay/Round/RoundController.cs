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
    public sealed partial class RoundController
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
        int[] _bonusDraws = Array.Empty<int>();    // by player id: bonus draws won for the next offer (first out, prime)
        int[] _extraCards = Array.Empty<int>();    // by player id: extra card won (golden chicken) for the next offer
        ArenaEventDirector _arenaEvents;
        int _targetScore;
        int[] _freeRerolls = Array.Empty<int>();   // by player id: free rerolls valid until the next round opens
        readonly List<string> _sharedSlots = new List<string>(4);   // the round's rarity, once per card slot
        List<string>[] _slotRarities = Array.Empty<List<string>>(); // by player id: slots of the current offer (after a rarity bonus)
        readonly List<RoundEvent> _bonusEvents = new List<RoundEvent>(4);   // bonus draws of the opening draft, emitted after DraftOpened
        int _firstEliminated = -1;                 // first player out of the current round (bonus draws at the draft)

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
        /// <summary>Collapse zone falling at position <paramref name="order"/> of the sudden death.</summary>
        public int RingAt(int order) => _rings[order];
        /// <summary>MatchSettings.TargetScore read when the match starts, else RoundTuning.roundsToWin.</summary>
        public int RoundsToWin => _targetScore > 0 ? _targetScore : Mathf.Max(1, _tuning.roundsToWin);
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

        /// <summary>Random map events (GDD 6.3) for the next match; null = off.</summary>
        public void ConfigureEvents(ArenaEventDirector director)
        {
            _arenaEvents = director;
            if (director != null) director.ChickenCaught += RewardChicken;
        }

        // Golden chicken: one reroll, and one card more in the next offer.
        void RewardChicken(int playerId)
        {
            if (playerId < 0 || playerId >= _rerolls.Length) return;
            _rerolls[playerId]++;
            _extraCards[playerId] = 1;
        }

        /// <summary>Picks card index 0-2 for the player during the Draft phase. False if not drafting, already chosen or bad index.</summary>
        public bool ChooseDraftCard(int playerId, int index)
        {
            if (Phase != RoundPhase.Draft) return false;
            var draft = GetDraft(playerId);
            if (draft == null) return false;
            var p = _world.GetPlayer(playerId);
            if (p == null || p.IsRemoved) return false;
            if (draft.Step == DraftStep.Weapon || draft.Step == DraftStep.Spell) return ChooseKit(draft, p, index);
            if (draft.HasChosen || index < 0 || index >= draft.Cards.Count) return false;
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

        /// <summary>Rerolls the player can still spend: the match reserve plus the free rerolls of this round (bonus draw).</summary>
        public int RerollsLeft(int playerId) => playerId >= 0 && playerId < _rerolls.Length ? _rerolls[playerId] + _freeRerolls[playerId] : 0;

        /// <summary>
        /// Spends one reroll: the offer is replaced by another one with no card in common with the old one (same size).
        /// False (nothing spent) outside the Draft phase, once chosen, without reroll, or if no other card exists.
        /// </summary>
        public bool TryReroll(int playerId)
        {
            if (Phase != RoundPhase.Draft || RerollsLeft(playerId) <= 0) return false;
            var draft = GetDraft(playerId);
            var p = _world.GetPlayer(playerId);
            if (draft == null || draft.Step != DraftStep.Card || draft.HasChosen || draft.Cards.Count == 0 || p == null || p.IsRemoved) return false;
            _scratch.Clear();
            for (int i = 0; i < draft.Cards.Count; i++) _scratch.Add(draft.Cards[i]);
            var slots = _slotRarities[playerId];
            if (slots == null || slots.Count == 0) return false;
            ulong seed = DraftRandom.Derive(_draftSeed ^ (0x2545F491 * (_rerollsUsed[playerId] + 1)), RoundNumber, playerId);
            DrawOffer(draft, p, seed, slots, draft.CardList, _scratch); // the rarity of the round, as the offer being replaced
            if (draft.CardList.Count == 0)
            {
                // Nothing else to offer: keep the old offer, spend nothing.
                for (int i = 0; i < _scratch.Count; i++) draft.CardList.Add(_scratch[i]);
                return false;
            }
            AddKitOffers(draft, p);
            MarkSeen(draft, p);
            _rerollsUsed[playerId]++; // only a successful reroll changes the seed of the next one
            if (_freeRerolls[playerId] > 0) _freeRerolls[playerId]--; else _rerolls[playerId]--; // the free reroll of the round goes first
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
            _bonusDraws = new int[maxId + 1];
            _freeRerolls = new int[maxId + 1];
            _extraCards = new int[maxId + 1];
            _slotRarities = new List<string>[maxId + 1];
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
            _targetScore = MatchSettings.TargetScore;
            _initialParticipants = CountParticipants();
            RoundNumber = 0;
            MatchWinnerId = -1;
            LastRoundWinnerId = -1;
            ResetRarities();
            ApplyRules();
            if (!BeginOpeningDraft()) BeginRound();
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
                    _arenaEvents?.Step(dt, RoundTime);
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
            _world.ReseedRandom(RoundNumber);
            Terrain?.Reset();
            _world.ClearTemporaryTerrain();
            for (int i = 0; i < _ids.Length; i++)
            {
                var player = _world.GetPlayer(_ids[i]);
                if (player == null || player.IsRemoved) continue;
                int s = i % _spawns.Length;
                Vector3 spawn = _spawns[s];
                if (Terrain != null && Terrain.TryGetGroundHeight(spawn.x, spawn.z, out float y)) spawn.y = y;
                if (_hasYaws) player.ResetForRound(spawn, _spawnFacings[s]);
                else player.ResetForRound(spawn);
                ShuffleIfChaos(player);
            }
            _roundTime = 0;
            _firstEliminated = -1;
            Array.Clear(_freeRerolls, 0, _freeRerolls.Length); // a free reroll lives until the next round opens
            _suddenDeathTime = 0;
            _nextAnnounce = 0;
            _nextCollapse = 0;
            _arenaEvents?.BeginRound(RoundNumber);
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

        int _picksPerRound = 1;

        /// <summary>Cards picked after each round (3 offers each time). Default and v10 rule: 1, whose first card fits a spell the player already has when one does. With 2 or more, the first pick is all of that kind.</summary>
        public void ConfigurePicks(int picks) => _picksPerRound = Math.Max(1, picks);

        /// <summary>A transformation that fits a spell the player already owns (the first pick of a round).</summary>
        static bool FitsAnOwnedSpell(PlayerSimulation p, AugmentationDefinition c)
        {
            if (c == null || !c.transformation) return false;
            for (int s = 0; s < Carriers.SpellSlots; s++)
                if (p.Kit.HasSpell(s) && p.Kit.CanPlace(c, Carriers.Spell(s))) return true;
            return false;
        }

        void DrawPick(PlayerDraft draft, PlayerSimulation p, List<string> slots)
        {
            int id = p.Id;
            draft.CardList.Clear();
            draft.OfferList.Clear();
            ulong seed = DraftRandom.Derive(_draftSeed, RoundNumber * 16 + draft.Pick, id);
            DrawOffer(draft, p, seed, slots, draft.CardList, null);
            draft.Step = DraftStep.Card;
            draft.ChosenIndex = -1;
            draft.StepStart = _phaseTime;
            AddKitOffers(draft, p);
            MarkSeen(draft, p);
        }

        readonly List<string> _slotsHead = new List<string>(1);
        readonly List<string> _slotsTail = new List<string>(4);
        readonly List<AugmentationDefinition> _tailCards = new List<AugmentationDefinition>(4);
        readonly List<AugmentationDefinition> _tailAvoid = new List<AugmentationDefinition>(8);

        // Draws the cards of one offer into result (cleared). With one pick per round the first card is, when one exists, a transformation for
        // a spell the player already owns: the chance to build on it, never an obligation (the two others are free). With several picks the
        // first pick is all of them (or any card if none fits). A card the player was never offered comes first at each rank.
        void DrawOffer(PlayerDraft draft, PlayerSimulation p, ulong seed, List<string> slots, List<AugmentationDefinition> result, IReadOnlyList<AugmentationDefinition> avoid)
        {
            int id = p.Id;
            _draftService.IsNew = _tuning.freshOffersFirst ? (Func<AugmentationDefinition, bool>)(c => !HasSeen(id, c)) : null;
            if (_picksPerRound >= 2)
            {
                bool owned = draft.Pick == 0;
                _draftService.Eligibility = c => CanOffer(draft, p, c) && (!owned || FitsAnOwnedSpell(p, c));
                _draftService.DrawInSlots(_draftCandidates, p.Loadout, seed, _tuning.draftExcludedRarityIds, _draftRules, result, slots, _tuning.rarityTiers, avoid);
                if (result.Count == 0 && owned)
                {
                    _draftService.Eligibility = c => CanOffer(draft, p, c); // nothing fits an owned spell: any card
                    _draftService.DrawInSlots(_draftCandidates, p.Loadout, seed, _tuning.draftExcludedRarityIds, _draftRules, result, slots, _tuning.rarityTiers, avoid);
                }
                return;
            }
            if (slots.Count > 1)
            {
                _slotsHead.Clear();
                _slotsHead.Add(slots[0]);
                _draftService.Eligibility = c => CanOffer(draft, p, c) && FitsAnOwnedSpell(p, c);
                _draftService.DrawInSlots(_draftCandidates, p.Loadout, seed, _tuning.draftExcludedRarityIds, _draftRules, result, _slotsHead, _tuning.rarityTiers, avoid);
                if (result.Count == 1)
                {
                    _tailAvoid.Clear();
                    if (avoid != null) for (int i = 0; i < avoid.Count; i++) _tailAvoid.Add(avoid[i]);
                    _tailAvoid.Add(result[0]);
                    _slotsTail.Clear();
                    for (int i = 1; i < slots.Count; i++) _slotsTail.Add(slots[i]);
                    _draftService.Eligibility = c => CanOffer(draft, p, c);
                    _draftService.DrawInSlots(_draftCandidates, p.Loadout, seed ^ 0x9E3779B9UL, _tuning.draftExcludedRarityIds, _draftRules, _tailCards, _slotsTail, _tuning.rarityTiers, _tailAvoid);
                    for (int i = 0; i < _tailCards.Count; i++) result.Add(_tailCards[i]);
                    return;
                }
            }
            _draftService.Eligibility = c => CanOffer(draft, p, c);
            _draftService.DrawInSlots(_draftCandidates, p.Loadout, seed, _tuning.draftExcludedRarityIds, _draftRules, result, slots, _tuning.rarityTiers, avoid);
        }

        // ---- Seen offers: what each player was already offered in this match (cards and spells), so the draw brings new ones first ----

        HashSet<AugmentationDefinition>[] _seenCards = Array.Empty<HashSet<AugmentationDefinition>>();
        HashSet<SpellDefinition>[] _seenSpells = Array.Empty<HashSet<SpellDefinition>>();

        void ResetSeen()
        {
            int n = _scores.Length;
            _seenCards = new HashSet<AugmentationDefinition>[n];
            _seenSpells = new HashSet<SpellDefinition>[n];
            for (int i = 0; i < n; i++) { _seenCards[i] = new HashSet<AugmentationDefinition>(); _seenSpells[i] = new HashSet<SpellDefinition>(); }
        }

        bool HasSeen(int playerId, AugmentationDefinition card) => playerId >= 0 && playerId < _seenCards.Length && _seenCards[playerId].Contains(card);
        bool HasSeenSpell(int playerId, SpellDefinition spell) => playerId >= 0 && playerId < _seenSpells.Length && _seenSpells[playerId].Contains(spell);

        /// <summary>How many different cards and spells this player was offered so far in the match (measure).</summary>
        public int SeenCount(int playerId) => playerId >= 0 && playerId < _seenCards.Length ? _seenCards[playerId].Count + _seenSpells[playerId].Count : 0;

        void MarkSeen(PlayerDraft draft, PlayerSimulation p)
        {
            int id = p.Id;
            if (id < 0 || id >= _seenCards.Length) return;
            for (int i = 0; i < draft.CardList.Count; i++) if (draft.CardList[i] != null) _seenCards[id].Add(draft.CardList[i]);
            for (int i = 0; i < draft.OfferList.Count; i++) if (draft.OfferList[i].Spell != null) _seenSpells[id].Add(draft.OfferList[i].Spell);
        }

        /// <summary>A pick is over: the next one opens at once (same player, new offers), or the player is done.</summary>
        void FinishPick(PlayerDraft draft, PlayerSimulation p)
        {
            if (draft.Step != DraftStep.Done || draft.PicksLeft <= 1 || p == null || p.IsRemoved) return;
            draft.PicksLeft--;
            draft.Pick++;
            var slots = _slotRarities[p.Id] ?? (_slotRarities[p.Id] = new List<string>());
            DrawPick(draft, p, slots);
            if (draft.CardList.Count == 0) { draft.PicksLeft = 1; draft.Step = DraftStep.Done; return; }
            if (!draft.Manual) AutoAnswer(draft, p);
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
            PlanMorphOffers();
            FreezeHeldCards();
            _metaHoldUntil = 0;
            // One rarity for the whole round, every slot (4th card bonus included), every pick and every player: only the cards drawn in it are per player.
            RollRoundRarity();
            if (RoundRarityId != null && RoundRarityId == _tuning.prismaticRarityId) Emit(new RoundEvent(RoundEventKind.PrismaticRound, RoundNumber));
            int baseCards = Mathf.Max(1, _tuning.cardsPerOffer);
            _sharedSlots.Clear();
            for (int s = 0; s < baseCards + 1; s++) _sharedSlots.Add(RoundRarityId);
            for (int i = 0; i < _ids.Length; i++)
            {
                int id = _ids[i];
                var draft = _drafts[i];
                var p = _world.GetPlayer(id);
                draft.Reset(id, id < _draftManual.Length && _draftManual[id]);
                if (p == null || p.IsRemoved) continue;
                var slots = _slotRarities[id] ?? (_slotRarities[id] = new List<string>(baseCards + 1));
                slots.Clear();
                for (int s = 0; s < baseCards && s < _sharedSlots.Count; s++) slots.Add(_sharedSlots[s]);
                if (_extraCards[id] > 0 && slots.Count < _sharedSlots.Count) slots.Add(_sharedSlots[slots.Count]);
                _extraCards[id] = 0;
                int draws = _bonusDraws[id] + (id == _firstEliminated ? _tuning.firstEliminatedBonuses : 0);
                _bonusDraws[id] = 0;
                DrawBonuses(id, draws, slots);
                draft.PicksLeft = _picksPerRound;
                DrawPick(draft, p, slots);
            }
            Emit(new RoundEvent(RoundEventKind.RarityRolled, RoundNumber, augmentationId: RoundRarityId));
            Emit(new RoundEvent(RoundEventKind.DraftOpened, RoundNumber));
            for (int i = 0; i < _bonusEvents.Count; i++) Emit(_bonusEvents[i]);
            _bonusEvents.Clear();
            for (int i = 0; i < _ids.Length; i++)
            {
                var draft = _drafts[i];
                var p = _world.GetPlayer(_ids[i]);
                if (p == null || p.IsRemoved || draft.Manual || draft.Cards.Count == 0) continue;
                AutoAnswer(draft, p);
            }
        }

        const int SharedRaritySalt = 0x3C6EF372;
        const int BonusSalt = 0x5BD1E995;

        // Resolves the bonus draws of one player at the opening of the draft (seeded by round, player and bonus rank). Mutates the slot rarities of the
        // player (4th card slot, rarity up) and the free rerolls; the events are queued for after DraftOpened.
        void DrawBonuses(int id, int draws, List<string> slots)
        {
            bool extraCard = false;
            for (int rank = 0; rank < draws; rank++)
            {
                var rng = new DraftRandom(DraftRandom.Derive(_draftSeed ^ BonusSalt, RoundNumber, id * 16 + rank));
                int upSlot = PickUpgradableSlot(ref rng, slots);
                bool canExtra = !extraCard && _sharedSlots.Count > slots.Count;
                float wCard = canExtra ? _tuning.BonusWeight(DraftBonusKind.ExtraCard) : 0f;
                float wReroll = _tuning.BonusWeight(DraftBonusKind.FreeReroll);
                float wUp = upSlot >= 0 ? _tuning.BonusWeight(DraftBonusKind.RarityUp) : 0f;
                float total = wCard + wReroll + wUp;
                DraftBonusKind kind;
                if (total > 0f)
                {
                    float roll = (float)rng.NextDouble() * total;
                    kind = roll < wCard ? DraftBonusKind.ExtraCard : roll < wCard + wReroll ? DraftBonusKind.FreeReroll : DraftBonusKind.RarityUp;
                    if (kind == DraftBonusKind.ExtraCard && !canExtra) kind = DraftBonusKind.FreeReroll; // float edge
                    if (kind == DraftBonusKind.RarityUp && upSlot < 0) kind = DraftBonusKind.FreeReroll;
                }
                else
                {
                    // The chosen weights all point at a bonus that cannot apply (no card to upgrade, 4th card already given): fall back
                    // on what can, at equal odds. A free reroll always can.
                    int options = 1 + (canExtra ? 1 : 0) + (upSlot >= 0 ? 1 : 0);
                    int n = rng.NextInt(options);
                    kind = n == 0 ? DraftBonusKind.FreeReroll : n == 1 && canExtra ? DraftBonusKind.ExtraCard : DraftBonusKind.RarityUp;
                }
                int cardIndex = -1;
                switch (kind)
                {
                    case DraftBonusKind.ExtraCard:
                        extraCard = true;
                        slots.Add(_sharedSlots[slots.Count]);
                        break;
                    case DraftBonusKind.FreeReroll:
                        _freeRerolls[id]++;
                        break;
                    default:
                        slots[upSlot] = _tuning.rarityTiers[IndexOfTier(slots[upSlot]) + 1];
                        cardIndex = upSlot;
                        break;
                }
                _bonusEvents.Add(new RoundEvent(RoundEventKind.DraftBonus, RoundNumber, id, cardIndex: cardIndex, amount: (int)kind));
            }
        }

        int IndexOfTier(string rarityId)
        {
            var tiers = _tuning.rarityTiers;
            if (tiers != null)
                for (int i = 0; i < tiers.Length; i++)
                    if (string.Equals(tiers[i], rarityId, StringComparison.Ordinal)) return i;
            return -1;
        }

        // A random slot whose rarity has a tier above it (silver, gold); -1 = none (all prismatic, or outside the tiers).
        int PickUpgradableSlot(ref DraftRandom rng, List<string> slots)
        {
            int eligible = 0;
            var tiers = _tuning.rarityTiers;
            int top = tiers != null ? tiers.Length - 1 : -1;
            for (int s = 0; s < slots.Count; s++)
            {
                int t = IndexOfTier(slots[s]);
                if (t >= 0 && t < top) eligible++;
            }
            if (eligible == 0) return -1;
            int pick = rng.NextInt(eligible);
            for (int s = 0; s < slots.Count; s++)
            {
                int t = IndexOfTier(slots[s]);
                if (t < 0 || t >= top) continue;
                if (pick-- == 0) return s;
            }
            return -1;
        }

        void StepDraft()
        {
            bool waiting = false;
            for (int i = 0; i < _ids.Length; i++)
            {
                var draft = _drafts[i];
                var p = _world.GetPlayer(_ids[i]);
                if (p == null || p.IsRemoved || draft.Finished) continue;
                if (Reached(_phaseTime - draft.StepStart, StepDuration(draft))) AutoAnswer(draft, p);
                waiting |= !draft.Finished;
            }
            if (waiting) return; // somebody still has to choose
            // Everybody else left during the draft: the match is over.
            if (_initialParticipants >= 2 && CountParticipants() < 2)
            {
                EndMatch(SoleParticipant());
                return;
            }
            if (MetaHoldLeft > 0f) return; // somebody is reading what their meta card did
            BeginRound();
        }

        // Time out (or a player nobody drives): first offer, first compatible place, last spell slot.
        void AutoAnswer(PlayerDraft draft, PlayerSimulation player)
        {
            switch (draft.Step)
            {
                case DraftStep.Weapon:
                case DraftStep.Spell:
                    ChooseKit(draft, player, 0);
                    break;
                case DraftStep.Card:
                    AutoChoose(draft, player);
                    break;
                case DraftStep.Carrier:
                    if (!ChooseCarrier(draft.PlayerId, player.Kit.FirstFree(draft.Chosen))) draft.Step = DraftStep.Done;
                    break;
                case DraftStep.SpellSlot:
                    ChooseCarrier(draft.PlayerId, Carriers.Spell(Carriers.SpellSlots - 1));
                    break;
            }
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
            draft.StepStart = _phaseTime;
            var card = draft.Cards[index];
            var spell = index < draft.Offers.Count ? draft.Offers[index].Spell : null;
            var morph = index < draft.Offers.Count ? draft.Offers[index].Morph : null;
            draft.Step = DraftStep.Done;
            Emit(new RoundEvent(RoundEventKind.DraftCardChosen, RoundNumber, draft.PlayerId, cardIndex: index,
                augmentationId: spell != null ? spell.id : morph != null ? morph.Id : card.id));
            if (morph != null) player.Kit.SetMorph(morph);
            else if (spell != null)
            {
                int slot = player.Kit.FreeSpellSlot();
                if (slot >= 0) player.Kit.SetSpell(slot, spell);
                else draft.Step = DraftStep.SpellSlot;
            }
            else if (card.meta != MetaCardKind.None) ApplyMeta(draft, player, card);
            else if (!string.IsNullOrEmpty(card.grantsWeaponId)) SwapWeaponCard(player, card);
            else if (!card.transformation) player.Loadout.Acquire(card);
            else if (player.Kit.FirstFree(card) != Carrier.None) draft.Step = DraftStep.Carrier;
            // A manual player answers the second question; the others at once.
            if (!draft.Manual && draft.Step != DraftStep.Done) AutoAnswer(draft, player);
            FinishPick(draft, player);
        }

        // Chaos (KIT §7): each round the posed transformations change carrier at random.
        void ShuffleIfChaos(PlayerSimulation player)
        {
            foreach (var i in player.Loadout.Instances)
                if (i.Definition != null && i.Definition.id == "AUG_GLOBAL_CHAOS")
                {
                    player.Kit.Reshuffle(DraftRandom.Derive(_draftSeed, RoundNumber, player.Id));
                    return;
                }
        }

        // A weapon card: the weapon changes at once, the card is not kept (ARMES §7).
        void SwapWeaponCard(PlayerSimulation player, AugmentationDefinition card)
        {
            WeaponDefinition weapon = null;
            foreach (var w in KitCatalog.Weapons()) if (w.id == card.grantsWeaponId) weapon = w;
            AugmentationDefinition bonus = null;
            if (_draftCandidates != null && !string.IsNullOrEmpty(card.bonusCardId))
                for (int i = 0; i < _draftCandidates.Count; i++) if (_draftCandidates[i] != null && _draftCandidates[i].id == card.bonusCardId) bonus = _draftCandidates[i];
            player.Kit.SwapWeapon(weapon, bonus, _draftCandidates);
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
                        _bonusDraws[killer] += _tuning.primeBonuses;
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
            if (phase != RoundPhase.Active && phase != RoundPhase.SuddenDeath) _arenaEvents?.Stop();
            Phase = phase;
            _phaseTime = 0;
            // Burns and zones only advance while fighting (Revue 4 point 8).
            _world.HazardsEnabled = phase == RoundPhase.Active || phase == RoundPhase.SuddenDeath;
            // Nothing keeps flying once the fight is over: shots, zones and queued echoes would land during Draft / Vote (review J2-3 point 2).
            if (phase == RoundPhase.RoundEnd || phase == RoundPhase.MatchEnd) _world.ClearProjectiles();
        }

        static bool Reached(double time, float threshold) => time + Tolerance >= threshold;

        void Emit(in RoundEvent e) => _events?.OnRoundEvent(e);
    }
}
