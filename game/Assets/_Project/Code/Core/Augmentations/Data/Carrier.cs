using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// An action that receives transformation cards (docs/design/KIT.md §4). None = the player itself (global cards).
    /// </summary>
    public enum Carrier
    {
        None = 0,
        Strike = 1,
        Dash = 2,
        Parry = 3,
        Spell1 = 4,
        Spell2 = 5,
        Spell3 = 6,
    }

    /// <summary>Which kinds of carrier a transformation accepts.</summary>
    [Flags]
    public enum CarrierMask
    {
        None = 0,
        Strike = 1,
        Dash = 2,
        Parry = 4,
        Spell = 8,
        All = Strike | Dash | Parry | Spell,
    }

    public static class Carriers
    {
        public const int Count = 7;
        public const int SpellSlots = 3;

        public static bool IsSpell(Carrier c) => c >= Carrier.Spell1;
        /// <summary>Spell slot 0-2 (L1, R1, R2) of a spell carrier, -1 otherwise.</summary>
        public static int SpellSlot(Carrier c) => IsSpell(c) ? (int)c - (int)Carrier.Spell1 : -1;
        public static Carrier Spell(int slot) => (Carrier)((int)Carrier.Spell1 + slot);

        /// <summary>Places a carrier offers to transformations (KIT §4).</summary>
        public static int Places(Carrier c) => c == Carrier.None ? 0 : c == Carrier.Dash ? 2 : c == Carrier.Parry ? 1 : 99; // BUILDS: spells and weapon have no limit

        public static CarrierMask MaskOf(Carrier c)
        {
            if (c == Carrier.Strike) return CarrierMask.Strike;
            if (c == Carrier.Dash) return CarrierMask.Dash;
            if (c == Carrier.Parry) return CarrierMask.Parry;
            return IsSpell(c) ? CarrierMask.Spell : CarrierMask.None;
        }
    }
}
