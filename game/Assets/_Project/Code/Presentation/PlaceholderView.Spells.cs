using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Grey shapes of the first lot of spells (SORTS_V3 §1 and §7): one silhouette per family, at the real size of what hurts. Never a player's colour.</summary>
    public sealed partial class PlaceholderView
    {
        static readonly Color IceDark = new Color32(0x3E, 0x92, 0xB8, 0xFF);

        // ---- ice: matte facets at ground level, no curve ----

        /// <summary>The spike is one long point, a shard a short one.</summary>
        bool DrawSpike(ProjectileState p)
        {
            if (p.SplitShards <= 0 && !p.Shard) return false;
            var look = Quaternion.LookRotation(Planar(p.Direction), Vector3.up);
            float length = p.Shard ? 0.7f : 1.3f, height = p.Shard ? 0.35f : 0.55f, width = Mathf.Max(0.3f, p.Radius * 2f);
            var at = p.Position + Vector3.up * (height * 0.5f + GroundOffset);
            Draw(Shape.Spike, at, look, new Vector3(width, height, length), Frost);
            Draw(Shape.Cube, Ground(at) + Vector3.up * 0.02f, look, new Vector3(width * 1.2f, 0.02f, length * 1.3f), IceTrack); // a dark track: pale ice is lost on a pale street
            if (!p.Shard) Draw(Shape.Spike, at - p.Direction * 0.5f + Vector3.up * 0.1f, look * Quaternion.Euler(-24f, 0f, 0f), new Vector3(width * 0.8f, height, 0.8f), IceDark);
            return true;
        }

        // ---- lightning: a broken line on the ground, no solid mass ----

        bool DrawZigzag(ProjectileState p)
        {
            if (p.Corners == null) return false;
            for (int i = 0; i < p.Corners.Count; i++)
            {
                bool head = i + 1 == p.Corners.Count;
                Vector3 a = p.Corners[i], b = head ? p.Position : p.Corners[i + 1];
                Crackle(a, b, head ? 0.16f : 0.08f, head ? White : Shock, i * 7 + (head ? Mathf.FloorToInt(_time * 24f) : 0));
            }
            Draw(Shape.Spike, Ground(p.Position) + Vector3.up * 0.2f, Quaternion.LookRotation(Planar(p.Direction), Vector3.up), new Vector3(p.Radius * 2f, 0.3f, 0.7f), White);
            return true;
        }

        /// <summary>A jagged stroke lying on the ground from a to b.</summary>
        void Crackle(Vector3 a, Vector3 b, float width, Color color, int seed)
        {
            Vector3 along = b - a;
            along.y = 0f;
            float length = along.magnitude;
            if (length < 0.05f) return;
            Vector3 dir = along / length, side = new Vector3(dir.z, 0f, -dir.x), from = a;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / 0.6f));
            for (int i = 1; i <= n; i++)
            {
                float jag = i == n ? 0f : (Mathf.Repeat(Mathf.Sin((seed + i) * 12.9898f) * 43758.5f, 1f) - 0.5f) * 0.45f;
                Vector3 to = a + dir * (length * i / n) + side * jag;
                Vector3 step = to - from;
                Draw(Shape.Cube, Ground((from + to) * 0.5f) + Vector3.up * 0.06f, Quaternion.LookRotation(step, Vector3.up), new Vector3(width, 0.05f, step.magnitude + width * 0.5f), color);
                from = to;
            }
        }

        /// <summary>The moving things of the lot, read from the world each frame.</summary>
        void DrawLot(GameplayWorld world)
        {
            DrawWaves(world);
            DrawTornadoes(world);
            DrawWalls(world);
            DrawShadows(world);
            for (int i = 0; i < world.Lines.Count; i++) // Éclair: the thread shows where it will strike
            {
                var line = world.Lines[i];
                Draw(Shape.Cube, line.From + line.Direction * (line.Length * 0.5f) + Vector3.up * 0.8f, Quaternion.LookRotation(line.Direction, Vector3.up), new Vector3(0.05f, 0.05f, line.Length), Element(line.Tags));
            }
        }

        // ---- shadow: a flat cutout standing up, smaller than a player, no ring, no face, its caster's sign cut through the chest ----

        void DrawShadows(GameplayWorld world)
        {
            var shadows = world.Shadows;
            for (int i = 0; i < shadows.Count; i++)
            {
                var s = shadows[i];
                if (s.Remaining < 0.5f && Mathf.Repeat(_time, 0.16f) < 0.06f) continue; // about to go
                Draw(Shape.Shade0 + s.OwnerId % 4, s.Position + Vector3.up * GroundOffset, FaceCamera(), Vector3.one * (s.Radius / 0.4f), Shadow);
            }
        }

        static Quaternion FaceCamera()
        {
            var cam = Camera.main;
            return cam == null ? Quaternion.identity : Quaternion.LookRotation(Planar(cam.transform.forward), Vector3.up);
        }

        void OnShadowEvent(GameplayEvent e)
        {
            if (e.Kind == GameplayEventKind.ShadowBroken)
            {   // torn: three rags falling apart
                for (int i = -1; i <= 1; i++)
                    Add(Shape.Cube, e.Position + FaceCamera() * new Vector3(i * 0.35f, 0.7f - 0.15f * Mathf.Abs(i), 0f), FaceCamera() * Quaternion.Euler(0f, 0f, 30f * i + 12f), new Vector3(0.22f, 0.6f, 0.02f), Shadow, 0.25f);
                return;
            }
            if (e.Kind == GameplayEventKind.ShadowCopy)
            {   // where the blow will come again: a dark cross on the ground until it falls
                for (int i = -1; i <= 1; i += 2)
                    Add(Shape.Cube, Ground(e.Position) + Vector3.up * 0.02f, Quaternion.Euler(0f, 45f * i, 0f), new Vector3(0.14f, 0.02f, 1.1f), Shadow, e.Amount);
                return;
            }
            // the blow: a dark flat stroke, as long as the reach
            Add(Shape.Cube, Ground(e.Position + e.Direction * (e.Amount * 0.5f)) + Vector3.up * 0.6f, Quaternion.LookRotation(Planar(e.Direction), Vector3.up), new Vector3(0.5f, 0.03f, e.Amount), Shadow, 0.14f);
        }

        // ---- stone: few big lumps, no light. The blocks standing are drawn with the terrain ----

        void DrawWalls(GameplayWorld world)
        {
            var walls = world.Walls;
            for (int i = 0; i < walls.Count; i++)
            {
                var w = walls[i];
                var look = Quaternion.LookRotation(w.Direction, Vector3.up);
                Vector3 side = new Vector3(w.Direction.z, 0f, -w.Direction.x), far = w.Center + w.Direction * w.Reach;
                if (!w.Falling)
                {   // where it would land: two corners on the ground
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Draw(Shape.Cube, Ground(far + side * (s * (w.HalfWidth - 0.2f))), look, new Vector3(0.4f, 0.02f, 0.06f), White);
                        Draw(Shape.Cube, Ground(far + side * (s * w.HalfWidth) - w.Direction * 0.2f), look, new Vector3(0.06f, 0.02f, 0.4f), White);
                    }
                    continue;
                }
                float k = 1f - w.FallLeft / Mathf.Max(0.01f, w.FallSeconds);
                Draw(Shape.Cube, Ground(w.Center + w.Direction * (w.Reach * 0.5f)), look, new Vector3(w.HalfWidth * 2f, 0.03f, w.Reach), Mathf.Repeat(_time, 0.12f) < 0.06f ? White : Stone);
                Slab(w.Center, w.Direction, w.HalfWidth, w.Reach, k * k * 88f);
            }
        }

        /// <summary>The wall tilting over its foot: three big lumps side by side, as long as the area it hits.</summary>
        void Slab(Vector3 foot, Vector3 direction, float halfWidth, float reach, float degrees)
        {
            var tilt = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(degrees, 0f, 0f);
            Vector3 side = new Vector3(direction.z, 0f, -direction.x), up = tilt * Vector3.up;
            float height = Mathf.Lerp(1.1f, reach, degrees / 88f);
            for (int n = -1; n <= 1; n++)
                Draw(Shape.Cube, foot + side * (n * halfWidth * 0.667f) + up * (height * 0.5f) + Vector3.up * 0.2f, tilt,
                    new Vector3(halfWidth * 0.63f, height * (n == 0 ? 1f : 0.93f), 0.4f), Stone);
        }

        // ---- wind: four thin curved strokes that turn, almost nothing ----

        void DrawTornadoes(GameplayWorld world)
        {
            var list = world.Tornadoes;
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[i];
                for (int n = 0; n < 4; n++) // the funnel: the lowest stroke is the size of the core
                    Draw(Shape.Arc, t.Position + new Vector3(Mathf.Sin(_time * 3f + n) * 0.06f, 0.12f + 0.42f * n, Mathf.Cos(_time * 3f + n) * 0.06f),
                        Quaternion.Euler(0f, _time * (620f - 60f * n) + 130f * n, 0f), Flat(t.CoreRadius * (1f + 0.22f * n)), n % 2 == 0 ? Wind : White);
                for (int n = 0; n < 3; n++) // how far it draws: short strokes sliding inward on the ground
                {
                    float k = Mathf.Repeat(_time * 0.6f + n / 3f, 1f);
                    float a = (_time * 90f + n * 120f) * Mathf.Deg2Rad;
                    float r = Mathf.Lerp(t.PullRadius, t.CoreRadius, k);
                    var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Draw(Shape.Cube, Ground(t.Position + dir * r), Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up) - dir * 0.6f, Vector3.up), new Vector3(0.05f, 0.02f, 0.6f), Wind);
                }
            }
        }

        // ---- water: a low sheet, a shiny curved edge, no point ----

        static readonly Color IceTrack = new Color32(0x1C, 0x3A, 0x4C, 0xFF);

        void DrawWaves(GameplayWorld world)
        {
            var waves = world.Waves;
            for (int i = 0; i < waves.Count; i++)
            {
                var w = waves[i];
                var look = Quaternion.LookRotation(w.Direction, Vector3.up);
                float lane = w.HalfWidth * 2f / WaveState.Lanes;
                for (int n = 0; n < WaveState.Lanes; n++)
                {
                    if (!w.Open[n]) continue;
                    var at = Ground(w.LanePoint(n)) - w.Direction * 0.35f;
                    float bulge = 1f - 0.25f * Mathf.Abs(n - (WaveState.Lanes - 1) * 0.5f) / (WaveState.Lanes * 0.5f); // higher in the middle
                    Draw(Shape.WaveSheet, at, look, new Vector3(lane, 0.6f * bulge, 0.9f), Water);
                    Draw(Shape.Cube, at + Vector3.up * (0.6f * bulge) + w.Direction * 0.3f, look, new Vector3(lane, 0.06f, 0.14f), White); // the lip
                    Draw(Shape.Cube, at - w.Direction * 0.5f, look, new Vector3(lane, 0.02f, 1.1f), Water); // the wet ground it leaves behind
                }
            }
        }

        void OnSpellMoment(GameplayEvent e)
        {
            if ((e.Tags & AugTag.STONE) != 0)
            {   // the wall flat on the ground, for a moment
                var look = Quaternion.LookRotation(Planar(e.Direction), Vector3.up);
                Add(Shape.Cube, e.Position + Vector3.up * 0.15f, look, new Vector3(e.Amount * 2f, 0.3f, 2f), Stone, 0.3f);
                Add(Shape.Ring, Ground(e.Position), Quaternion.identity, Flat(e.Amount + 0.5f), White, 0.15f, grow: true);
            }
            if ((e.Tags & AugTag.SHOCK) != 0) // a corner: a small spark, taller with each turn
                Add(Shape.Cube, Ground(e.Position) + Vector3.up * 0.3f, Quaternion.Euler(0f, 45f, 20f), new Vector3(0.1f, 0.4f + 0.2f * e.Amount, 0.1f), White, 0.12f);
            if ((e.Tags & AugTag.FROST) != 0)
                for (int i = -1; i <= 1; i++) // the break: points standing up behind the target
                    Add(Shape.Spike, Ground(e.Position) + Vector3.up * 0.3f, Quaternion.LookRotation(Planar(e.Direction), Vector3.up) * Quaternion.Euler(-35f, i * 35f, 0f),
                        new Vector3(0.25f, 0.25f, 0.8f), i == 0 ? White : Frost, 0.18f);
        }

        // ---- meshes ----

        /// <summary>A four-sided point along +Z, one unit long, wide and high: flat facets.</summary>
        static Mesh SpikeMesh()
        {
            Vector3 tip = new Vector3(0f, 0f, 0.5f), tail = new Vector3(0f, 0f, -0.5f);
            Vector3[] ring = { new Vector3(0.5f, 0f, -0.2f), new Vector3(0f, 0.5f, -0.2f), new Vector3(-0.5f, 0f, -0.2f), new Vector3(0f, -0.5f, -0.2f) };
            var vertices = new Vector3[24];
            int n = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 4];
                vertices[n++] = tip; vertices[n++] = a; vertices[n++] = b;
                vertices[n++] = tail; vertices[n++] = b; vertices[n++] = a;
            }
            return Facets(vertices);
        }

        /// <summary>A rolled sheet along X: flat behind, rising and leaning over in front. One unit wide and high.</summary>
        static Mesh WaveMesh()
        {
            Vector2[] profile = { new Vector2(-0.5f, 0f), new Vector2(-0.1f, 0.28f), new Vector2(0.15f, 0.72f), new Vector2(0.42f, 1f), new Vector2(0.3f, 0.6f), new Vector2(0.25f, 0f) }; // z, y
            var vertices = new System.Collections.Generic.List<Vector3>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(a); vertices.Add(c); vertices.Add(d); }
            Vector3 At(int i, float x) => new Vector3(x, profile[i].y, profile[i].x);
            for (int i = 0; i + 1 < profile.Length; i++) Quad(At(i, -0.5f), At(i + 1, -0.5f), At(i + 1, 0.5f), At(i, 0.5f));
            for (int i = 1; i + 1 < profile.Length; i++)
            {
                vertices.Add(At(0, 0.5f)); vertices.Add(At(i, 0.5f)); vertices.Add(At(i + 1, 0.5f));
                vertices.Add(At(0, -0.5f)); vertices.Add(At(i + 1, -0.5f)); vertices.Add(At(i, -0.5f));
            }
            return Facets(vertices.ToArray());
        }

        /// <summary>The silhouette of a shadow in the XY plane, 1.4 m high, with the sign of player <paramref name="sign"/> (circle, triangle, square, diamond) cut out: the ground shows through.</summary>
        static Mesh ShadeMesh(int sign)
        {
            const float cell = 0.02f;
            const int columns = 34, rows = 70;
            bool Inside(float x, float y)
            {
                float ax = Mathf.Abs(x), top = y - 1.19f;
                bool head = x * x + top * top < 0.2f * 0.2f;
                float half = y > 0.9f ? Mathf.Lerp(0.26f, 0.12f, (y - 0.9f) / 0.14f) : Mathf.Lerp(0.33f, 0.26f, y / 0.9f);
                bool body = y < 1.04f && ax < half && y > 0.06f + 0.24f * Mathf.PingPong((x + 1f) * 9f, 1f); // frayed bottom
                if (!head && !body) return false;
                float dx = ax, dy = y - 0.7f;
                switch (sign)
                {
                    case 0: return dx * dx + dy * dy > 0.15f * 0.15f;
                    case 1: return !(dy > -0.13f && dx < (0.17f - dy) * 0.56f);
                    case 2: return Mathf.Max(dx, Mathf.Abs(dy)) > 0.13f;
                    default: return dx + Mathf.Abs(dy) > 0.185f;
                }
            }
            var vertices = new System.Collections.Generic.List<Vector3>();
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++)
                {
                    int from = c;
                    while (c < columns && Inside((c - columns * 0.5f + 0.5f) * cell, (r + 0.5f) * cell)) c++;
                    if (c == from) continue;
                    float x0 = (from - columns * 0.5f) * cell, x1 = (c - columns * 0.5f) * cell, y0 = r * cell, y1 = y0 + cell;
                    Vector3 a = new Vector3(x0, y0), b = new Vector3(x0, y1), d = new Vector3(x1, y1), e = new Vector3(x1, y0);
                    vertices.AddRange(new[] { a, b, d, a, d, e, a, d, b, a, e, d }); // both faces
                }
            return Facets(vertices.ToArray());
        }

        /// <summary>A mesh of separate triangles (one flat normal each).</summary>
        static Mesh Facets(Vector3[] vertices)
        {
            var triangles = new int[vertices.Length];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "Placeholder", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
