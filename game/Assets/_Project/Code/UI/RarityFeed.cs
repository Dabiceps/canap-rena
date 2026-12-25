using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.UI
{
    /// <summary>One card a meta card gave or erased (Brouillon, Rature, Marché noir, Plagiat, Réécriture, Page blanche, Deux plumes).</summary>
    public readonly struct MetaChange
    {
        public readonly int PlayerId;
        public readonly string CardId;
        /// <summary>1 Griffonnée, 2 Gravée, 3 Interdite (the rank the card has at that moment).</summary>
        public readonly int Rank;
        public readonly bool Gained;
        /// <summary>The spell the card sits on (null when it sits on the strike, the dash, the parry, or on the player).</summary>
        public readonly string OnSpellId;
        public readonly Carrier Carrier;

        public MetaChange(int playerId, string cardId, int rank, bool gained, string onSpellId, Carrier carrier = Carrier.None)
        { PlayerId = playerId; CardId = cardId; Rank = rank; Gained = gained; OnSpellId = onSpellId; Carrier = carrier; }
    }

    /// <summary>
    /// What the choice screen needs from the rarity rule, and nothing more: the rank of the round and the cards a meta card gave or erased.
    /// The rule (Gameplay/Round) calls <see cref="Report"/> when a meta card resolves and <see cref="Clear"/> when a draft opens; until it
    /// does, the rank of the round is read from the highest card on offer and no change is shown. The UI never decides anything here.
    /// </summary>
    public static class RarityFeed
    {
        /// <summary>The rank (1 to 3) of the round, when the rule gives it; null or 0 = read it from the offers.</summary>
        public static Func<int> RoundRank;

        static readonly Dictionary<int, List<MetaChange>> Changes = new Dictionary<int, List<MetaChange>>();
        static readonly List<MetaChange> None = new List<MetaChange>();

        public static void Report(MetaChange change)
        {
            if (!Changes.TryGetValue(change.PlayerId, out var list)) Changes[change.PlayerId] = list = new List<MetaChange>();
            list.Add(change);
        }

        public static void Clear() => Changes.Clear();

        public static IReadOnlyList<MetaChange> ChangesOf(int playerId) => Changes.TryGetValue(playerId, out var list) ? list : None;

        /// <summary>Changes the screen when a change is reported (part of the signature that rebuilds a quarter).</summary>
        public static int Signature(int playerId) => Changes.TryGetValue(playerId, out var list) ? list.Count + 1 : 0;
    }
}
