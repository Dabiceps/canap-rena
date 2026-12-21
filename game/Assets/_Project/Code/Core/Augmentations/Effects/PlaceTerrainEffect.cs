using System;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// Places temporary terrain cells where the trigger happened (Rempart: a pillar at the impact; Pont de glace: slabs along the dash line).
    /// Everything comes from the level values: kind (1 = Pillar, 2 = Slab, see <see cref="TemporaryKind"/>), seconds, max per owner, line length (0 = one cell).
    /// Stateless: timers and per-owner counts live in the simulation (<see cref="ITerrainWorld"/>).
    /// </summary>
    [Serializable]
    public sealed class PlaceTerrainEffect : IAugmentationEffect
    {
        public string kindKey = "kind";
        public string secondsKey = "seconds";
        public string maxKey = "max";
        public string lineLengthKey = "lineLength";
        [UnityEngine.Tooltip("Objects of a higher generation raise nothing (GDD 4.3).")]
        public int maxSourceGeneration = 1;

        public void Execute(EffectContext context)
        {
            var world = context?.World as ITerrainWorld;
            if (world == null || context.Args.Generation > maxSourceGeneration) return;
            var kind = (TemporaryKind)(int)context.GetValue(kindKey);
            if (kind == TemporaryKind.None) return;
            float seconds = context.GetValue(secondsKey);
            if (seconds <= 0f) return;
            int max = (int)context.GetValue(maxKey, 1f);
            float lineLength = context.GetValue(lineLengthKey);
            world.PlaceTerrain(context.OwnerId, context.Args.Position, context.Args.Direction, kind, seconds, max, lineLength);
        }
    }
}
