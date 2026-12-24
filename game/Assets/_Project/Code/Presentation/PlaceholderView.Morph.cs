using CanapRena.Gameplay;
using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Grey shapes of the metamorphoses: the living weapon in flight and the altar statue with its growing ring (the danger is shown before it casts).</summary>
    public sealed partial class PlaceholderView
    {
        void DrawMorphs(GameplayWorld world)
        {
            var blades = world.Blades;
            for (int i = 0; i < blades.Count; i++)
            {
                var b = blades[i];
                var dir = new Vector3(b.Velocity.x, 0f, b.Velocity.z);
                if (dir.sqrMagnitude < 0.01f) { var owner = world.GetPlayer(b.OwnerId); dir = owner != null ? owner.Facing : Vector3.forward; }
                var look = Quaternion.LookRotation(dir.normalized, Vector3.up);
                var at = b.Position + Vector3.up * 0.9f;
                Draw(Shape.Cube, at, look, new Vector3(0.12f, 0.12f, 1.3f), White);
                Draw(Shape.Cube, at - look * Vector3.forward * 0.55f, look, new Vector3(0.5f, 0.1f, 0.1f), PlayerPalette.Get(b.OwnerId));
            }
            var altars = world.Altars;
            for (int i = 0; i < altars.Count; i++)
            {
                var a = altars[i];
                var colour = PlayerPalette.Get(a.OwnerId);
                Draw(Shape.Cylinder, a.Position + Vector3.up * 0.5f, Quaternion.identity, new Vector3(0.8f, 0.5f, 0.8f), Dark);
                Draw(Shape.Sphere, a.Position + Vector3.up * 1.3f, Quaternion.identity, Vector3.one * (0.5f + 0.2f * a.Charge), a.Charge > 0.75f ? Gold : colour);
                Draw(Shape.Ring, Ground(a.Position), Quaternion.identity, Flat(0.5f + 1.1f * a.Charge), a.Charge > 0.75f ? Gold : White);
            }
        }
    }
}
