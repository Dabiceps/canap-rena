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
    }
}
