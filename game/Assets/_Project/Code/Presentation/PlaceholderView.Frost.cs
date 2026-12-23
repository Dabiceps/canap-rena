using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Pic fendu: the band of frost, a plain grey strip at its real width kept as the fallback of the other grey shapes (MagicView.DrawFrost draws the real one).</summary>
    public sealed partial class PlaceholderView
    {
        static readonly Color FrostGrey = new Color32(0x9A, 0x9E, 0xA4, 0xFF);

        void DrawFrost(GameplayWorld world)
        {
            var bands = world.FrostBands;
            for (int i = 0; i < bands.Count; i++)
            {
                var b = bands[i];
                var way = b.To - b.From;
                if (!b.Active || way.sqrMagnitude < 1e-4f) continue;
                Draw(Shape.Cube, b.Position + Vector3.up * 0.02f, Quaternion.LookRotation(way, Vector3.up), new Vector3(b.Width, 0.02f, way.magnitude), FrostGrey);
            }
        }
    }
}
