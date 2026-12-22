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
        readonly Color[] _px;

        public SpriteCanvas(int w, int h)
        {
            _w = Mathf.Max(1, w);
            _h = Mathf.Max(1, h);
            _px = new Color[_w * _h];
        }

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
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var q = new Vector2(x + 0.5f, y + 0.5f);
                    float d = DistanceToEdges(p, q);
                    if (fill.a > 0f && Inside(p, q)) Over(x, y, fill, Mathf.Clamp01(d + 0.5f));
                    if (sw > 0f) Over(x, y, stroke, Mathf.Clamp01(sw * 0.5f + 0.5f - d));
                }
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
            var xs = new List<float>();
            for (int y = 0; y < _h; y++)
            {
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
            }
        }

        public Sprite ToSprite()
        {
            var pixels = new Color32[_px.Length];
            for (int y = 0; y < _h; y++)
                for (int x = 0; x < _w; x++)
                    pixels[(_h - 1 - y) * _w + x] = _px[y * _w + x];
            var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(pixels);
            tex.Apply(false, false); // stays readable (tests read pixels)
            return Sprite.Create(tex, new Rect(0, 0, _w, _h), new Vector2(0.5f, 0.5f), 100f);
        }

        void Over(int x, int y, Color c, float cover)
        {
            float a = c.a * cover;
            if (a <= 0f) return;
            var b = _px[y * _w + x];
            float oa = a + b.a * (1f - a);
            _px[y * _w + x] = new Color((c.r * a + b.r * b.a * (1f - a)) / oa, (c.g * a + b.g * b.a * (1f - a)) / oa, (c.b * a + b.b * b.a * (1f - a)) / oa, oa);
        }

        static float DistanceToEdges(IList<Vector2> p, Vector2 q)
        {
            float best = float.MaxValue;
            for (int i = 0; i < p.Count; i++)
            {
                var a = p[i];
                var ab = p[(i + 1) % p.Count] - a;
                float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (q - (a + ab * t)).magnitude);
            }
            return best;
        }

        static bool Inside(IList<Vector2> p, Vector2 q)
        {
            bool inside = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                if ((p[i].y > q.y) != (p[j].y > q.y) && q.x < (p[j].x - p[i].x) * (q.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }
    }

    /// <summary>The "La lame" sprites, built once per size and cached (shapes from docs/art/ui/dessin.js).</summary>
    public static class UiShapes
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = make();
            return s;
        }

        /// <summary>The selection blade: light dos-droit sword with a notch at a third and a cut tip. Steel, shaded belly, ink outline.</summary>
        public static Sprite Blade(int w, int h) => Cached("blade" + w + "x" + h, () =>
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
            c.Poly(outline, UiStyle.Steel, Color.clear, 0f);
            c.Poly(belly, UiStyle.SteelShade, Color.clear, 0f);
            c.Poly(outline, Color.clear, UiStyle.Ink, 5f);
            return c.ToSprite();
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
            return c.ToSprite();
        });

        /// <summary>Key cap with a cut top-left corner. White-ish steel; the glyph is drawn on top.</summary>
        public static Sprite KeyPlate(int w, int h) => Cached("key" + w + "x" + h, () =>
        {
            var c = new SpriteCanvas(w, h);
            c.Poly(new[] { new Vector2(0, h * 0.2f), new Vector2(w * 0.62f, 0), new Vector2(w, h * 0.16f), new Vector2(w, h), new Vector2(0, h) }, UiStyle.KeyPlate, Color.clear, 0f);
            return c.ToSprite();
        });

        /// <summary>Lobby slot plate: a cut top edge, night when free, steel when taken.</summary>
        public static Sprite SlotPlate(int w, int h, bool taken) => Cached("slot" + w + "x" + h + taken, () =>
        {
            var c = new SpriteCanvas(w, h);
            c.Poly(new[] { new Vector2(3, 30), new Vector2(w * 0.6f, 3), new Vector2(w - 3, 22), new Vector2(w - 3, h - 3), new Vector2(3, h - 3) }, taken ? UiStyle.Steel : UiStyle.Night, UiStyle.Ink, 5f);
            return c.ToSprite();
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
            return c.ToSprite();
        });
    }
}
