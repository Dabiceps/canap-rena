using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Tags from GDD §4.2. Flags: an augmentation or an offensive object carries several.</summary>
    [Flags]
    public enum AugTag
    {
        None = 0,
        PROJ = 1 << 0,
        MELEE = 1 << 1,
        DASH = 1 << 2,
        EXPLO = 1 << 3,
        TRAIL = 1 << 4,
        BOUNCE = 1 << 5,
        SPLIT = 1 << 6,
        PIERCE = 1 << 7,
        SEEK = 1 << 8,
        ORBIT = 1 << 9,
        FIRE = 1 << 10,
        FROST = 1 << 11,
        SHOCK = 1 << 12,
        TERRAIN = 1 << 13,
        SUMMON = 1 << 14,
        DEF = 1 << 15,
        STAT = 1 << 16,
        KILL = 1 << 17,
        /// <summary>Set by the simulation on everything born from an elemental reaction (explosion, shards): its hits never apply an elemental status, so reactions cannot cascade.</summary>
        REACTION = 1 << 18,
        /// <summary>Set by the simulation on the impact of a strike, a dash, a parry or a non-projectile spell (not on a projectile's own).</summary>
        CARRIERHIT = 1 << 19,
        /// <summary>Weapon cards (ARMES §7): weapon swaps and weapon variants.</summary>
        WEAPON = 1 << 20,
        /// <summary>Map reactions (KIT §6.2): steam (fire + frost on the ground) and the puddle a melted frost wall leaves.</summary>
        STEAM = 1 << 21,
        PUDDLE = 1 << 22,
        /// <summary>The families of SORTS_V3 §1 beside fire, frost and lightning.</summary>
        WATER = 1 << 23,
        STONE = 1 << 24,
        WIND = 1 << 25,
        SHADOW = 1 << 26,
    }

    public static class AugTagExtensions
    {
        /// <summary>True when <paramref name="tags"/> contains every bit of <paramref name="required"/> (None always matches).</summary>
        public static bool HasAll(this AugTag tags, AugTag required) => (tags & required) == required;

        public static bool HasAny(this AugTag tags, AugTag any) => (tags & any) != 0;
    }
}
