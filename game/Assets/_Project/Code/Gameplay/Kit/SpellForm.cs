using System;

namespace CanapRena.Gameplay
{
    /// <summary>What a spell is made of, so a card can say "I need a projectile" (KIT §4: a card says which ones it accepts).</summary>
    [Flags]
    public enum SpellForm
    {
        None = 0,
        Projectile = 1,
        /// <summary>A cone, a circle or a line: hits everyone in it at once.</summary>
        Area = 2,
        Zone = 4,
        Wall = 8,
        Well = 16,
        Double = 32,
        /// <summary>A projectile that already goes through its targets (ice spike, storm orb).</summary>
        Orb = 64,
        /// <summary>A burst around the caster, with no direction (the cold circle).</summary>
        Burst = 128,
        /// <summary>A spell of SORTS_V3 that is not a plain shot: every card acts at its strong moment, none is refused.</summary>
        Moment = 256,
        All = Projectile | Orb | Burst | Area | Zone | Wall | Well | Double,
    }
}
