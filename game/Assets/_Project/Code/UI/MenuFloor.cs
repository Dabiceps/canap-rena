using System.Collections.Generic;
using CanapRena.Core;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// "Le sol": the empty floor of the arena as thin isometric lines (slope 1/2, 80 px apart) that fade out towards the edges, and the
    /// rings of the seats. Drawn once in code and cached, no picture to import. Lines are 2 px at 1080p (drawn at half size).
    /// </summary>
    public static class MenuFloor
    {
        const int W = 960, H = 540;
        public static readonly Color Line = new Color32(0x34, 0x2F, 0x58, 255);
        public static readonly Color FreeRing = new Color32(0x3A, 0x35, 0x58, 255);

        static readonly Dictionary<long, Sprite> Floors = new Dictionary<long, Sprite>();
        static readonly Dictionary<long, Sprite> Rings = new Dictionary<long, Sprite>();

        /// <summary>The floor sprite for a centre and radius in 1080p pixels (full screen, the lines fade between 0.55 r and r).</summary>
        public static Sprite Floor(float cx, float cy, float r)
        {
            long key = ((long)Mathf.RoundToInt(cx) << 40) ^ ((long)Mathf.RoundToInt(cy) << 20) ^ Mathf.RoundToInt(r);
            if (Floors.TryGetValue(key, out var cached) && cached != null) return cached;
            var px = new Color32[W * H];
            var c = (Color32)Line;
            for (int ty = 0; ty < H; ty++)
            {
                float sy = (H - 1 - ty) * 2f + 1f;
                float dy = sy - cy;
                for (int tx = 0; tx < W; tx++)
                {
                    float dx = tx * 2f + 1f - cx;
                    float d = Mathf.Sqrt(dx * dx + 4f * dy * dy) / r;
                    if (d >= 1f) continue;
                    float mask = d <= 0.55f ? 1f : (1f - d) / 0.45f;
                    float u = dy + 0.5f * dx, v = dy - 0.5f * dx;
                    float du = Mathf.Abs(Mathf.Repeat(u + 40f, 80f) - 40f), dv = Mathf.Abs(Mathf.Repeat(v + 40f, 80f) - 40f);
                    float dist = Mathf.Min(du, dv) * 0.894f * 0.5f; // perpendicular distance, in texture pixels
                    float a = Mathf.Clamp01(1f - dist) * mask;
                    if (a <= 0.003f) continue;
                    px[ty * W + tx] = new Color32(c.r, c.g, c.b, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Floors[key] = Sprite.Create(tex, new Rect(0f, 0f, W, H), new Vector2(0.5f, 0.5f), 1f);
        }

        /// <summary>
        /// The ring of a seat (an ellipse twice as wide as high, like a circle on the floor seen from the game camera). White, tinted by the
        /// Image: a taken seat is a filled ring with a thick line, a free seat a dashed thin line.
        /// </summary>
        public static Sprite Ring(int rx, bool taken)
        {
            long key = rx * 2 + (taken ? 1 : 0);
            if (Rings.TryGetValue(key, out var cached) && cached != null) return cached;
            float stroke = taken ? 8f : 5f, ry = rx * 0.5f;
            int w = Mathf.CeilToInt(2f * (rx + stroke)) + 4, h = Mathf.CeilToInt(2f * (ry + stroke)) + 4;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - w * 0.5f, dy = (h - 1 - y) + 0.5f - h * 0.5f;
                    float nx = dx / rx, ny = dy / ry;
                    float f = nx * nx + ny * ny - 1f;
                    float gx = nx / rx, gy = ny / ry;
                    float grad = 2f * Mathf.Sqrt(gx * gx + gy * gy);
                    float dist = grad > 1e-6f ? Mathf.Abs(f) / grad : 0f; // pixels to the curve
                    float line = Mathf.Clamp01(stroke * 0.5f + 0.5f - dist);
                    if (!taken)
                    {
                        float s = Mathf.Atan2(ny, nx) * (rx + ry) * 0.5f;
                        float t = Mathf.Repeat(s, 32f);
                        line *= Mathf.Clamp01(Mathf.Min(t, 18f - t) + 0.5f);
                    }
                    float fill = taken && f < 0f ? 0.18f : 0f;
                    float a = Mathf.Max(line, fill);
                    if (a > 0f) px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Rings[key] = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 1f);
        }
    }

    /// <summary>
    /// What a seat shows: the model, the colour, and later the skin. A seat is built from this and nothing else, so the model of the hero
    /// (or a skin chosen by the player) can change without touching the screens. Skin is not used yet.
    /// </summary>
    public readonly struct SeatLook
    {
        public const string HeroModel = "HerosHomme";
        public readonly string Model;
        public readonly Color Color;
        public readonly string Skin;
        public SeatLook(string model, Color color, string skin = null) { Model = model; Color = color; Skin = skin; }
        public static SeatLook Of(int slot) => new SeatLook(HeroModel, PlayerPalette.Get(slot));
        public bool Same(SeatLook o) => Model == o.Model && Color == o.Color && Skin == o.Skin;
    }
}
