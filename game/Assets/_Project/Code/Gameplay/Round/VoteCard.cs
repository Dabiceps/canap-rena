namespace CanapRena.Gameplay
{
    /// <summary>One card of the crown vote: an augmentation of the holder (to remove) or a malus (to impose).</summary>
    public readonly struct VoteCard
    {
        public readonly string AugmentationId;
        public readonly bool IsMalus;

        public VoteCard(string augmentationId, bool isMalus)
        {
            AugmentationId = augmentationId;
            IsMalus = isMalus;
        }
    }
}
