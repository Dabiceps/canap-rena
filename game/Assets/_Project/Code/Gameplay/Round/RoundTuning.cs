using System;
using UnityEngine;

namespace CanapRena.Gameplay
{
    /// <summary>Weight of one rarity (by id) in the card draw of a band of rounds.</summary>
    [Serializable]
    public sealed class RarityWeight
    {
        public string rarityId;
        [Min(0f)] public float weight;

        public RarityWeight() { }
        public RarityWeight(string rarityId, float weight) { this.rarityId = rarityId; this.weight = weight; }
    }

    /// <summary>Rarity weights that apply from round <c>fromRound</c> (inclusive) until the next band starts.</summary>
    [Serializable]
    public sealed class RarityBand
    {
        [Min(1)] public int fromRound = 1;
        public RarityWeight[] weights = Array.Empty<RarityWeight>();

        public RarityBand() { }
        public RarityBand(int fromRound, params RarityWeight[] weights) { this.fromRound = fromRound; this.weights = weights; }
    }

    /// <summary>The three bonuses of the random draw granted to the first eliminated player and to the prime (decision 2026-12-14).</summary>
    public enum DraftBonusKind
    {
        /// <summary>A 4th card in the offer (the only exception to 3 cards).</summary>
        ExtraCard = 0,
        /// <summary>One free reroll, valid for this draft only (never added to the match reserve).</summary>
        FreeReroll = 1,
        /// <summary>One card of the offer is drawn one rarity higher (tier order of RoundTuning.rarityTiers).</summary>
        RarityUp = 2,
    }

    /// <summary>Weight of one bonus in the random draw.</summary>
    [Serializable]
    public sealed class DraftBonusWeight
    {
        public DraftBonusKind kind;
        [Min(0f)] public float weight = 1f;

        public DraftBonusWeight() { }
        public DraftBonusWeight(DraftBonusKind kind, float weight) { this.kind = kind; this.weight = weight; }
    }

    /// <summary>Round loop tuning. Defaults = GDD (sudden death at 50 s, one ring every 5 s announced 1.5 s ahead, first to 5).</summary>
    [CreateAssetMenu(menuName = "CanapRena/Gameplay/Round Tuning", fileName = "RoundTuning")]
    public sealed class RoundTuning : ScriptableObject
    {
        [Header("Round start / end")]
        [Tooltip("Seconds between the reset on the spawns and the fight (inputs ignored).")]
        [Min(0f)] public float countdownDuration = 3f;
        [Tooltip("Seconds between the end of a round and the next round (reset).")]
        [Min(0f)] public float roundEndPause = 3f;

        [Header("Sudden death")]
        [Tooltip("Seconds of fight before the first ring is announced (GDD: 50 s).")]
        [Min(0f)] public float suddenDeathStart = 50f;
        [Tooltip("Seconds between two rings (GDD: 5 s).")]
        [Min(0.01f)] public float ringInterval = 5f;
        [Tooltip("Warning time before a ring collapses (GDD: 1.5 s).")]
        [Min(0f)] public float ringAnnounceLead = 1.5f;

        [Tooltip("Round time (seconds of fight) at which a round with more than one player left ends in a draw, nobody scores (decision 2026-12-14). 0 = no cap.")]
        [Min(0f)] public float hardCapSeconds = 90f;

        [Header("Match")]
        [Tooltip("Rounds won to win the match (lobby: 3 / 5 / 7).")]
        [Min(1)] public int roundsToWin = 5;

        [Header("Draft (between two rounds)")]
        [Tooltip("False = no draft phase, the next round starts right after the round end pause.")]
        public bool draftEnabled = true;
        [Tooltip("Max seconds of the draft; at 0 the auto choice is applied to whoever has not chosen (client test: 30 s, nobody had time to choose; the draft still ends as soon as everyone has chosen).")]
        [Min(0f)] public float draftTimeout = 30f;
        [Tooltip("Seconds to pick the carrier of a transformation, then the first compatible place (KIT §8).")] [Min(0.1f)] public float carrierTimeout = 20f;
        [Tooltip("Rarity ids never offered by the draft. Malus rarities are always excluded.")]
        public string[] draftExcludedRarityIds = Array.Empty<string>();
        [Tooltip("Cards offered to a player (GDD 3).")]
        [Min(1)] public int cardsPerOffer = 3;
        [Tooltip("Random bonus draws for the first player eliminated in the round (GDD 3.4, decision 2026-12-14).")]
        [UnityEngine.Serialization.FormerlySerializedAs("firstEliminatedBonusCards")]
        [Min(0)] public int firstEliminatedBonuses = 1;
        [Tooltip("Random bonus draws at the next offer of the player who eliminated the crown holder (GDD 5.6). The permanent reroll is primeRerolls.")]
        [UnityEngine.Serialization.FormerlySerializedAs("primeBonusCards")]
        [Min(0)] public int primeBonuses = 1;
        [Tooltip("Weights of the bonus draw: 4th card / free reroll for this round / one card one rarity higher. A kind not listed has weight 0.")]
        public DraftBonusWeight[] draftBonusWeights =
        {
            new DraftBonusWeight(DraftBonusKind.ExtraCard, 1f),
            new DraftBonusWeight(DraftBonusKind.FreeReroll, 1f),
            new DraftBonusWeight(DraftBonusKind.RarityUp, 0f), // one rarity for everybody (2026-12-25)
        };
        [Tooltip("Rerolls each player gets at the start of the match (GDD 3.4).")]
        [Min(0)] public int rerollsPerMatch = 1;
        [Tooltip("Rerolls gained by the prime (GDD 5.6).")]
        [Min(0)] public int primeRerolls = 1;

