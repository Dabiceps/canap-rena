using CanapRena.Level;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>Everything around a map that nobody reaches. One mesh per map, no shadow; it stays when the zones fall.</summary>
    public static class MapScenery
    {
        public static MeshBuffer Build(ArenaMap map, MapTheme theme)
        {
            switch (theme.Backdrop)
            {
                case Backdrop.City: return City(map);
                case Backdrop.Valley: return Valley(map);
                case Backdrop.Plain: return Hill(map, theme, 1.35f, Paint.SceneryA);
                case Backdrop.Autumn: return Forest(map, theme);
                case Backdrop.Dunes: return Dunes(map, theme);
                case Backdrop.Bark: return Trunk(map);
                case Backdrop.Clouds: return Arm(map, theme);
                default: return new MeshBuffer();
            }
        }

        /// <summary>The painted picture below: flat, larger than what the camera sees.</summary>
        public static MeshBuffer Plane(ArenaMap map, float y)
        {
            var b = new MeshBuffer();
            float x = map.Width * 0.5f, z = map.Depth * 0.5f;
            const float r = 160f;
            b.Face(Paint.None, new Vector3(x - r, y, z - r), new Vector3(x - r, y, z + r), new Vector3(x + r, y, z + r), new Vector3(x + r, y, z - r));
            return b;
        }

        public static MeshBuffer Pool(ArenaThing t)
        {
            var b = new MeshBuffer();
            const int n = 20;
            Vector3 P(int i) => t.At + new Vector3(Mathf.Cos(i * Mathf.PI * 2f / n), 0f, -Mathf.Sin(i * Mathf.PI * 2f / n)) * t.Size;
            for (int i = 0; i < n; i++) b.Face(Paint.None, t.At, P(i), P(i + 1));
            return b;
        }

        // ---- the dam ----

        const float DamRadius = 30.2f, DamCentre = 21f; // docs/level/src/maps.mjs

        static Vector3 OnArc(ArenaMap map, float radius, float angle, float y)
            => new Vector3(map.Origin.x + radius * Mathf.Sin(angle), y, map.Origin.y - DamCentre + radius * Mathf.Cos(angle));

        /// <summary>The whole lake behind the arc, held up like a wall: it does not flow when the dam goes.</summary>
        public static MeshBuffer Lake(ArenaMap map)
        {
            var b = new MeshBuffer();
            const int n = 24;
            const float half = 1.25f, y = 2.3f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)n), c = Mathf.Lerp(-half, half, (i + 1) / (float)n);
                b.Face(Paint.None, OnArc(map, DamRadius, a, y), OnArc(map, 150f, a, y), OnArc(map, 150f, c, y), OnArc(map, DamRadius, c, y));
                b.Face(Paint.None, OnArc(map, DamRadius, a, -24f), OnArc(map, DamRadius, a, y), OnArc(map, DamRadius, c, y), OnArc(map, DamRadius, c, -24f));
            }
            return b;
        }

        static MeshBuffer Valley(ArenaMap map)
        {
            var b = new MeshBuffer();
            var rng = new System.Random(5);
            float R(float a, float c) => a + (c - a) * (float)rng.NextDouble();
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 34; i++)
                {
                    // two banks that carry the ends of the arc and the lake
                    float angle = R(1.22f, 1.75f), radius = R(24f, 95f), size = R(6f, 13f), y = R(-6f, 1f) + angle * 2f, tall = size * R(0.7f, 1.1f);
                    if (radius < 45f) // next to the players: beside the arc, and too low to hide its ends
                    {
                        angle = 1.17f + 0.75f * size / radius + (angle - 1.22f) * 0.7f;
                        y = Mathf.Lerp(0.5f, 2.2f, (radius - 24f) / 8f) - (tall = size * 0.4f);
                    }
                    var p = OnArc(map, radius, side * angle, y);
                    b.Blob(p, new Vector3(size, tall, size), i % 3 == 0 ? Paint.SceneryC : Paint.SceneryB);
                    b.Blob(p + Vector3.down * 12f, new Vector3(size * 1.2f, 12f, size * 1.2f), Paint.SceneryC);
                }
            for (int i = 0; i < 26; i++) // rocks at the foot of the wall
            {
                float size = R(1.5f, 4f);
                b.Blob(OnArc(map, R(2f, 16f), R(-1f, 1f), -22f), new Vector3(size, size, size), Paint.SceneryC);
            }
            return b;
        }

        // ---- hills that carry a map ----

        /// <summary>Slopes from under the edge of the map down to the picture; <paramref name="slope"/> = metres out per metre down.</summary>
        static MeshBuffer Hill(ArenaMap map, MapTheme theme, float slope, Paint paint)
        {
            var b = new MeshBuffer();
            const int margin = 14;
            int bottom = Mathf.FloorToInt(theme.BackdropY) - 1, top = theme.Bottom + 1, w = map.Width + 2 * margin, d = map.Depth + 2 * margin;
            var g = new CellGrid(-margin - 1, bottom - 1, -margin - 1, w + 2, top - bottom + 2, d + 2);
            for (int z = -margin; z < map.Depth + margin; z++)
                for (int x = -margin; x < map.Width + margin; x++)
                {
                    float far = Away(map, x, z, margin) + (SurfaceNets.Noise(x * 0.13f, 3f, z * 0.13f) - 0.5f) * 7f;
                    int h = Mathf.FloorToInt(top - Mathf.Max(0f, far) / slope);
                    for (int y = bottom; y < h; y++) g.Set(x, y, z, (byte)paint);
                }
            SurfaceNets.Build(g, b, true, 2);
            return b;
        }

        // Distance to the closest cell of the map, 0 on it.
        static float Away(ArenaMap map, int x, int z, int most)
        {
            for (int r = 0; r <= most; r++)
            {
                float best = float.MaxValue;
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx += Mathf.Abs(dz) == r ? 1 : Mathf.Max(1, 2 * r))
                        if (map.GetCell(x + dx, z + dz).Kind != CellKind.Void) best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
                if (best < float.MaxValue) return best;
            }
            return most * 1.5f;
        }

        static MeshBuffer Forest(ArenaMap map, MapTheme theme)
        {
            var b = Hill(map, theme, 1.8f, Paint.SceneryA);
            var rng = new System.Random(12);
            float R(float a, float c) => a + (c - a) * (float)rng.NextDouble();
            var leaves = new[] { Paint.SceneryB, Paint.SceneryC, Paint.SceneryD };
            for (int i = 0; i < 260; i++)
            {
                float a = R(0f, 6.283f), r = R(25f, 60f);
                float y = Mathf.Max(theme.BackdropY, -6f - (r - 19f) / 1.8f), h = R(3f, 5.5f), s = R(1.5f, 2.6f);
                var p = new Vector3(map.Width * 0.5f + Mathf.Cos(a) * r, y, map.Depth * 0.5f + Mathf.Sin(a) * r);
                b.Box(p + new Vector3(-0.2f, -1f, -0.2f), p + new Vector3(0.2f, h, 0.2f), Paint.City);
                b.Blob(p + Vector3.up * h, new Vector3(s, s * 1.15f, s), leaves[i % 3], 0.35f);
            }
            return b;
        }

        static MeshBuffer Dunes(ArenaMap map, MapTheme theme)
        {
            var b = new MeshBuffer();
            var rng = new System.Random(8);
            float R(float a, float c) => a + (c - a) * (float)rng.NextDouble();
            // one long bank of sand on each side of the hull; the other dunes are painted
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 4; i++)
                    b.Blob(new Vector3(map.Width * (0.2f + 0.2f * i), theme.BackdropY - 0.5f, map.Depth * 0.5f + side * 8.6f), new Vector3(9f, R(1.4f, 2f), R(3f, 4.2f)), Paint.SceneryB, 0.1f, 24);
            return b;
        }

        // Inside of the hollow tree: a ring of roots and burrs, with pale mushrooms.
        static MeshBuffer Trunk(ArenaMap map)
        {
            var b = new MeshBuffer();
            var rng = new System.Random(21);
            float R(float a, float c) => a + (c - a) * (float)rng.NextDouble();
            float mx = map.Width * 0.5f, mz = map.Depth * 0.5f;
            for (int i = 0; i < 90; i++)
            {
                float a = R(0f, 6.283f), r = R(33f, 48f), s = R(3f, 7f);
                var p = new Vector3(mx + Mathf.Cos(a) * r, R(-16f, -8f) + (r - 33f) * 0.4f, mz + Mathf.Sin(a) * r);
                b.Blob(p, new Vector3(s, R(3f, 8f), s), Paint.SceneryB, 0.5f);
                if (i % 3 != 0) continue;
                var q = p + new Vector3(-Mathf.Cos(a), 0f, -Mathf.Sin(a)) * s + Vector3.up * R(1f, 3f);
                for (int k = 0; k < 3; k++)
                {
                    float m = R(0.3f, 0.7f);
                    b.Blob(q + new Vector3(R(-1.2f, 1.2f), R(-0.8f, 0.8f), R(-1.2f, 1.2f)), new Vector3(m, m * 0.4f, m), Paint.CityWindow, 0.1f);
                }
            }
            return b;
        }

        // Forearm of the colossus: from the wrist down into the clouds, towards the camera.
        static MeshBuffer Arm(ArenaMap map, MapTheme theme)
        {
            var b = new MeshBuffer();
            int bottom = Mathf.FloorToInt(theme.BackdropY) - 2, top = theme.Bottom + 1;
            float cx = map.Origin.x, cz = map.Origin.y - 9f; // the palm, a little towards the wrist
            var g = new CellGrid(Mathf.FloorToInt(cx) - 14, bottom - 1, Mathf.FloorToInt(cz) - 34, 28, top - bottom + 2, 48);
            for (int k = 1; k < g.NZ - 1; k++)
                for (int i = 1; i < g.NX - 1; i++)
                    for (int y = bottom; y < top; y++)
                    {
                        float down = theme.Bottom - y, thin = Mathf.Clamp01(down / 6f);
                        float u = (g.X0 + i + 0.5f - cx) / (9.5f - 2.5f * thin), v = (g.Z0 + k + 0.5f - cz + down * 0.9f) / (8.5f - 2f * thin);
                        if (u * u + v * v < 1f) g.Set(g.X0 + i, y, g.Z0 + k, (byte)Paint.SceneryA);
                    }
            SurfaceNets.Build(g, b, true, 2);
            return b;
        }

        // ---- the street ----

        /// <summary>The sleeping city around the arena: out of reach, one mesh.</summary>
        static MeshBuffer City(ArenaMap map)
        {
            var b = new MeshBuffer();
            var rng = new System.Random(91);
            float R(float a, float c) => a + (c - a) * (float)rng.NextDouble();
            float mx = map.Width * 0.5f, mz = map.Depth * 0.5f;
            for (int i = 0; i < 270; i++)
            {
                float x = R(-56f, 56f), z = R(-40f, 52f), w = R(2f, 3.6f), l = R(2.4f, 4f), k = R(2f, 4f), o = R(-0.5f, 0.5f);
                if (z < 17f && z > -18f && Mathf.Abs(x) < 23f) continue;
                float y = z > 0f ? Mathf.Lerp(-2f, 4f, z / 40f) - Mathf.Max(0f, Mathf.Abs(x) - 23f) * 0.12f : -7f + z * 0.28f;
                var c = new Vector3(mx + x, y, mz + z);
                b.Box(c + new Vector3(-w * 0.5f, -8f, -l * 0.5f), c + new Vector3(w * 0.5f, k, l * 0.5f), Paint.City);
                float h = l * 0.5f + 0.4f, x0 = c.x - w * 0.5f - 0.25f, x1 = c.x + w * 0.5f + 0.25f, ey = y + k;
                var tile = (Paint)((int)Paint.RoofBlue + i % 3);
                Vector3 a0 = new Vector3(x0, ey, c.z - h), a1 = new Vector3(x1, ey, c.z - h), t0 = new Vector3(x0, ey + 1.5f, c.z);
                Vector3 t1 = new Vector3(x1, ey + 1.5f, c.z), b0 = new Vector3(x0, ey, c.z + h), b1 = new Vector3(x1, ey, c.z + h);
                b.Face(tile, a0, t0, t1, a1);
                b.Face(tile, t0, b0, b1, t1);
                b.Face(tile, a0, b0, t0);
                b.Face(tile, a1, t1, b1);
                if (i % 2 == 0) continue;
                var q = new Vector3(c.x + o, ey - 0.8f, c.z - l * 0.5f - 0.03f);
                b.Face(Paint.CityWindow, q + new Vector3(-0.25f, -0.3f, 0f), q + new Vector3(-0.25f, 0.3f, 0f), q + new Vector3(0.25f, 0.3f, 0f), q + new Vector3(0.25f, -0.3f, 0f));
            }
            return b;
        }
    }
}
