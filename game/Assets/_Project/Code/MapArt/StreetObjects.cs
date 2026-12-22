using System;
using System.Collections.Generic;
using CanapRena.Level;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// The things standing on the maps: crates, round things that bounce, lamps, garlands, bones, rigging. Sizes in metres from
    /// docs/art/map/src/objets.js. Never goes through <see cref="SurfaceNets"/>, which is for the ground and the houses: the ground is
    /// painted, the objects are manufactured. The footprint stays the one of the map cells.
    /// </summary>
    public static class StreetObjects
    {
        const float Lift = 0.03f; // off the uneven ground, so that the outline closes under the object too

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>The object as it stands now; <paramref name="stands"/>(cell) = this cell is not broken yet.</summary>
        public static void Build(ObjectMesh b, StreetProp p, ObjectSkin skin, int mapWidth, Func<int, bool> stands)
        {
            if (p.Look != "crate" && p.Look != "jar")
            {
                if (!stands(p.Cells[0])) return;
                b.Origin = V((p.X0 + p.X1 + 1) * 0.5f, p.Level + Lift, (p.Z0 + p.Z1 + 1) * 0.5f);
                switch (p.Look)
                {
                    case "bell": Bell(b, skin); break;
                    case "bollard": Bollard(b, skin); break;
                    case "capstan": Capstan(b, skin); break;
                    case "cocoon": Cocoon(b, skin); break;
                    case "crystal": Crystal(b, skin); break;
                    case "mast": Mast(b, skin); break;
                    default: b.Block(skin.Corner, V(p.X1 - p.X0 + 0.9f, 1f, p.Z1 - p.Z0 + 0.9f), 0.05f, V(0f, 0.5f, 0f)); break;
                }
                return;
            }
            for (int z = p.Z0; z <= p.Z1; z++)
                for (int x = p.X0; x <= p.X1; x++)
                {
                    int row = z * mapWidth;
                    bool Here(int cx) => cx <= p.X1 && p.Cells.Contains(row + cx) && stands(row + cx);
                    if (!Here(x)) continue;
                    if (p.Look == "jar") { b.Origin = V(x + 0.5f, p.Level + Lift, z + 0.5f); Jar(b, skin); continue; }
                    int length = Here(x + 1) ? 2 : 1; // two cells in a row = one long crate; what is left of it is a small one
                    Crate(b, skin, V(x + length * 0.5f, p.Level + Lift, z + 0.5f), length);
                    x += length - 1;
                }
        }

        // Frame, panels set back 5 cm, three lid slats per metre, iron corners. The long one is the same crate continued, never stretched.
        static void Crate(ObjectMesh b, ObjectSkin skin, Vector3 foot, int length)
        {
            b.Origin = foot;
            ObjectPaint wood = skin.Panel, slat = skin.Frame, iron = skin.Corner;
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
        static void Bell(ObjectMesh b, ObjectSkin skin)
        {
            ObjectPaint bronze = skin.Bounce, pale = skin.BounceLight, iron = skin.Corner;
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

        // The other round things: same sign, a dark body and two pale bands that stick out.
        static void Bollard(ObjectMesh b, ObjectSkin k)
        {
            b.Turned(k.Bounce, new[] { V(0f, 0f, 1f), V(0.47f, 0f, 1.5f), V(0.48f, 0.05f, 1f), V(0.44f, 0.3f, 1f) });
            b.Turned(k.BounceLight, new[] { V(0.44f, 0.3f, 1f), V(0.49f, 0.3f, 1.3f), V(0.49f, 0.45f, 1.5f), V(0.42f, 0.45f, 1f) });
            b.Turned(k.Bounce, new[] { V(0.42f, 0.45f, 1f), V(0.4f, 0.8f, 1f) });
            b.Turned(k.BounceLight, new[] { V(0.4f, 0.8f, 1f), V(0.45f, 0.8f, 1.3f), V(0.45f, 0.95f, 1.5f), V(0.4f, 0.95f, 1f) });
            b.Turned(k.Bounce, new[] { V(0.4f, 0.95f, 1f), V(0.48f, 1.05f, 1.5f), V(0.44f, 1.2f, 1.2f), V(0.26f, 1.3f, 1f), V(0f, 1.33f, 1f) });
        }

        static void Capstan(ObjectMesh b, ObjectSkin k)
        {
            b.Turned(k.Bounce, new[] { V(0f, 0f, 1f), V(0.48f, 0f, 1.5f), V(0.48f, 0.12f, 1.4f), V(0.36f, 0.2f, 1f), V(0.33f, 0.34f, 1f) });
            b.Turned(k.BounceLight, new[] { V(0.33f, 0.34f, 1f), V(0.4f, 0.34f, 1.3f), V(0.4f, 0.48f, 1.5f), V(0.32f, 0.48f, 1f) });
            b.Turned(k.Bounce, new[] { V(0.32f, 0.48f, 1f), V(0.34f, 0.76f, 1f) });
            b.Turned(k.BounceLight, new[] { V(0.34f, 0.76f, 1f), V(0.42f, 0.76f, 1.3f), V(0.42f, 0.9f, 1.5f), V(0.36f, 0.9f, 1f) });
            b.Turned(k.Bounce, new[] { V(0.36f, 0.9f, 1f), V(0.48f, 0.98f, 1.5f), V(0.48f, 1.2f, 1.5f), V(0.4f, 1.3f, 1.1f), V(0f, 1.33f, 1f) });
            b.Block(k.Frame, V(1.5f, 0.11f, 0.11f), 0.025f, V(0f, 1.09f, 0f));
            b.Block(k.Frame, V(0.11f, 0.11f, 1.5f), 0.025f, V(0f, 1.09f, 0f));
        }

        static void Cocoon(ObjectMesh b, ObjectSkin k)
        {
            b.Turned(k.Bounce, new[] { V(0f, 0f, 1f), V(0.7f, 0f, 1.3f), V(0.88f, 0.22f, 1f), V(0.95f, 0.5f, 1f) });
            b.Turned(k.BounceLight, new[] { V(0.95f, 0.5f, 1f), V(1f, 0.5f, 1.2f), V(1f, 0.66f, 1.4f), V(0.94f, 0.66f, 1f) });
            b.Turned(k.Bounce, new[] { V(0.94f, 0.66f, 1f), V(0.84f, 1f, 1f) });
            b.Turned(k.BounceLight, new[] { V(0.84f, 1f, 1f), V(0.89f, 1f, 1.2f), V(0.86f, 1.14f, 1.4f), V(0.78f, 1.14f, 1f) });
            b.Turned(k.Bounce, new[] { V(0.78f, 1.14f, 1f), V(0.58f, 1.4f, 1.1f), V(0.3f, 1.56f, 1.2f), V(0f, 1.6f, 1.2f) });
        }

        static void Crystal(ObjectMesh b, ObjectSkin k)
        {
            void Shard(float r, float h, Vector3 at, Quaternion turn)
            {
                b.Turned(k.Bounce, new[] { V(0f, 0f, 1f), V(r * 0.8f, 0f, 1f), V(r, h * 0.3f, 1f) }, 6, 0.3f, at, turn);
                b.Turned(k.BounceLight, new[] { V(r, h * 0.3f, 1f), V(r * 1.09f, h * 0.3f, 1.1f), V(r * 1.09f, h * 0.38f, 1.2f), V(r, h * 0.38f, 1f) }, 6, 0.3f, at, turn);
                b.Turned(k.Bounce, new[] { V(r, h * 0.38f, 1.12f), V(r, h * 0.58f, 1.12f) }, 6, 0.3f, at, turn);
                b.Turned(k.BounceLight, new[] { V(r, h * 0.58f, 1f), V(r * 1.09f, h * 0.58f, 1.1f), V(r * 1.09f, h * 0.66f, 1.2f), V(r, h * 0.66f, 1f) }, 6, 0.3f, at, turn);
                b.Turned(k.Bounce, new[] { V(r, h * 0.66f, 1.25f), V(r * 0.95f, h * 0.76f, 1.45f), V(0f, h, 1f) }, 6, 0.3f, at, turn);
            }
            Shard(0.38f, 1.75f, V(0f, 0f, 0f), Quaternion.Euler(4f, 0f, -5f));
            Shard(0.19f, 0.9f, V(0.26f, 0f, -0.22f), Quaternion.Euler(-16f, 0f, -22f));
            Shard(0.16f, 0.75f, V(-0.3f, 0f, -0.12f), Quaternion.Euler(-12f, 0f, 24f));
        }

        // Breaks: a clay pot in staves, held by two dark ropes.
        static void Jar(ObjectMesh b, ObjectSkin k)
        {
            const float phase = 0.39f;
            b.Turned(k.Frame, new[] { V(0f, 0f, 1f), V(0.3f, 0f, 1.2f), V(0.44f, 0.24f, 1f), V(0.46f, 0.5f, 1.12f), V(0.32f, 0.76f, 1.25f), V(0.24f, 0.84f, 1f) }, 8, phase);
            b.Turned(k.Panel, new[] { V(0.24f, 0.84f, 1f), V(0.33f, 0.84f, 1.4f), V(0.33f, 0.94f, 1.6f), V(0.22f, 0.94f, 0.5f), V(0f, 0.9f, 0.5f) }, 8, phase);
            b.Turned(k.Corner, new[] { V(0.42f, 0.22f, 1f), V(0.47f, 0.22f, 1.2f), V(0.485f, 0.3f, 1.4f), V(0.44f, 0.3f, 1f) }, 8, phase);
            b.Turned(k.Corner, new[] { V(0.42f, 0.54f, 1f), V(0.475f, 0.54f, 1.2f), V(0.44f, 0.62f, 1.4f), V(0.38f, 0.62f, 1f) }, 8, phase);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + phase;
                b.Rope(k.Panel, V(Mathf.Cos(a) * 0.445f, 0.24f, Mathf.Sin(a) * 0.445f), V(Mathf.Cos(a) * 0.465f, 0.5f, Mathf.Sin(a) * 0.465f), 0.022f);
            }
        }

        // Snapped at the height that blocks.
        static void Mast(ObjectMesh b, ObjectSkin k)
        {
            b.Turned(k.Corner, new[] { V(0f, 0f, 1f), V(0.5f, 0f, 1.3f), V(0.5f, 0.2f, 1.5f), V(0.38f, 0.26f, 1f), V(0f, 0.26f, 1f) }, 12);
            b.Turned(k.Frame, new[] { V(0.38f, 0.2f, 1f), V(0.35f, 2.8f, 1.4f), V(0.12f, 3.15f, 1.3f), V(0f, 2.95f, 1f) }, 8, 0.2f);
            foreach (float y in new[] { 0.9f, 2.1f }) b.Turned(k.Corner, new[] { V(0.36f, y, 1f), V(0.41f, y, 1.3f), V(0.41f, y + 0.12f, 1.5f), V(0.36f, y + 0.12f, 1f) }, 8, 0.2f);
        }

        static readonly ObjectPaint Bone = new ObjectPaint(0xE2D3B0), BoneShade = new ObjectPaint(0xA8906E), Hollow = new ObjectPaint(0x4A3F4A);
        static readonly ObjectPaint Cloth = new ObjectPaint(0xF0E3C4), Jade = new ObjectPaint(0x2F6A6C), JadeLight = new ObjectPaint(0xBFE3D6);

        /// <summary>Decor without collision (what stops spells around it is in the map cells).</summary>
        public static void Thing(ObjectMesh b, in ArenaThing t, ObjectSkin skin)
        {
            b.Origin = t.At;
            var turn = Quaternion.Euler(0f, t.YawDegrees, 0f);
            Vector3 ahead = turn * Vector3.forward, right = turn * Vector3.right, up = Vector3.up;
            float s = t.Size;
            switch (t.Kind)
            {
                case "tower-roof":
                    b.Turned(skin.Roof, new[] { V(0f, 0f, 1f), V(2.5f, 0f, 1.4f), V(2.5f, 0.16f, 1f), V(0.35f, 1.7f, 1.4f), V(0f, 1.9f, 1f) }, 4, Mathf.PI / 4f);
                    b.Block(skin.BounceLight, V(0.3f, 0.5f, 0.3f), 0.05f, V(0f, 1.95f, 0f));
                    break;
                case "rib":
                {
                    var line = RibLine(t);
                    var width = new float[line.Length];
                    for (int i = 0; i < width.Length; i++) width[i] = Mathf.Lerp(0.38f, 0.1f, i / (width.Length - 1f));
                    b.Tube(Bone, line, width, 6);
                    b.Turned(BoneShade, new[] { V(0.3f, 0f, 1f), V(0.5f, 0f, 1.2f), V(0.44f, 0.22f, 1.4f), V(0.3f, 0.22f, 1f) }, 8);
                    break;
                }
                case "skull":
                {
                    void Bar(ObjectPaint p, float r0, float r1, params Vector3[] line)
                    {
                        var w = new float[line.Length];
                        for (int i = 0; i < w.Length; i++)
                        {
                            w[i] = Mathf.Lerp(r0, r1, i / (w.Length - 1f)) * s;
                            line[i] = (right * line[i].x + up * line[i].y + ahead * line[i].z) * s;
                        }
                        b.Tube(p, line, w, 7);
                    }
                    // cranium, muzzle, jaw, sockets, nostrils, two horns laid back
                    b.Tube(Bone, new[] { (ahead * -0.95f + up * 0.75f) * s, (ahead * -0.5f + up * 0.85f) * s, (ahead * 0.45f + up * 0.75f) * s, (ahead * 0.95f + up * 0.6f) * s }, new[] { 0.55f * s, 0.92f * s, 0.86f * s, 0.5f * s }, 9);
                    Bar(Bone, 0.62f, 0.4f, V(0f, 0.62f, 0.7f), V(0f, 0.56f, 1.7f), V(0f, 0.5f, 2.6f));
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Bar(BoneShade, 0.3f, 0.2f, V(side * 0.3f, 0.16f, 0.4f), V(side * 0.26f, 0.14f, 2.4f));
                        Bar(Hollow, 0.24f, 0.2f, V(side * 0.42f, 1.12f, 0.5f), V(side * 0.56f, 1.24f, 0.62f));
                        Bar(Hollow, 0.1f, 0.08f, V(side * 0.15f, 0.8f, 2.2f), V(side * 0.18f, 0.9f, 2.3f));
                        Bar(Bone, 0.26f, 0.04f, V(side * 0.5f, 1.3f, -0.3f), V(side * 0.95f, 1.75f, -0.8f), V(side * 1.15f, 1.85f, -1.5f), V(side * 1.05f, 1.65f, -2.2f));
                    }
                    break;
                }
                case "ring": // jade ring on a finger: on two feet, high enough to walk under
                {
                    const int n = 14;
                    var line = new Vector3[n + 3];
                    var width = new float[n + 3];
                    line[0] = right * s;
                    for (int i = 0; i <= n; i++) { float a = i * Mathf.PI / n; line[i + 1] = right * (Mathf.Cos(a) * s) + up * (0.9f + Mathf.Sin(a) * s * 0.85f); }
                    line[n + 2] = -right * s;
                    for (int i = 0; i < width.Length; i++) width[i] = 0.36f;
                    b.Tube(Jade, line, width, 8);
                    foreach (float side in new[] { -1f, 1f })
                        foreach (float y in new[] { 0.35f, 0.8f }) b.Turned(JadeLight, new[] { V(0.3f, 0f, 1f), V(0.43f, 0f, 1.2f), V(0.43f, 0.14f, 1.3f), V(0.3f, 0.14f, 1f) }, 12, 0f, right * (side * s) + up * y);
                    break;
                }
                case "sail": // yard fallen on the rail, its sail rolled around it
                    b.Tube(skin.Frame, new[] { V(-4.6f, 0.1f, 0f), V(4.8f, 0.35f, 0f) }, new[] { 0.16f, 0.12f }, 8);
                    b.Tube(Cloth, new[] { V(-3.6f, 0.05f, 0f), V(-3.2f, 0.05f, 0f), V(-0.4f, 0.1f, 0.05f), V(2.6f, 0.2f, 0f), V(3.6f, 0.26f, 0f) }, new[] { 0.18f, 0.42f, 0.55f, 0.46f, 0.18f }, 9);
                    foreach (float x in new[] { -2.4f, -0.4f, 1.6f }) b.Turned(skin.Corner, new[] { V(0.4f, 0f, 1f), V(0.58f, 0f, 1.2f), V(0.58f, 0.12f, 1.3f), V(0.4f, 0.12f, 1f) }, 9, 0f, V(x, 0.12f, 0f), Quaternion.Euler(0f, 0f, -90f));
                    break;
                case "bowsprit":
                    b.Tube(skin.Frame, new[] { ahead * -2.5f - up * 0.2f, ahead * 1f + up * 0.6f, ahead * 5f + up * 1.9f }, new[] { 0.32f, 0.28f, 0.12f }, 8);
                    b.Tube(skin.Corner, new[] { ahead * 0.6f + up * 0.5f, ahead * 0.95f + up * 0.6f }, new[] { 0.36f, 0.36f }, 8);
                    break;
            }
        }

        // Out of the ground, outwards, then over the spine.
        static Vector3[] RibLine(in ArenaThing t)
        {
            var outwards = Quaternion.Euler(0f, t.YawDegrees, 0f) * Vector3.forward;
            const int n = 7;
            var line = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (n - 1f);
                line[i] = Vector3.up * (Mathf.Sin(u * 1.75f) * t.Size - 0.3f * (1f - u)) + outwards * (0.45f * Mathf.Sin(u * Mathf.PI * 0.6f) - 2.1f * u * u);
            }
            return line;
        }

        /// <summary>Balls that cover a thing: a player behind them is hidden (the sim knows nothing of this decor).</summary>
        public static void Shape(ArenaThing t, List<Vector4> into)
        {
            var turn = Quaternion.Euler(0f, t.YawDegrees, 0f);
            void Ball(Vector3 p, float r) { p += t.At; into.Add(new Vector4(p.x, p.y, p.z, r)); }
            switch (t.Kind)
            {
                case "rib": foreach (var p in RibLine(t)) Ball(p, 0.45f); break;
                case "skull": for (int i = 0; i < 4; i++) Ball(turn * new Vector3(0f, 0.8f, i * 0.9f - 0.5f) * t.Size, 0.8f * t.Size); break;
                case "ring":
                    for (int i = 0; i <= 8; i++)
                        Ball(turn * Vector3.right * (Mathf.Cos(i * Mathf.PI / 8f) * t.Size) + Vector3.up * (0.9f + Mathf.Sin(i * Mathf.PI / 8f) * t.Size * 0.85f), 0.5f);
                    break;
                case "sail": for (int i = -4; i <= 4; i++) Ball(Vector3.right * i, 0.6f); break;
                case "tower-roof": for (int i = 0; i < 4; i++) Ball(new Vector3((i & 1) * 2f - 1f, 0.5f, (i >> 1) * 2f - 1f), 1.2f); break;
            }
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
        public static ObjectMesh Splinter(ObjectSkin skin, bool iron)
        {
            var b = new ObjectMesh();
            if (iron) b.Block(skin.Corner, V(0.2f, 0.2f, 0.2f), 0.03f, Vector3.zero);
            else b.Block(skin.Frame, V(0.5f, 0.09f, 0.2f), 0.025f, Vector3.zero);
            return b;
        }
    }
}
