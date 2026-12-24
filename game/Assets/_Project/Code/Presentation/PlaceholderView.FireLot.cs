using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Grey shapes of Réacteur and Traînée de poudre, at the real size of what hurts. Each one is turned off by its real effect.</summary>
    public sealed partial class PlaceholderView
    {
        public static bool GreyJet = true, GreyPowder = true;

        void DrawFireLot(GameplayWorld world)
        {
            if (GreyJet && !_real) DrawJets(world);
            if (GreyPowder && !_real) DrawPowder(world);
        }

        void DrawPowder(GameplayWorld world)
        {
            for (int i = 0; i < world.PowderTrails.Count; i++)
            {
                var t = world.PowderTrails[i];
                float at = 0f;
                for (int p = 1; p < t.Points.Count; p++)
                {
                    Vector3 a = t.Points[p - 1], b = t.Points[p], way = Planar(b - a);
                    float length = way.magnitude, middle = at + length * 0.5f;
                    at += length;
                    if (length < 0.01f) continue;
                    bool burnt = !t.Laying && middle >= t.BurntFrom && middle <= t.BurntTo;
                    if (!t.Laying && !t.Lit && !burnt) continue; // cut off: it never burnt
                    bool front = burnt && t.Lit && Mathf.Min(middle - t.BurntFrom, t.BurntTo - middle) < 1.2f;
                    var look = Quaternion.LookRotation(way, Vector3.up);
                    Draw(Shape.Cube, Ground((a + b) * 0.5f) + Vector3.up * 0.02f, look, new Vector3(t.HalfWidth * 2f, 0.02f, length), front ? Fire : IceTrack);
                    if (front) Draw(Shape.Cube, (a + b) * 0.5f + Vector3.up * 0.35f, look * Quaternion.Euler(0f, 0f, 45f), new Vector3(0.35f, 0.35f, length), White);
                }
                if (t.Loop == null || t.Blown) continue;
                for (int p = 0; p < t.Loop.Count; p += 2) // closed: small white marks around what will blow up
                    Draw(Shape.Cube, Ground(t.Loop[p]) + Vector3.up * 0.05f, Quaternion.identity, new Vector3(0.14f, 0.05f, 0.14f), White);
            }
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
