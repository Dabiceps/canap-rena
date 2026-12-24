namespace CanapRena.Gameplay
{
    public enum RoundPhase
    {
        Idle = 0,
        Countdown = 1,
        Active = 2,
        SuddenDeath = 3,
        RoundEnd = 4,
        MatchEnd = 5,
        /// <summary>Between RoundEnd and the next Countdown: players pick one of 3 cards.</summary>
        Draft = 6,
        /// <summary>Between RoundEnd and Draft, only when somebody holds the crown: the voters pick one of 4 cards. Never renumber.</summary>
        Vote = 7,
    }

    public enum RoundEventKind
    {
        /// <summary>Players reset on their spawns, terrain renewed, countdown begins.</summary>
        RoundStarted = 0,
        /// <summary>Countdown over: inputs accepted.</summary>
        RoundGo = 1,
        SuddenDeathStarted = 2,
        /// <summary>A ring is about to collapse (shake and glow): Ring, Delay.</summary>
        RingAnnounced = 3,
        /// <summary>A ring turned to void: Ring, Cells.</summary>
        RingCollapsed = 4,
        /// <summary>PlayerId = winner of the round.</summary>
        RoundWon = 5,
        /// <summary>Last players died at the same step: no point.</summary>
        RoundDrawn = 6,
        /// <summary>PlayerId = winner of the match (-1 = nobody left).</summary>
        MatchWon = 7,
        /// <summary>Draft phase opened (cards drawn): read them with RoundController.GetDraft.</summary>
        DraftOpened = 8,
        /// <summary>PlayerId chose card CardIndex (AugmentationId), already applied to its loadout. Index -1 if no card.</summary>
        DraftCardChosen = 9,
        /// <summary>PlayerId = new holder of the crown.</summary>
        CrownAwarded = 10,
        /// <summary>PlayerId = former holder (did not win the round).</summary>
        CrownLost = 11,
        /// <summary>Vote phase opened: read RoundController.CrownHolder / VoteCards.</summary>
        VoteOpened = 12,
        /// <summary>PlayerId voted for CardIndex (also a changed vote).</summary>
        VoteCast = 13,
        /// <summary>CardIndex won (AugmentationId of the card, Amount = 1 when decided by the draw), already applied.</summary>
        VoteResolved = 14,
        /// <summary>PlayerId = killer of the crown holder, OtherId = the holder: +1 reroll and a bonus draw at the next draft.</summary>
        PrimeAwarded = 15,
        /// <summary>PlayerId rerolled their offer (RoundController.GetDraft has the new cards).</summary>
        Rerolled = 16,
        /// <summary>The rarity of this draft is the top one (Interdite).</summary>
        PrismaticRound = 17,
        /// <summary>A temporary malus ended: PlayerId = bearer, AugmentationId = the malus.</summary>
        MalusExpired = 18,
        /// <summary>A bonus draw was won at the opening of the draft (first eliminated, prime): PlayerId, Amount = DraftBonusKind
        /// (0 = 4th card, 1 = free reroll for this round, 2 = one card a rarity higher), CardIndex = the upgraded card for kind 2, otherwise -1.</summary>
        DraftBonus = 19,
        /// <summary>PlayerId posed their card (or spell) on a carrier: CardIndex = (int)Carrier, AugmentationId.</summary>
        DraftCarrierChosen = 20,
        /// <summary>The rarity of the draft about to open, the same for everybody: AugmentationId = rarity id. Just before DraftOpened.</summary>
        RarityRolled = 21,
        /// <summary>A meta card made PlayerId lose (Amount 0) or receive (Amount 1) the card AugmentationId on (Carrier)CardIndex; OtherId = the player
        /// it was copied from, or -1. Right after the DraftCardChosen of the meta card.</summary>
        CardChanged = 22,
    }

    /// <summary>Round event for presentation (UI, VFX, SFX, camera). The simulation only emits.</summary>
    public readonly struct RoundEvent
    {
        public readonly RoundEventKind Kind;
        /// <summary>1-based round number.</summary>
        public readonly int Round;
        /// <summary>Winner for RoundWon / MatchWon, otherwise -1.</summary>
        public readonly int PlayerId;
        /// <summary>Ring index k for RingAnnounced / RingCollapsed, otherwise -1.</summary>
        public readonly int Ring;
        /// <summary>RingCollapsed: cells turned to void.</summary>
        public readonly int Cells;
        /// <summary>RingAnnounced: seconds before the collapse.</summary>
        public readonly float Delay;
        /// <summary>Seconds of fight since the round went Active (0 before).</summary>
        public readonly float RoundTime;
        /// <summary>DraftCardChosen: index 0-2 of the chosen card, otherwise -1.</summary>
        public readonly int CardIndex;
        /// <summary>DraftCardChosen: id of the chosen augmentation, otherwise null.</summary>
        public readonly string AugmentationId;
        /// <summary>PrimeAwarded: the crown holder who was eliminated, otherwise -1.</summary>
        public readonly int OtherId;
        /// <summary>VoteResolved: 1 = decided by the draw (tie or no vote), otherwise 0.</summary>
        public readonly int Amount;

        public RoundEvent(RoundEventKind kind, int round, int playerId = -1, int ring = -1, int cells = 0, float delay = 0f, float roundTime = 0f,
            int cardIndex = -1, string augmentationId = null, int otherId = -1, int amount = 0)
        {
            Kind = kind;
            Round = round;
            PlayerId = playerId;
            Ring = ring;
            Cells = cells;
            Delay = delay;
            RoundTime = roundTime;
            CardIndex = cardIndex;
            AugmentationId = augmentationId;
            OtherId = otherId;
            Amount = amount;
        }
    }

    public interface IRoundEventSink
    {
        void OnRoundEvent(in RoundEvent e);
    }
}
