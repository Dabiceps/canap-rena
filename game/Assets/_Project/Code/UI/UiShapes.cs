using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// Small anti-aliased 2D rasteriser for the "La lame" sprites (blade, guard, key plates, glyphs). Everything is drawn in code,
    /// top-left origin, y down, then cached as a Sprite. Swapping these for hand-made art later only means changing UiStyle.
    /// </summary>
    public sealed class SpriteCanvas
    {
        readonly int _w, _h;
        Color[] _px;
        Color32[] _baked;

        public SpriteCanvas(int w, int h)
        {
            _w = Mathf.Max(1, w);
            _h = Mathf.Max(1, h);
            _px = new Color[_w * _h];
        }

        /// <summary>Pixels already drawn, bottom row first.</summary>
        public SpriteCanvas(int w, int h, Color32[] pixels) { _w = w; _h = h; _baked = pixels; }

        /// <summary>Filled polygon (fill.a = 0: none) with a centred stroke (width 0: none).</summary>
        public void Poly(IList<Vector2> p, Color fill, Color stroke, float sw)
        {
            float pad = sw * 0.5f + 1f;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < p.Count; i++)
            {
                minX = Mathf.Min(minX, p[i].x); maxX = Mathf.Max(maxX, p[i].x);
                minY = Mathf.Min(minY, p[i].y); maxY = Mathf.Max(maxY, p[i].y);
            }
            int x0 = Mathf.Max(0, Mathf.FloorToInt(minX - pad)), x1 = Mathf.Min(_w - 1, Mathf.CeilToInt(maxX + pad));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(minY - pad)), y1 = Mathf.Min(_h - 1, Mathf.CeilToInt(maxY + pad));
            if (x1 < x0 || y1 < y0) return;
            Rows(y0, y1 + 1, (long)(x1 - x0 + 1) * (y1 - y0 + 1), y =>
            {
                // Only the edges this row can touch: further than the pad, a pixel is plainly in or plainly out.
                float qy = y + 0.5f;
                var near = new List<int>(p.Count);
                for (int i = 0; i < p.Count; i++)
                {
                    float ya = p[i].y, yb = p[(i + 1) % p.Count].y;
                    if (Mathf.Min(ya, yb) <= qy + pad && Mathf.Max(ya, yb) >= qy - pad) near.Add(i);
                }
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, qy);
                    float d = DistanceToEdges(p, near, q);
                    if (fill.a > 0f && Inside(p, near, q)) Over(x, y, fill, Mathf.Clamp01(d + 0.5f));
                    if (sw > 0f) Over(x, y, stroke, Mathf.Clamp01(sw * 0.5f + 0.5f - d));
                }
            });
        }

        // The rows do not depend on one another: a large shape is shared between the cores, a small one is not worth it.
        static void Rows(int from, int to, long pixels, System.Action<int> row)
        {
            if (pixels < 4096) { for (int y = from; y < to; y++) row(y); }
            else System.Threading.Tasks.Parallel.For(from, to, row);
        }

        public void Rect(float x, float y, float w, float h, Color fill, Color stroke, float sw) =>
            Poly(new[] { new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h) }, fill, stroke, sw);

        public void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            var d = (b - a).normalized;
            var n = new Vector2(-d.y, d.x) * width * 0.5f;
            Poly(new[] { a + n, b + n, b - n, a - n }, color, color, 0f);
        }

        public void Ring(Vector2 c, float r, float width, Color color)
        {
            var pts = new Vector2[32];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = i * Mathf.PI * 2f / pts.Length;
                pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            Poly(pts, Color.clear, color, width);
        }

        /// <summary>Even-odd fill of several closed outlines (letters with holes), 4 sub-scanlines, exact horizontal coverage.</summary>
        public void FillPaths(List<Vector2[]> paths, Color color, float scale, Vector2 offset)
        {
            Rows(0, _h, (long)_w * _h, y =>
            {
                var xs = new List<float>();
                var cover = new float[_w];
                for (int s = 0; s < 4; s++)
                {
                    float sy = y + (s + 0.5f) / 4f;
                    xs.Clear();
                    foreach (var path in paths)
                        for (int i = 0; i < path.Length; i++)
                        {
                            var a = path[i] * scale + offset;
                            var b = path[(i + 1) % path.Length] * scale + offset;
                            if ((a.y <= sy) == (b.y <= sy)) continue;
                            xs.Add(a.x + (sy - a.y) / (b.y - a.y) * (b.x - a.x));
                        }
                    xs.Sort();
                    for (int k = 0; k + 1 < xs.Count; k += 2)
                    {
                        float l = Mathf.Max(0f, xs[k]), r = Mathf.Min(_w, xs[k + 1]);
                        if (r <= l) continue;
                        int il = (int)l, ir = Mathf.Min(_w - 1, (int)r);
                        for (int x = il; x <= ir; x++)
                            cover[x] += (Mathf.Min(r, x + 1f) - Mathf.Max(l, x)) * 0.25f;
                    }
                }
                for (int x = 0; x < _w; x++)
                    if (cover[x] > 0f) Over(x, y, color, Mathf.Clamp01(cover[x]));
            });
        }

        /// <summary>Ends the drawing: only the upload is left to <see cref="ToSprite"/>. Any thread.</summary>
        public void Bake()
        {
            if (_baked != null) return;
            var from = _px;
            var pixels = new Color32[from.Length];
            Rows(0, _h, from.Length, y =>
            {
                for (int x = 0; x < _w; x++) pixels[(_h - 1 - y) * _w + x] = from[y * _w + x];
            });
            _baked = pixels;
            _px = null;
        }

        public Sprite ToSprite()
        {
            Bake();
            var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(_baked);
            tex.Apply(false, false); // stays readable (tests read pixels)
            return Sprite.Create(tex, new Rect(0, 0, _w, _h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect); // no outline to trace: an Image draws a plain rectangle
        }

        void Over(int x, int y, Color c, float cover)
        {
            float a = c.a * cover;
            if (a <= 0f) return;
            var b = _px[y * _w + x];
            float oa = a + b.a * (1f - a);
            _px[y * _w + x] = new Color((c.r * a + b.r * b.a * (1f - a)) / oa, (c.g * a + b.g * b.a * (1f - a)) / oa, (c.b * a + b.b * b.a * (1f - a)) / oa, oa);
        }

        static float DistanceToEdges(IList<Vector2> p, List<int> edges, Vector2 q)
        {
            float best = float.MaxValue;
            for (int k = 0; k < edges.Count; k++)
            {
                var a = p[edges[k]];
                var ab = p[(edges[k] + 1) % p.Count] - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (q - (a + ab * t)).magnitude);
            }
            return best;
        }

        static bool Inside(IList<Vector2> p, List<int> edges, Vector2 q)
        {
            bool inside = false;
            for (int k = 0; k < edges.Count; k++)
            {
                Vector2 j = p[edges[k]], i = p[(edges[k] + 1) % p.Count];
                if ((i.y > q.y) != (j.y > q.y) && q.x < (j.x - i.x) * (q.y - i.y) / (j.y - i.y) + i.x) inside = !inside;
            }
            return inside;
        }
    }

    /// <summary>The "La lame" sprites, built once per size and cached (shapes from docs/art/ui/dessin.js).</summary>
    public static class UiShapes
    {
        static Sprite Cached(string key, System.Func<SpriteCanvas> draw) => SpriteStore.Get(key, draw);

        /// <summary>The selection blade: light dos-droit sword with a notch at a third and a cut tip. Steel, shaded belly, ink outline.</summary>
        public static Sprite Blade(int w, int h) => Blade(w, h, UiStyle.Steel, UiStyle.SteelShade);

        /// <summary>The same blade in other colours (health bar: dark when empty, player colour when full).</summary>
        public static Sprite Blade(int w, int h, Color body, Color belly_) => Cached("blade" + w + "x" + h + ColorUtility.ToHtmlStringRGB(body) + ColorUtility.ToHtmlStringRGB(belly_), () =>
        {
            float n = w * 0.3f, t = Mathf.Min(h * 1.5f, w * 0.4f), y = 3f, b = h - 3f;
            var tip = new List<Vector2>();
            var c0 = new Vector2(w - 3f, h * 0.74f);
            var c1 = new Vector2(w - t * 0.45f, b);
            var c2 = new Vector2(w - t * 1.1f, b);
            for (int i = 0; i <= 8; i++)
            {
                float u = i / 8f;
                tip.Add((1 - u) * (1 - u) * c0 + 2 * (1 - u) * u * c1 + u * u * c2);
            }
            var outline = new List<Vector2> { new Vector2(0, y), new Vector2(n, y), new Vector2(n + 10, y + 9), new Vector2(n + 34, y), new Vector2(w - t, y) };
            outline.Add(c0);
            outline.AddRange(tip);
            outline.Add(new Vector2(0, b));
            var belly = new List<Vector2> { new Vector2(0, h * 0.72f), new Vector2(w - t * 0.72f, h * 0.72f) };
            belly.AddRange(tip);
            belly.Add(new Vector2(0, b));
            var c = new SpriteCanvas(w, h);
            c.Poly(outline, body, Color.clear, 0f);
            c.Poly(belly, belly_, Color.clear, 0f);
            c.Poly(outline, Color.clear, UiStyle.Ink, 5f);
            return c;
        });

        /// <summary>Pommel, grip and cross-guard in the player colour (hilt only: it never shows the player's own weapon).</summary>
        public static Sprite Guard(int h, Color player) => Cached("guard" + h + ColorUtility.ToHtmlStringRGB(player), () =>
        {
            int H = h + 36, x = 92, W = x + 44;
            float m = H / 2f;
            var c = new SpriteCanvas(W, H);
            c.Ring(new Vector2(15, m), 10f, 12f, UiStyle.Ink);
            c.Ring(new Vector2(15, m), 10f, 6f, UiStyle.SteelDeep);
            c.Rect(25, m - 10, 71, 20, UiStyle.Grip, UiStyle.Ink, 5f);
            for (int i = 0; i < 4; i++) c.Line(new Vector2(33 + i * 16, m + 9), new Vector2(41 + i * 16, m - 9), 6f, player);
            c.Poly(new[] { new Vector2(x, 6), new Vector2(x + 30, 6), new Vector2(x + 41, 17), new Vector2(x + 41, H - 22), new Vector2(x + 28, H - 3), new Vector2(x + 12, H - 3), new Vector2(x + 16, H - 18), new Vector2(x, H - 18) }, UiStyle.SteelShade, UiStyle.Ink, 5f);
            c.Rect(x + 9, 19, 21, H - 48, player, UiStyle.Ink, 4f);
            return c;
        });

        /// <summary>Key cap with a cut top-left corner. White-ish steel; the glyph is drawn on top.</summary>
        public static Sprite KeyPlate(int w, int h) => Cached("key" + w + "x" + h, () =>
        {
            var c = new SpriteCanvas(w, h);
            c.Poly(new[] { new Vector2(0, h * 0.2f), new Vector2(w * 0.62f, 0), new Vector2(w, h * 0.16f), new Vector2(w, h), new Vector2(0, h) }, UiStyle.KeyPlate, Color.clear, 0f);
            return c;
        });

        /// <summary>Lobby slot plate: a cut top edge, night when free, steel when taken.</summary>
        public static Sprite SlotPlate(int w, int h, bool taken) => Cached("slot" + w + "x" + h + taken, () =>
        {
            var c = new SpriteCanvas(w, h);
            c.Poly(new[] { new Vector2(3, 30), new Vector2(w * 0.6f, 3), new Vector2(w - 3, 22), new Vector2(w - 3, h - 3), new Vector2(3, h - 3) }, taken ? UiStyle.Steel : UiStyle.Night, UiStyle.Ink, 5f);
            return c;
        });


        // ---- lot 3 and 4: cards, ports, guard bar, notches, pips, chrono, weapon glyphs --------------------------------

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        /// <summary>The standing blade of a card (docs/art/ui dessin.js "debout"): cut top, notch on the right edge. Lit = steel, else night grey.</summary>
        public static Sprite Card(int w, int h, bool lit) => Cached("card" + w + "x" + h + lit, () =>
        {
            float k = 58f;
            var out_ = new[] { new Vector2(3, k), new Vector2(w * 0.62f, 3), new Vector2(w - 3, k * 0.8f), new Vector2(w - 3, h * 0.5f), new Vector2(w - 12, h * 0.5f + 9), new Vector2(w - 3, h * 0.5f + 30), new Vector2(w - 3, h - 3), new Vector2(3, h - 3) };
            var shade = new[] { new Vector2(3, k), new Vector2(w * 0.62f, 3), new Vector2(w * 0.56f, k * 0.62f), new Vector2(17, k + 8), new Vector2(17, h - 3), new Vector2(3, h - 3) };
            var c = new SpriteCanvas(w, h);
            c.Poly(out_, lit ? UiStyle.Steel : UiStyle.CardOff, Color.clear, 0f);
            c.Poly(shade, lit ? UiStyle.SteelShade : UiStyle.CardOffShade, Color.clear, 0f);
            c.Poly(out_, Color.clear, UiStyle.Ink, 5f);
            return c;
        });

        /// <summary>Plate of a port ("Sur quoi ?"): cut top edge, lit = steel, dim = night grey; stroke ink.</summary>
        public static Sprite Port(int w, int h, bool lit) => Cached("port" + w + "x" + h + lit, () =>
        {
            var p = new[] { new Vector2(3, 26), new Vector2(w * 0.6f, 3), new Vector2(w - 3, 18), new Vector2(w - 3, h - 3), new Vector2(3, h - 3) };
            var c = new SpriteCanvas(w, h);
            c.Poly(p, lit ? UiStyle.Steel : UiStyle.CardOff, UiStyle.Ink, 4f);
            return c;
        });

        /// <summary>Horizontal guard that slides under the aimed card, in the player colour.</summary>
        public static Sprite GuardBar(int w, Color player) => Cached("gbar" + w + Hex(player), () =>
        {
            var c = new SpriteCanvas(w, 44);
            c.Poly(new[] { new Vector2(4, 6), new Vector2(w - 4, 6), new Vector2(w - 4, 22), new Vector2(w - 18, 32), new Vector2(w - 34, 32), new Vector2(w - 28, 40), new Vector2(w - 54, 40), new Vector2(w - 62, 32), new Vector2(16, 32), new Vector2(4, 22) }, UiStyle.SteelShade, UiStyle.Ink, 5f);
            c.Rect(22, 12, w - 46, 13, player, UiStyle.Ink, 4f);
            return c;
        });

        /// <summary>Small slanted parallelogram, white (tinted by the caller): a rarity pip or a place; filled or only its outline.</summary>
        public static Sprite Pip(bool filled) => Cached("pip" + filled, () =>
        {
            var c = new SpriteCanvas(24, 18);
            var p = new[] { new Vector2(6, 2), new Vector2(22, 2), new Vector2(18, 16), new Vector2(2, 16) };
            if (filled) c.Poly(p, Color.white, Color.white, 2f);
            else c.Poly(p, Color.clear, Color.white, 3f);
            return c;
        });

        /// <summary>A white slanted bar with an ink outline (cooldown notch); tinted by the caller.</summary>
        public static Sprite Notch(int w, int h) => Cached("notch" + w + "x" + h, () =>
        {
            var c = new SpriteCanvas(w, h);
            float s = h * 0.36f;
            c.Poly(new[] { new Vector2(s, 0), new Vector2(w, 0), new Vector2(w - s, h), new Vector2(0, h) }, Color.white, Color.clear, 0f);
            return c;
        });

        /// <summary>The timer tab at the top centre: night, flat top, curved bottom.</summary>
        public static Sprite Chrono(int w, int h) => Cached("chrono" + w + "x" + h, () =>
        {
            var pts = new List<Vector2> { new Vector2(0, 0), new Vector2(w, 0), new Vector2(w * 0.9f, h * 0.8f) };
            for (int i = 1; i < 8; i++) { float u = i / 8f; pts.Add(new Vector2(w * 0.9f - u * w * 0.8f, h * 0.8f + Mathf.Sin(u * Mathf.PI) * h * 0.2f)); }
            pts.Add(new Vector2(w * 0.1f, h * 0.8f));
            var c = new SpriteCanvas(w, h);
            c.Poly(pts, UiStyle.Night, Color.clear, 0f);
            return c;
        });

        /// <summary>Cut-corner tab, white (tinted by the caller): the number square of a player.</summary>
        public static Sprite Tab(int w, int h) => Cached("tab" + w + "x" + h, () =>
        {
            var c = new SpriteCanvas(w, h);
            c.Poly(new[] { new Vector2(0, h * 0.2f), new Vector2(w * 0.62f, 0), new Vector2(w, h * 0.16f), new Vector2(w, h), new Vector2(0, h) }, Color.white, Color.clear, 0f);
            return c;
        });

        /// <summary>Pictograms of the dash (double chevron) and the parry (shield), 64 x 64, white (tinted by the caller).</summary>
        public static Sprite ActionIcon(bool parry) => Cached("action" + parry, () =>
        {
            var c = new SpriteCanvas(64, 64);
            if (parry) c.Poly(new[] { new Vector2(10, 9), new Vector2(32, 4), new Vector2(54, 9), new Vector2(54, 30), new Vector2(32, 60), new Vector2(10, 30) }, Color.white, Color.clear, 0f);
            else
            {
                c.Poly(new[] { new Vector2(8, 10), new Vector2(22, 10), new Vector2(38, 32), new Vector2(22, 54), new Vector2(8, 54), new Vector2(24, 32) }, Color.white, Color.clear, 0f);
                c.Poly(new[] { new Vector2(30, 10), new Vector2(44, 10), new Vector2(60, 32), new Vector2(44, 54), new Vector2(30, 54), new Vector2(46, 32) }, Color.white, Color.clear, 0f);
            }
            return c;
        });

        public enum WeaponGlyph { Light, Heavy, Dagger, Spear, Bow, Crossbow, Disc }

        /// <summary>Simple weapon pictograms, 128 x 128, steel with ink outline (placeholder shapes: the disc has no drawing yet).</summary>
        public static Sprite Weapon(WeaponGlyph g) => Cached("weapon" + g, () =>
        {
            var c = new SpriteCanvas(128, 128);
            var ink = UiStyle.Ink;
            // drawn along +x from the hilt at (0,0), then turned 45 degrees to point up-right
            float cx = 0f; // along-axis centre of the shape being drawn
            Vector2 T(float x, float y) { const float a = -0.7854f, k = 1.12f; float ca = Mathf.Cos(a), sa = Mathf.Sin(a); x = (x - cx) * k; y *= k; return new Vector2(64 + (x * ca - y * sa), 64 + (x * sa + y * ca)); }
            var wood = new Color32(0xB0, 0x7C, 0x4F, 255);
            Vector2[] P(params float[] v) { var r = new Vector2[v.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = T(v[i * 2], v[i * 2 + 1]); return r; }
            switch (g)
            {
                case WeaponGlyph.Light:
                    cx = 20f;
                    c.Poly(P(-6, -5, 62, -5, 82, 0, 62, 5, -6, 5), UiStyle.Steel, ink, 4f);
                    c.Poly(P(-40, -4, -12, -4, -12, 4, -40, 4), wood, ink, 4f);
                    c.Poly(P(-14, -14, -8, -14, -8, 14, -14, 14), UiStyle.SteelDeep, ink, 4f);
                    break;
                case WeaponGlyph.Heavy:
                    cx = 20f;
                    c.Poly(P(-6, -10, 58, -10, 84, 0, 58, 10, -6, 10), UiStyle.Steel, ink, 4f);
                    c.Poly(P(-42, -5, -12, -5, -12, 5, -42, 5), wood, ink, 4f);
                    c.Poly(P(-16, -19, -8, -19, -8, 19, -16, 19), UiStyle.SteelDeep, ink, 4f);
                    break;
                case WeaponGlyph.Dagger:
                    cx = 10f;
                    c.Poly(P(-4, -5, 34, -5, 52, 0, 34, 5, -4, 5), UiStyle.Steel, ink, 4f);
                    c.Poly(P(-30, -4, -10, -4, -10, 4, -30, 4), wood, ink, 4f);
                    c.Poly(P(-12, -11, -6, -11, -6, 11, -12, 11), UiStyle.SteelDeep, ink, 4f);
                    break;
                case WeaponGlyph.Spear:
                    cx = -3f;
                    c.Poly(P(-70, -3.5f, 40, -3.5f, 40, 3.5f, -70, 3.5f), wood, ink, 4f);
                    c.Poly(P(34, -9, 64, 0, 34, 9, 40, 0), UiStyle.Steel, ink, 4f);
                    break;
                case WeaponGlyph.Bow:
                    {
                        var arc = new List<Vector2>();
                        for (int i = 0; i <= 12; i++) { float u = i / 12f * Mathf.PI - Mathf.PI * 0.5f; arc.Add(T(Mathf.Cos(u) * 26f, Mathf.Sin(u) * 54f)); }
                        for (int i = 0; i < arc.Count - 1; i++) c.Line(arc[i], arc[i + 1], 16f, ink);
                        for (int i = 0; i < arc.Count - 1; i++) c.Line(arc[i], arc[i + 1], 9f, wood);
                        c.Line(T(0, -54), T(0, 54), 4f, ink);
                        c.Line(T(0, -54), T(0, 54), 2f, UiStyle.Bone);
                        break;
                    }
                case WeaponGlyph.Crossbow:
                    cx = 4f;
                    c.Poly(P(-34, -6, 40, -6, 40, 6, -34, 6), wood, ink, 4f);
                    c.Poly(P(2, -44, 12, -44, 12, 44, 2, 44), UiStyle.Steel, ink, 4f);
                    c.Line(T(7, -44), T(-24, 0), 4f, ink); c.Line(T(7, 44), T(-24, 0), 4f, ink);
                    c.Line(T(7, -44), T(-24, 0), 2f, UiStyle.Bone); c.Line(T(7, 44), T(-24, 0), 2f, UiStyle.Bone);
                    c.Poly(P(22, -4, 60, 0, 22, 4), UiStyle.Steel, ink, 3f);
                    break;
                default: // disc: a thick ring with a hub
                    c.Ring(new Vector2(64, 64), 40f, 20f, ink);
                    c.Ring(new Vector2(64, 64), 40f, 12f, UiStyle.Steel);
                    c.Ring(new Vector2(64, 64), 10f, 8f, ink);
                    break;
            }
            return c;
        });

        public enum Glyph { Cross, Circle, Square, Triangle, Menu }

        /// <summary>PlayStation face-button shapes (the font has none), ink on transparent, 32 x 32.</summary>
        public static Sprite GlyphShape(Glyph g) => Cached("glyph" + g, () =>
        {
            var c = new SpriteCanvas(32, 32);
            var ink = UiStyle.Ink;
            switch (g)
            {
                case Glyph.Cross: c.Line(new Vector2(9, 9), new Vector2(23, 23), 3.6f, ink); c.Line(new Vector2(23, 9), new Vector2(9, 23), 3.6f, ink); break;
                case Glyph.Circle: c.Ring(new Vector2(16, 16), 8.5f, 3.6f, ink); break;
                case Glyph.Square: c.Poly(new[] { new Vector2(8.5f, 8.5f), new Vector2(23.5f, 8.5f), new Vector2(23.5f, 23.5f), new Vector2(8.5f, 23.5f) }, Color.clear, ink, 3.6f); break;
                case Glyph.Triangle: c.Poly(new[] { new Vector2(16, 7), new Vector2(25, 23), new Vector2(7, 23) }, Color.clear, ink, 3.6f); break;
                default: for (int i = 0; i < 3; i++) c.Line(new Vector2(9, 11 + i * 5), new Vector2(23, 11 + i * 5), 3.6f, ink); break;
            }
            return c;
        });
    }
}
