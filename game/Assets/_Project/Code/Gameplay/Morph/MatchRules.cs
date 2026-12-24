using System;
using System.Collections.Generic;
using CanapRena.Core.Augmentations;

namespace CanapRena.Gameplay
{
    /// <summary>The law of a match: one rule, the same for everybody, announced before the choices (ROGUELITE.md §1).</summary>
    public enum LawKind
    {
        None = 0,
        Flipper = 1,
        Troc = 2,
        LastBreath = 3,
        Revenants = 4,
        SameBlade = 5,
        Moon = 6,
    }

    public static class LawCatalog
    {
        public static readonly string[] Ids = { null, "LAW_FLIPPER", "LAW_TROC", "LAW_LAST_BREATH", "LAW_REVENANTS", "LAW_SAME_BLADE", "LAW_MOON" };
        public static string IdOf(LawKind law) => Ids[(int)law];

        // Laws that are played in the simulation; the draw never picks another one.
        static readonly bool[] _coded = { false, true, false, false, false, false, false };
        public static bool IsCoded(LawKind law) => _coded[(int)law];

        public static LawKind[] Coded()
        {
            var list = new List<LawKind>();
            for (int i = 1; i < _coded.Length; i++) if (_coded[i]) list.Add((LawKind)i);
            return list.ToArray();
        }
    }

    /// <summary>
    /// What a match is made of: its law, its 4 element families (out of 7) and about half of the normal cards. Everything comes from the
    /// match seed, so a match can be played again. <see cref="Open"/> (no law, everything allowed) is what a match without a draw uses.
    /// </summary>
    public sealed class MatchRules
    {
        /// <summary>The 7 families of SORTS_V3 §1. Fire, frost and lightning are the ones with several spells.</summary>
        public static readonly AugTag[] AllFamilies = { AugTag.FIRE, AugTag.FROST, AugTag.SHOCK, AugTag.WATER, AugTag.STONE, AugTag.WIND, AugTag.SHADOW };
        const AugTag AllFamilyMask = AugTag.FIRE | AugTag.FROST | AugTag.SHOCK | AugTag.WATER | AugTag.STONE | AugTag.WIND | AugTag.SHADOW;
        public const int FamilyCount = 4;

        /// <summary>
        /// The roguelite layer (law, 4 families out of 7, half of the cards, metamorphoses, try keys) is cut: refused by the client on 2026-12-24
        /// (docs/design/BUILDS.md). The code stays; set this to true to bring it back.
        /// </summary>
        public static bool RogueliteLayer = false;

        public static readonly MatchRules Open = new MatchRules(LawKind.None, AllFamilyMask, 0, false);

        public LawKind Law { get; }
        /// <summary>Bits of the allowed families.</summary>
        public AugTag FamilyMask { get; }
        readonly int _seed;
        readonly bool _halve;

        MatchRules(LawKind law, AugTag mask, int seed, bool halve) { Law = law; FamilyMask = mask; _seed = seed; _halve = halve; }

        /// <summary>The 4 families in a fixed order (fire, frost, lightning first).</summary>
        public IReadOnlyList<AugTag> Families
        {
            get
            {
                var list = new List<AugTag>(FamilyCount);
                for (int i = 0; i < AllFamilies.Length; i++) if ((FamilyMask & AllFamilies[i]) != 0) list.Add(AllFamilies[i]);
                return list;
            }
        }

        /// <summary>Same law and families with another law (try mode).</summary>
        public MatchRules WithLaw(LawKind law) => new MatchRules(law, FamilyMask, _seed, _halve);

        /// <summary>
        /// The draw of a match: a law among <paramref name="laws"/> (none = no law) and 4 families, at least 2 of fire, frost and lightning
        /// as long as the other families have a single spell. Same seed, same rules.
        /// </summary>
        public static MatchRules Draw(int matchSeed, IReadOnlyList<LawKind> laws)
        {
            var rng = new DraftRandom(DraftRandom.Derive(matchSeed ^ 0x2C1B3C6D, 0, -7));
            var law = laws != null && laws.Count > 0 ? laws[rng.NextInt(laws.Count)] : LawKind.None;
            var core = new List<AugTag> { AugTag.FIRE, AugTag.FROST, AugTag.SHOCK };
            var rest = new List<AugTag> { AugTag.WATER, AugTag.STONE, AugTag.WIND, AugTag.SHADOW };
            AugTag mask = 0;
            for (int n = 0; n < 2; n++) { int i = rng.NextInt(core.Count); mask |= core[i]; core.RemoveAt(i); }
            rest.AddRange(core); // the third of the big three can still come, as a 3rd or 4th family
            for (int n = 0; n < FamilyCount - 2; n++) { int i = rng.NextInt(rest.Count); mask |= rest[i]; rest.RemoveAt(i); }
            return new MatchRules(law, mask, matchSeed, true);
        }

        /// <summary>A spell of a family that is not in the match is never offered; a spell without family always is.</summary>
        public bool AllowsSpell(SpellDefinition spell)
            => spell != null && ((spell.element & AllFamilyMask) == 0 || (spell.element & FamilyMask) != 0);

        /// <summary>A card of an absent family is out; of the others about half stay, by the seed and the id.</summary>
        public bool KeepsCard(AugmentationDefinition card, float keepShare)
        {
            if (card == null) return false;
            var family = card.tags & AllFamilyMask;
            if (family != 0 && (family & FamilyMask) == 0) return false;
            if (!_halve) return true;
            unchecked
            {
                uint h = (uint)_seed * 2654435761u;
                foreach (char c in card.id ?? "") h = (h ^ c) * 16777619u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                return (h & 0xFFFF) < keepShare * 65536f;
            }
        }

        /// <summary>The cards of the match: the candidates left once absent families and about half of the rest are out (never fewer than <paramref name="minimum"/>).</summary>
        public List<AugmentationDefinition> FilterCards(IReadOnlyList<AugmentationDefinition> candidates, int minimum = 24)
        {
            var result = new List<AugmentationDefinition>(candidates.Count);
            int open = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                var family = candidates[i] != null ? candidates[i].tags & AllFamilyMask : 0;
                if (candidates[i] != null && (family == 0 || (family & FamilyMask) != 0)) open++;
            }
            float share = open == 0 ? 1f : Math.Min(1f, candidates.Count * 0.5f / open);
            for (int i = 0; i < candidates.Count; i++) if (KeepsCard(candidates[i], share)) result.Add(candidates[i]);
            if (result.Count >= minimum || result.Count >= candidates.Count) return result;
            for (int i = 0; i < candidates.Count && result.Count < minimum; i++)
                {
                var family = candidates[i] != null ? candidates[i].tags & AllFamilyMask : 0;
                if (candidates[i] != null && (family == 0 || (family & FamilyMask) != 0) && !result.Contains(candidates[i])) result.Add(candidates[i]);
            }
            return result;
        }
    }
}
