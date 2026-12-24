namespace CanapRena.Core.Augmentations
{
    /// <summary>Generic triggers. The simulation calls AugmentationLoadout.Dispatch with one of these.</summary>
    public enum TriggerKind
    {
        /// <summary>Fired when the augmentation is acquired or levels up (stat modifiers).</summary>
        Passive = 0,
        OnHit = 1,
        OnCast = 2,
        OnDash = 3,
        OnKill = 4,
        /// <summary>Fired by AugmentationLoadout.Tick every EffectBinding.period seconds.</summary>
        Periodic = 5,
        OnDeath = 6,
        /// <summary>A projectile ended: hit a player, stopped on the terrain, or reached the end of its range (not on a rebound). Args: Amount = its damage, Direction = rebound direction on terrain.</summary>
        OnImpact = 7,
        /// <summary>The active frames of a strike begin (Args.Amount = strike damage, Direction = strike direction).</summary>
        OnStrike = 8,
        /// <summary>A projectile rebounded on the terrain. Args: Amount = its damage after the falloff, Position, Direction = new direction, Generation.</summary>
        OnBounce = 9,
        /// <summary>The owner took a hit from another player. Args: TargetId = the attacker, Amount = damage, SubjectTags = tags of the hit (MELEE for a strike, PROJ for a spell...), Position, Direction = hit direction.</summary>
        OnHurt = 10,
        /// <summary>A dash ran its full length (not cut by a freeze, a death or a fall). Args: Position = where it ended, Direction = dash direction, SubjectTags = DASH.</summary>
        OnDashEnd = 11,
        /// <summary>An explosion of the owner went off. Args: Position = centre, Radius, Amount = damage, SubjectTags, Generation.</summary>
        OnExplosion = 12,
        /// <summary>The owner teleported (blink). Args: Position = arrival, Direction, Amount = length travelled, SubjectTags = DASH.</summary>
        OnBlink = 13,
        /// <summary>A parry window opens.</summary>
        OnParryStart = 14,
        /// <summary>Something was parried: TargetId = the attacker.</summary>
        OnParry = 15,
        /// <summary>A projectile flew StatIds.SowEvery metres. Args: Position, Direction, Chain = how many times already (1, 2, 3...), Generation, Lineage, Scale, LaunchId.</summary>
        OnTravel = 16,
    }
}
