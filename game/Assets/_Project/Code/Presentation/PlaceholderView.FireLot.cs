using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Grey shapes of Réacteur and Traînée de poudre, at the real size of what hurts. Each one is turned off by its real effect.</summary>
    public sealed partial class PlaceholderView
    {
        public static bool GreyJet = true;

        void DrawFireLot(GameplayWorld world)
        {
            if (GreyJet && !_real) DrawJets(world);
        }

        void DrawJets(GameplayWorld world)
        {
            for (int i = 0; i < world.Jets.Count; i++)
            {
                var j = world.Jets[i];
                var look = Quaternion.LookRotation(j.Jet, Vector3.up);
                Draw(Shape.Cube, Ground(j.Position + j.Jet * (j.Length * 0.5f)) + Vector3.up * 0.02f, look, new Vector3(j.HalfWidth * 2f, 0.02f, j.Length), IceTrack);
                if (j.Ending && Mathf.Repeat(_time, 0.14f) < 0.07f) continue; // it coughs
                for (int n = 0; n < 4; n++)
                    Draw(Shape.Cube, j.Position + j.Jet * (j.Length * (n + 0.5f) / 4f) + Vector3.up * 0.55f, look * Quaternion.Euler(0f, 0f, _time * 400f + n * 40f), new Vector3(1f, 1f, 0f) * (j.HalfWidth * (1.3f - n * 0.25f)) + Vector3.forward * (j.Length * 0.22f), n == 0 ? White : Fire);
            }
        }
    }
}
