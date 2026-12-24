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
        /// <summary>
        /// The bit of this card in the lineage of a spell (docs/design/BUILDS.md): a card acts once per lineage, a child carries the bits of the cards that
        /// already acted on its ancestors. 0 = not tracked (global cards: they keep the generation rule). Set by a loadout that tracks lineages.
        /// </summary>
        public ulong Bit { get; internal set; }

        internal AugmentationInstance(AugmentationDefinition definition)
        {
            Definition = definition;
            Level = 1;
            PeriodicTimers = new float[definition.effects != null ? definition.effects.Count : 0];
        }

        public bool IsMaxLevel => Level >= Definition.MaxLevel;
    }
}
