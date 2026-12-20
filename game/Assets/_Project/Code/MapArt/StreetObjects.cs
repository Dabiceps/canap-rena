using System;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The things standing on the street: crates, bells, lamp posts, garlands, wall lanterns. Sizes in metres from
    /// docs/art/map/src/objets.js. Never goes through <see cref="SurfaceNets"/>, which is for the ground and the houses: the ground is
    /// painted, the objects are manufactured. The footprint stays the one of the map cells.
    /// </summary>
    public static class StreetObjects
    {
        const float Lift = 0.03f; // off the uneven ground, so that the outline closes under the object too

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>The object as it stands now; <paramref name="stands"/>(cell) = this cell is not broken yet.</summary>
        public static void Build(ObjectMesh b, StreetProp p, int mapWidth, Func<int, bool> stands)
        {
            if (p.Look == "bell")
            {
                if (stands(p.Cells[0])) Bell(b, V((p.X0 + p.X1 + 1) * 0.5f, p.Level + Lift, (p.Z0 + p.Z1 + 1) * 0.5f));
                return;
            }
            for (int z = p.Z0; z <= p.Z1; z++)
                for (int x = p.X0; x <= p.X1; x++)
                {
                    int row = z * mapWidth;
                    bool Here(int cx) => cx <= p.X1 && p.Cells.Contains(row + cx) && stands(row + cx);
                    if (!Here(x)) continue;
                    int length = Here(x + 1) ? 2 : 1; // two cells in a row = one long crate; what is left of it is a small one
                    Crate(b, V(x + length * 0.5f, p.Level + Lift, z + 0.5f), length);
                    x += length - 1;
                }
        }

        // Frame, panels set back 5 cm, three lid slats per metre, iron corners. The long one is the same crate continued, never stretched.
        static void Crate(ObjectMesh b, Vector3 foot, int length)
        {
            b.Origin = foot;
            ObjectPaint wood = ObjectPaint.Wood, slat = ObjectPaint.Slat, iron = ObjectPaint.Iron;
            bool isLong = length > 1;
            const float Z = 0.94f, H = 0.94f;
            float X = length - 0.06f;
            b.Block(wood, V(X - 0.12f, H - 0.1f, Z - 0.12f), 0.01f, V(0f, H / 2f - 0.02f, 0f), false);
            var posts = isLong ? new[] { -X / 2f + 0.065f, 0f, X / 2f - 0.065f } : new[] { -X / 2f + 0.065f, X / 2f - 0.065f };
            var rails = new[] { 0.075f, H - 0.2f };
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (float y in rails)
                {
                    b.Block(slat, V(X - 0.02f, 0.13f, 0.09f), 0.025f, V(0f, y, s * (Z / 2f - 0.045f)));
                    b.Block(slat, V(0.09f, 0.13f, Z - 0.02f), 0.025f, V(s * (X / 2f - 0.045f), y, 0f));
                }
                foreach (float x in posts) b.Block(slat, V(0.15f, H - 0.12f, 0.1f), 0.025f, V(x, (H - 0.12f) / 2f, s * (Z / 2f - 0.04f)));
                if (isLong) b.Block(iron, V(0.08f, 0.1f, 0.36f), 0.025f, V(s * (X / 2f + 0.005f), 0.47f, 0f));
            }
            int n = length * 3;
            float step = (X + 0.04f) / n;
            for (int i = 0; i < n; i++) b.Block(slat, V(step - 0.02f, 0.1f, Z + 0.04f), 0.025f, V(-X / 2f - 0.02f + step * (i + 0.5f), H - 0.05f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                for (int e = -1; e <= 1; e += 2) b.Block(iron, V(0.2f, 0.2f, 0.2f), 0.03f, V(e * (X / 2f - 0.07f), H - 0.07f, s * (Z / 2f - 0.07f)));
                if (isLong) b.Block(iron, V(0.24f, 0.2f, 0.2f), 0.03f, V(0f, H - 0.07f, s * (Z / 2f - 0.07f)));
            }
        }

        // Round and massive, two pale bands: « it bounces ».
        static void Bell(ObjectMesh b, Vector3 foot)
        {
            b.Origin = foot;
            ObjectPaint bronze = ObjectPaint.Bronze, pale = ObjectPaint.BronzeLight, iron = ObjectPaint.Iron;
            b.Turned(bronze, new[] { V(0f, 0f, 1f), V(0.94f, 0f, 1.5f), V(0.98f, 0.05f, 1f), V(0.98f, 0.2f, 1.6f), V(0.92f, 0.25f, 1f), V(0.84f, 0.3f, 1f), V(0.76f, 0.62f, 1f) });
            b.Turned(pale, new[] { V(0.76f, 0.62f, 1f), V(0.83f, 0.62f, 1.3f), V(0.83f, 0.75f, 1.5f), V(0.74f, 0.75f, 1f) });
            b.Turned(bronze, new[] { V(0.74f, 0.75f, 1f), V(0.68f, 1.12f, 1f) });
            b.Turned(pale, new[] { V(0.68f, 1.12f, 1f), V(0.75f, 1.12f, 1.3f), V(0.75f, 1.24f, 1.5f), V(0.64f, 1.24f, 1f) });
            b.Turned(bronze, new[] { V(0.64f, 1.24f, 1f), V(0.6f, 1.36f, 1.5f), V(0.5f, 1.45f, 1.12f), V(0f, 1.5f, 1f) });
            var stud = new[] { V(0.075f, 0f, 1f), V(0.075f, 0.06f, 1.5f), V(0.045f, 0.09f, 1.3f), V(0f, 0.09f, 1f) };
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f, r = a * Mathf.Deg2Rad;
                b.Turned(pale, stud, 10, 0f, V(Mathf.Cos(r) * 0.71f, 0.95f, -Mathf.Sin(r) * 0.71f), Quaternion.AngleAxis(a, Vector3.up) * Quaternion.AngleAxis(-83f, Vector3.forward));
            }
            b.Block(iron, V(0.14f, 0.3f, 0.16f), 0.03f, V(-0.17f, 1.6f, 0f));
            b.Block(iron, V(0.14f, 0.3f, 0.16f), 0.03f, V(0.17f, 1.6f, 0f));
            b.Block(iron, V(0.5f, 0.14f, 0.18f), 0.035f, V(0f, 1.78f, 0f));
        }

        // Iron cage, pale glass set back, four-sided roof. On the lamp posts and, smaller, on the walls. Foot = under the cage.
        static void Head(ObjectMesh b, Vector3 foot, float scale)
        {
            b.Origin = foot;
            b.Scale = scale;
            const float w = 0.46f;
            var iron = ObjectPaint.Iron;
            b.Block(ObjectPaint.Glow, V(w - 0.06f, 0.46f, w - 0.06f), 0.02f, V(0f, 0.3f, 0f), false);
            for (int s = -1; s <= 1; s += 2)
                for (int e = -1; e <= 1; e += 2) b.Block(iron, V(0.07f, 0.46f, 0.07f), 0.015f, V(s * (w / 2f - 0.03f), 0.3f, e * (w / 2f - 0.03f)));
            b.Block(iron, V(w + 0.06f, 0.08f, w + 0.06f), 0.02f, V(0f, 0.05f, 0f));
            b.Turned(ObjectPaint.Tile, new[] { V(0f, 0f, 1f), V(0.48f, 0f, 1.5f), V(0.48f, 0.06f, 1f), V(0.12f, 0.28f, 1.5f), V(0.09f, 0.31f, 1f), V(0f, 0.31f, 1f) }, 4, Mathf.PI / 4f, V(0f, 0.52f, 0f));
            b.Block(iron, V(0.11f, 0.12f, 0.11f), 0.025f, V(0f, 0.88f, 0f));
            b.Scale = 1f;
        }

        public static void LampPost(ObjectMesh b, Vector3 foot)
        {
            foot.y += Lift;
            b.Origin = foot;
            ObjectPaint stone = ObjectPaint.Stone, iron = ObjectPaint.Iron;
            b.Block(stone, V(0.46f, 0.2f, 0.46f), 0.04f, V(0f, 0.1f, 0f));
            b.Block(stone, V(0.3f, 0.16f, 0.3f), 0.03f, V(0f, 0.27f, 0f));
            b.Block(iron, V(0.13f, 1.3f, 0.13f), 0.025f, V(0f, 0.97f, 0f));
            b.Block(iron, V(0.22f, 0.08f, 0.22f), 0.02f, V(0f, 1.4f, 0f));
            Head(b, foot + Vector3.up * 1.6f, 1f);
        }

        /// <summary>Small lamp head on an iron arm; <paramref name="wall"/> = where the arm leaves the wall, which looks towards -Z.</summary>
        public static void WallLantern(ObjectMesh b, Vector3 wall)
        {
            b.Origin = wall;
            b.Block(ObjectPaint.Iron, V(0.08f, 0.08f, 0.34f), 0.015f, V(0f, 0f, -0.12f));
            Head(b, wall + V(0f, 0.02f, -0.28f), 0.5f);
        }

        public static void Garland(ObjectMesh b, in ArenaProp p)
        {
            b.Origin = Vector3.zero;
            const int n = 16;
            for (int i = 0; i < n; i++) b.Rope(ObjectPaint.Iron, StreetMeshes.GarlandPoint(p, i / (float)n), StreetMeshes.GarlandPoint(p, (i + 1) / (float)n), 0.018f);
            PaperLantern(b, StreetMeshes.GarlandPoint(p, 0.22f), ObjectPaint.Glow);
            PaperLantern(b, StreetMeshes.GarlandPoint(p, 0.5f), ObjectPaint.GlowWarm);
            PaperLantern(b, StreetMeshes.GarlandPoint(p, 0.78f), ObjectPaint.Glow);
        }

        // Eight-sided paper, one hoop, iron caps. Hangs from the rope.
        static void PaperLantern(ObjectMesh b, Vector3 rope, ObjectPaint paper)
        {
            b.Origin = rope;
            const float phase = Mathf.PI / 8f;
            var iron = ObjectPaint.Iron;
            b.Turned(paper, new[] { V(0.12f, -0.62f, 1f), V(0.29f, -0.46f, 1f), V(0.29f, -0.28f, 1f), V(0.12f, -0.12f, 1f) }, 8, phase);
            b.Turned(iron, new[] { V(0.27f, -0.395f, 1f), V(0.315f, -0.395f, 1f), V(0.315f, -0.345f, 1f), V(0.27f, -0.345f, 1f) }, 8, phase, default, false);
            foreach (float y in new[] { -0.64f, -0.13f }) b.Turned(iron, new[] { V(0f, y, 1f), V(0.11f, y, 1.4f), V(0.11f, y + 0.07f, 1.5f), V(0f, y + 0.07f, 1f) }, 8, phase);
            b.Block(iron, V(0.04f, 0.1f, 0.04f), 0.01f, V(0f, -0.03f, 0f), false);
        }

        /// <summary>What flies off a broken crate: a piece of slat, or an iron corner.</summary>
        public static ObjectMesh Splinter(bool iron)
        {
            var b = new ObjectMesh();
            if (iron) b.Block(ObjectPaint.Iron, V(0.2f, 0.2f, 0.2f), 0.03f, Vector3.zero);
            else b.Block(ObjectPaint.Slat, V(0.5f, 0.09f, 0.2f), 0.025f, Vector3.zero);
            return b;
        }
    }
}
