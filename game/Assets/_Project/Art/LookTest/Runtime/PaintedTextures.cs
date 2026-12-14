using UnityEngine;

namespace CanapRena.LookTest
{
    /// <summary>One texture per decor kit (plus one for the characters). Several block types can share a kit.</summary>
    public enum Kit
    {
        Floor = 0,
        Wall = 1,
        Cover = 2,
        Destructible = 3,
        Pillar = 4,
        Edge = 5,
        Player = 6,
    }

    /// <summary>
    /// Procedural albedo textures for the A/B look test, no binary asset. "Painted" = brush strokes, worn edges, moss,
    /// light partly baked in (look A). "Flat" = solid colour with only the readability marks (joints, cracks, rims): look B.
    /// Palette: docs/art/BIBLE_DA.md section 3. Readability codes: section 4 (cracks + warm rim = destructible, light rim = fall edge).
    /// </summary>
    public static class PaintedTextures
    {
        const int KitCount = 7;
        static Texture2D[] _painted = new Texture2D[KitCount];
        static Texture2D[] _flat = new Texture2D[KitCount];
        static Texture2D[] _marks = new Texture2D[KitCount];
        static Texture2D _world;
        static Texture2D _noMarks;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _painted = new Texture2D[KitCount];
            _flat = new Texture2D[KitCount];
            _marks = new Texture2D[KitCount];
            _world = null;
            _noMarks = null;
        }

        struct Style
        {
            public Color Base, Alt, Joint;
            public float Variation;   // weight of the Alt tone patches
            public float StrokeAmp;   // brush stroke brightness amplitude
            public float Angle;       // stroke direction (radians)
            public float Stretch;     // stroke anisotropy
            public float JointWidth;  // 0 = no joints
            public float Moss;        // 0..1
            public bool Cracks;
            public bool WarmRim;
            public bool LightRim;
            public float Seed;
        }