        [Header("Rarities (GDD 3.5)")]
        [Tooltip("Rarity ids from the lowest to the highest tier: a rarity with no augmentation falls back to the one before it; the crown vote offers the highest first.")]
        public string[] rarityTiers = { "RAR_SILVER", "RAR_GOLD", "RAR_PRISMATIC" };
        [Tooltip("Weight of each rarity per band of rounds (round of the offer = the round just finished). One roll per round, for every player and every card.")]
        public RarityBand[] rarityBands =
        {
            new RarityBand(1, new RarityWeight("RAR_SILVER", 67f), new RarityWeight("RAR_GOLD", 30f), new RarityWeight("RAR_PRISMATIC", 3f)),
            new RarityBand(2, new RarityWeight("RAR_SILVER", 50f), new RarityWeight("RAR_GOLD", 44f), new RarityWeight("RAR_PRISMATIC", 6f)),
            new RarityBand(3, new RarityWeight("RAR_SILVER", 37f), new RarityWeight("RAR_GOLD", 53f), new RarityWeight("RAR_PRISMATIC", 10f)),
            new RarityBand(4, new RarityWeight("RAR_SILVER", 27f), new RarityWeight("RAR_GOLD", 58f), new RarityWeight("RAR_PRISMATIC", 15f)),
        };
        [Tooltip("At the latest after this round, the round's rarity is prismaticRarityId if it has not come out in the match yet. 0 = no guarantee.")]
        [Min(0)] public int prismaticRound = 6;
        public string prismaticRarityId = "RAR_PRISMATIC";
        [Tooltip("Seconds the draft stays open after a human player's meta card, to read what was lost and received.")]
        [Min(0f)] public float metaResultHold = 2.5f;
        [Tooltip("A card or spell already offered to a player in this match comes back only when nothing new is left at its rank (v10). False = the old draw, kept to measure.")]
        public bool freshOffersFirst = true;

        [Header("Crown (GDD 5)")]
        [Tooltip("Consecutive round wins to be crowned with 3 or 4 players.")]
        [Min(1)] public int crownWinsMulti = 2;
        [Tooltip("Consecutive round wins to be crowned in a duel.")]
        [Min(1)] public int crownWinsDuel = 3;
        [Tooltip("No crown before this round is finished (decision 2026-12-14).")]
        [Min(1)] public int crownMinRound = 3;
        [Tooltip("Seconds of the vote, always played in full.")]
        [Min(0f)] public float voteDuration = 4f;
        [Tooltip("Seconds the result stays on screen (tie animation) before the draft.")]
        [Min(0f)] public float voteResultHold = 1f;
        [Tooltip("Augmentation cards of the holder in the vote (the rest are malus).")]
        [Min(0)] public int voteAugmentationCards = 2;
        [Tooltip("Malus cards in the vote.")]
        [Min(0)] public int voteMalusCards = 2;
        [Tooltip("A malus lasts this many finished rounds at most, and ends as soon as the bearer does not win a round.")]
        [Min(1)] public int maxMalusRounds = 2;

        /// <summary>The band that applies at a round (highest fromRound not above it); null if none.</summary>
        public RarityBand BandFor(int round)
        {
            RarityBand best = null;
            if (rarityBands == null) return null;
            for (int i = 0; i < rarityBands.Length; i++)
            {
                var b = rarityBands[i];
                if (b == null || b.fromRound > round) continue;
                if (best == null || b.fromRound >= best.fromRound) best = b;
            }
            return best;
        }

        /// <summary>Weight of a bonus kind in the bonus draw (0 if not listed).</summary>
        public float BonusWeight(DraftBonusKind kind)
        {
            float total = 0f;
            if (draftBonusWeights == null) return 0f;
            for (int i = 0; i < draftBonusWeights.Length; i++)
                if (draftBonusWeights[i] != null && draftBonusWeights[i].kind == kind) total += draftBonusWeights[i].weight;
            return total;
        }

        /// <summary>Wins in a row needed for the crown, from the number of players of the match.</summary>
        public int CrownThreshold(int playerCount) => Mathf.Max(1, playerCount >= 3 ? crownWinsMulti : crownWinsDuel);
    }
}
