namespace CanapRena.Core.Augmentations
{
    /// <summary>An augmentation owned by a player, with its level and its runtime state.</summary>
    public sealed class AugmentationInstance
    {
        public AugmentationDefinition Definition { get; }
        public int Level { get; internal set; }
        /// <summary>Finished rounds left before the instance is removed (temporary malus). -1 = permanent.</summary>
        public int RoundsLeft { get; internal set; } = -1;
        public bool IsTemporary => RoundsLeft >= 0;
        internal readonly float[] PeriodicTimers;

        internal AugmentationInstance(AugmentationDefinition definition)
        {
            Definition = definition;
            Level = 1;
            PeriodicTimers = new float[definition.effects != null ? definition.effects.Count : 0];
        }

        public bool IsMaxLevel => Level >= Definition.MaxLevel;
    }
}