        static Color Hex(uint rgb) => new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);

        // Palette section 3: floor #B9A58A, joints #6F6254 (never darker), wall #8A7D70 (warm stone: no green-blue), moss #6E7F5A, warm light #FFC77A.
        static Style StyleOf(Kit kit)
        {
            switch (kit)
            {
                case Kit.Floor:
                    return new Style { Base = Hex(0xB9A58A), Alt = Hex(0xC6B396), Joint = Hex(0x6F6254), Variation = 0.5f, StrokeAmp = 0.07f, Angle = 0.35f, Stretch = 5f, JointWidth = 0.012f, Moss = 0.25f, Seed = 1.7f };
                case Kit.Wall:
                    return new Style { Base = Hex(0x8A7D70), Alt = Hex(0x7E7165), Joint = Hex(0x54483E), Variation = 0.8f, StrokeAmp = 0.15f, Angle = 1.3f, Stretch = 4f, JointWidth = 0.016f, Moss = 0.4f, Seed = 4.2f };
                case Kit.Cover:
                    return new Style { Base = Hex(0x8E7456), Alt = Hex(0x7B6249), Joint = Hex(0x4F3F30), Variation = 0.7f, StrokeAmp = 0.16f, Angle = 0.05f, Stretch = 7f, JointWidth = 0.02f, Moss = 0f, Seed = 7.9f };
                case Kit.Destructible:
                    return new Style { Base = Hex(0xA88F66), Alt = Hex(0x95794F), Joint = Hex(0x4F3F30), Variation = 0.7f, StrokeAmp = 0.14f, Angle = 0.05f, Stretch = 6f, JointWidth = 0f, Moss = 0f, Cracks = true, WarmRim = true, Seed = 11.3f };
                case Kit.Pillar:
                    return new Style { Base = Hex(0x857F84), Alt = Hex(0x716C77), Joint = Hex(0x4A4650), Variation = 0.8f, StrokeAmp = 0.13f, Angle = 1.1f, Stretch = 4f, JointWidth = 0f, Moss = 0f, Cracks = true, WarmRim = true, Seed = 15.8f };
                case Kit.Edge:
                    return new Style { Base = Hex(0x6F6254), Alt = Hex(0x7C6E5E), Joint = Hex(0x6F6254), Variation = 0.5f, StrokeAmp = 0.07f, Angle = 0.35f, Stretch = 5f, JointWidth = 0f, Moss = 0f, LightRim = true, Seed = 19.1f };
                default:
                    return new Style { Base = Color.white, Alt = new Color(0.9f, 0.9f, 0.96f), Joint = Color.white, Variation = 0.5f, StrokeAmp = 0.1f, Angle = 0.8f, Stretch = 4f, JointWidth = 0f, Moss = 0f, Seed = 23.4f };
            }
        }

        public static Texture2D Get(Kit kit, bool painted)
        {
            var cache = painted ? _painted : _flat;
            int k = (int)kit;
            if (cache[k] != null) return cache[k];
            const int size = 512; // 1024 froze the first F1/F2 for seconds (synchronous managed noise)
            cache[k] = Build(kit, painted, size);
            return cache[k];
        }

        /// <summary>Frees every generated texture (editor capture tool).</summary>
        public static void Clear()
        {
            for (int i = 0; i < KitCount; i++)
            {
                Destroy(_painted[i]);
                Destroy(_flat[i]);
                Destroy(_marks[i]);
            }
            Destroy(_world);
            Destroy(_noMarks);
            ResetStatics();
        }

        static void Destroy(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        static Texture2D Build(Kit kit, bool painted, int size)
        {
            var style = StyleOf(kit);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                px[y * size + x] = kit == Kit.Player ? ShadePlayer(style, u, v, painted) : Shade(kit, style, u, v, painted);
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            {
                name = "LookTex_" + (painted ? "A_" : "B_") + kit,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4,
            };
            tex.SetPixels32(px);
            tex.Apply(true, true); // GPU only: no CPU copy kept
            return tex;
        }

        static Color32 ShadePlayer(Style s, float u, float v, bool painted)
        {
            if (!painted) return new Color32(255, 255, 255, 255);
            // Near-white brush texture (mean about 0.95) multiplied by the player colour: the 4 hues stay distinct.
            float ca = Mathf.Cos(s.Angle), sa = Mathf.Sin(s.Angle);
            float ru = u * ca - v * sa, rv = u * sa + v * ca;
            float st = Step(0.35f, 0.65f, ValueNoise(ru * 3f + s.Seed, rv * 3f * s.Stretch + s.Seed));
            float fine = ValueNoise(ru * 8f + 3f, rv * 40f + 5f);
            float k = 0.96f + (st - 0.5f) * s.StrokeAmp + (fine - 0.5f) * 0.05f;
            k = Mathf.Clamp01(k);
            return new Color(k, k, Mathf.Clamp01(k * 1.02f), 1f);
        }

        static Color32 Shade(Kit kit, Style s, float u, float v, bool painted)
        {
            float d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)); // distance to the nearest face border
            Color c = s.Base;

            if (painted)
            {
                // Soft tint patches.
                float low = Fbm(u * 3f + s.Seed, v * 3f + s.Seed * 0.7f, 3);
                c = Color.Lerp(c, s.Alt, Mathf.Clamp01((low - 0.35f) * 1.6f) * s.Variation);

                // Brush strokes: noise stretched along a direction, patches with soft edges (visible at 4 m).
                float ca = Mathf.Cos(s.Angle), sa = Mathf.Sin(s.Angle);
                float ru = u * ca - v * sa, rv = u * sa + v * ca;
                float big = Step(0.35f, 0.65f, ValueNoise(ru * 3f + s.Seed, rv * 3f * s.Stretch + s.Seed * 1.3f));
                float fine = ValueNoise(ru * 8f + s.Seed * 2f, rv * 8f * s.Stretch * 2f + 11f);
                float shift = (big - 0.5f) * s.StrokeAmp + (fine - 0.5f) * s.StrokeAmp * 0.45f;
                c = new Color(c.r * (1f + shift * 1.05f), c.g * (1f + shift), c.b * (1f + shift * 0.9f), 1f);

                // Light partly baked in: warm from the top-left, cool toward the bottom-right.
                float bake = Mathf.Clamp01(0.55f * (1f - v) + 0.25f * (1f - u));
                var cold = new Color(0.90f, 0.89f, 0.97f);
                var warm = new Color(1.06f, 1.03f, 0.95f);
                c = Color.Lerp(Mul(c, cold), Mul(c, warm), bake);

                // Worn, lighter edges (arêtes).
                float wobble = (ValueNoise(u * 24f + s.Seed, v * 24f) - 0.5f) * 0.04f;
                float wear = 1f - Step(0f, 0.08f, d + wobble);
                c = Color.Lerp(c, Lighten(c, 0.30f), wear * 0.75f);
            }
            else
            {
                // Flat: a single crisp lighter arête, no noise at all.
                if (d < 0.035f && !s.LightRim) c = Lighten(c, 0.10f);
            }

            // Moss: at the borders and corners, more on walls (kept timid on the floor, which must stay calm).
            if (s.Moss > 0f)
            {
                float m = Fbm(u * 5f + 9f + s.Seed, v * 5f + s.Seed, 3);
                float nearEdge = 1f - Step(0f, kit == Kit.Wall ? 0.28f : 0.10f, d);
                float t = painted ? Step(0.55f, 0.72f, m) : (m > 0.62f ? 1f : 0f);
                c = Color.Lerp(c, Hex(0x6E7F5A), t * nearEdge * s.Moss * 0.85f);
            }

            // Joints between blocks (floor #6F6254: never darker on the floor).
            if (s.JointWidth > 0f)
            {
                float jw = s.JointWidth + (painted ? ValueNoise(u * 30f, v * 30f + s.Seed) * 0.005f : 0f);
                float t = 1f - Step(jw - 0.004f, jw, d);
                c = Color.Lerp(c, s.Joint, t);
            }

            // Cracks (destructible code).
            if (s.Cracks)
            {
                float ed = WorleyEdge(u * 3.2f + s.Seed, v * 3.2f + s.Seed * 0.5f);
                float part = ValueNoise(u * 5f + 7f, v * 5f + 3f + s.Seed);
                float crack = painted
                    ? (1f - Step(0.02f, 0.06f, ed)) * Step(0.40f, 0.60f, part)
                    : (ed < 0.045f && part > 0.5f ? 1f : 0f);
                c = Color.Lerp(c, Hex(0x3B2D26), crack * 0.9f);
            }

            // Warm rim (liseré chaud #FFC77A) on destructible blocks, same code everywhere.
            if (s.WarmRim)
            {
                float t = painted ? 1f - Step(0.025f, 0.05f, d) : (d < 0.04f ? 1f : 0f);
                c = Color.Lerp(c, Hex(0xFFC77A), t * 0.85f);
            }

            // Light rim on the fall edge blocks (the dark base is the floor joint colour, not darker).
            if (s.LightRim)
            {
                float t = painted ? 1f - Step(0.035f, 0.07f, d) : (d < 0.055f ? 1f : 0f);
                c = Color.Lerp(c, Hex(0xE6D5B0), t);
            }

            return c;
        }


        // ---------- world paint (looks C) ----------

        /// <summary>True for the kits that carry gameplay marks in block UV (cracks, warm rim, light rim).</summary>
        public static bool HasMarks(Kit kit) => kit == Kit.Destructible || kit == Kit.Pillar || kit == Kit.Edge;

        /// <summary>
        /// Tileable noise texture for the world-projected paint (512, linear, repeat): R = brush strokes (long along u),
        /// G = soft tint patches, B = blobs (moss, macro value), A = fine grain. Colours come from the material, not from here.
        /// </summary>
        public static Texture2D WorldPaint()
        {
            if (_world != null) return _world;
            const int size = 512;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float strokes = Step(0.35f, 0.65f, TNoise(u * 3f, v * 15f, 3, 15, 3));
                float patches = TFbm(u, v, 3, 3, 3, 17);
                float blobs = TFbm(u, v, 2, 2, 3, 41);
                float grain = TNoise(u * 8f, v * 80f, 8, 80, 71);
                px[y * size + x] = new Color(strokes, patches, blobs, grain);
            }
            _world = new Texture2D(size, size, TextureFormat.RGBA32, true, true) // linear: data, not colour
            {
                name = "LookTex_WorldPaint",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 8,
            };
            _world.SetPixels32(px);
            _world.Apply(true, true); // GPU only: no CPU copy kept
            return _world;
        }

        /// <summary>
        /// Gameplay marks of a kit as a premultiplied RGBA overlay (cracks, warm rim, light rim), block UV, clamped.
        /// Kits without marks get a shared transparent texture.
        /// </summary>
        public static Texture2D Marks(Kit kit)
        {
            if (!HasMarks(kit))
            {
                if (_noMarks == null)
                {
                    _noMarks = new Texture2D(4, 4, TextureFormat.RGBA32, false, false) { name = "LookTex_NoMarks", wrapMode = TextureWrapMode.Clamp };
                    var clear = new Color32[16];
                    _noMarks.SetPixels32(clear);
                    _noMarks.Apply(false, true);
                }
                return _noMarks;
            }
            int k = (int)kit;
            if (_marks[k] != null) return _marks[k];
            const int size = 512;
            var s = StyleOf(kit);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float d = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                float r = 0f, g = 0f, b = 0f, a = 0f; // premultiplied
                if (s.Cracks)
                {
                    float ed = WorleyEdge(u * 3.2f + s.Seed, v * 3.2f + s.Seed * 0.5f);
                    float part = ValueNoise(u * 5f + 7f, v * 5f + 3f + s.Seed);
                    float crack = (1f - Step(0.02f, 0.06f, ed)) * Step(0.40f, 0.60f, part);
                    Over(ref r, ref g, ref b, ref a, Hex(0x3B2D26), crack * 0.9f);
                }
                if (s.WarmRim) Over(ref r, ref g, ref b, ref a, Hex(0xFFC77A), (1f - Step(0.025f, 0.05f, d)) * 0.85f);
                if (s.LightRim) Over(ref r, ref g, ref b, ref a, Hex(0xE6D5B0), 1f - Step(0.035f, 0.07f, d));
                px[y * size + x] = new Color(r, g, b, a);
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, false)
            {
                name = "LookTex_Marks_" + kit,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4,
            };
            tex.SetPixels32(px);
            tex.Apply(true, true); // GPU only: no CPU copy kept
            _marks[k] = tex;
            return tex;
        }

        // "Over" operator on premultiplied colour.
        static void Over(ref float r, ref float g, ref float b, ref float a, Color top, float alpha)
        {
            r = top.r * alpha + r * (1f - alpha);
            g = top.g * alpha + g * (1f - alpha);
            b = top.b * alpha + b * (1f - alpha);
            a = alpha + a * (1f - alpha);
        }

        static int Mod(int a, int n)
        {
            int r = a % n;
            return r < 0 ? r + n : r;
        }

        // Value noise that wraps every px / py cells (tileable), seeded.
        static float TNoise(float x, float y, int px, int py, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float tx = x - xi, ty = y - yi;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int x0 = Mod(xi, px) + seed, x1 = Mod(xi + 1, px) + seed;
            int y0 = Mod(yi, py) + seed * 3, y1 = Mod(yi + 1, py) + seed * 3;
            float a = Hash(x0, y0), b = Hash(x1, y0), c = Hash(x0, y1), d = Hash(x1, y1);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        // Tileable fBm: u, v in 0..1, base period px x py cells, each octave doubles the period.
        static float TFbm(float u, float v, int px, int py, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += TNoise(u * px, v * py, px, py, seed + i * 13) * amp;
                norm += amp;
                px *= 2;
                py *= 2;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        static Color Mul(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, 1f);

        static Color Lighten(Color c, float amount) => Color.Lerp(c, new Color(1f, 0.96f, 0.86f, 1f), amount);

        // ---------- noise ----------

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777216f;
            }
        }

        // HLSL-style smoothstep (edge0, edge1, x). Mathf.SmoothStep is an eased lerp (from, to, t): not the same function.
        static float Step(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float ValueNoise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float tx = x - xi, ty = y - yi;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
        }

        static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += ValueNoise(x, y) * amp;
                norm += amp;
                x *= 2.03f;
                y *= 2.03f;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        // Distance F2 - F1 of a Worley (cellular) field: near 0 on the cell borders, which makes crack lines.
        static float WorleyEdge(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float f1 = 9f, f2 = 9f;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = xi + dx, cy = yi + dy;
                float px = cx + Hash(cx, cy), py = cy + Hash(cy + 57, cx + 91);
                float ddx = px - x, ddy = py - y;
                float dist = Mathf.Sqrt(ddx * ddx + ddy * ddy);
                if (dist < f1) { f2 = f1; f1 = dist; }
                else if (dist < f2) f2 = dist;
            }
            return f2 - f1;
        }
    }
}
