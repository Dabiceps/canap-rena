using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>Presentation hook. The simulation only emits ids; VFX/SFX/UI resolve them. Implemented outside Core.</summary>
    public interface IAugmentationEventSink
    {
        void OnAugmentationAcquired(in AugmentationAcquiredEvent e);
        void OnAugmentationTriggered(in AugmentationTriggeredEvent e);
    }

    public readonly struct AugmentationAcquiredEvent
    {
        public readonly int OwnerId;
        public readonly string AugmentationId;
        public readonly int Level;
        public readonly string IconId;

        public AugmentationAcquiredEvent(int ownerId, string augmentationId, int level, string iconId)
        {
            OwnerId = ownerId;
            AugmentationId = augmentationId;
            Level = level;
            IconId = iconId;
        }
    }

    public readonly struct AugmentationTriggeredEvent
    {
        public readonly int OwnerId;
        public readonly string AugmentationId;
        public readonly TriggerKind Trigger;
        public readonly string VfxId;
        public readonly string SfxId;
        public readonly Vector3 Position;

        public AugmentationTriggeredEvent(int ownerId, string augmentationId, TriggerKind trigger, string vfxId, string sfxId, Vector3 position)
        {
            OwnerId = ownerId;
            AugmentationId = augmentationId;
            Trigger = trigger;
            VfxId = vfxId;
            SfxId = sfxId;
            Position = position;
        }
    }
}
