using CanapRena.Core;
using UnityEngine;
using UnityEngine.UI;

namespace CanapRena.UI
{
    /// <summary>
    /// The times and the shapes of docs/art/ui/logo-anim.js, in the units of the logo (100 = height of the letters, y goes down, 0 = the foot of
    /// the word). Everything is a function of the time only: the same image each time.
    /// </summary>
    static class LogoFx
    {
        public const float Cut = 0.80f, Freeze = 0.10f, Step = 3f, Word = 784.5f, LineY = -20f;

        /// <summary>One element: body, core, light and dark tones.</summary>
        public struct Tones { public Color32 B, C, M, F; }
        public const int Ice = 0, Fire = 1, Bolt = 2;
        public static readonly Tones[] Elements =
        {
            new Tones { B = new Color32(0x86, 0xE6, 0xFF, 255), C = new Color32(0xFF, 0xFF, 0xFF, 255), M = new Color32(0x78, 0xD2, 0xF4, 255), F = new Color32(0x3A, 0x8F, 0xDB, 255) },
            new Tones { B = new Color32(0xFF, 0x8A, 0x1F, 255), C = new Color32(0xFF, 0xF1, 0xB8, 255), M = new Color32(0xFF, 0xB7, 0x2E, 255), F = new Color32(0xCF, 0x2F, 0x1C, 255) },
            new Tones { B = new Color32(0xB4, 0x5C, 0xFF, 255), C = new Color32(0xFF, 0xFF, 0xFF, 255), M = new Color32(0xE3, 0xC4, 0xFF, 255), F = new Color32(0x5A, 0x2B, 0xD0, 255) },
        };

        /// <summary>Where the clock of the logo is: seconds since the cut, number of the element (-1 before), seconds since it came.</summary>
        public static void Clock(float time, out float sinceCut, out int turn, out float sinceTurn)
        {
            sinceCut = time - Cut;
            turn = sinceCut < Freeze ? -1 : Mathf.FloorToInt((sinceCut - Freeze) / Step);
            sinceTurn = sinceCut < Freeze ? 0f : sinceCut - Freeze - Mathf.Max(0, turn) * Step;
        }

        public static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        public static float Out(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }
        public static float Dice(float n) { double s = System.Math.Sin(n * 127.1 + 11.7) * 43758.5453; return (float)(s - System.Math.Floor(s)); }
        /// <summary>A point of the cut: <paramref name="s"/> along it, <paramref name="o"/> under it.</summary>
        public static Vector2 OnLine(float s, float o) => new Vector2(LogoPaths.TangentX * s - LogoPaths.TangentY * o, LineY + LogoPaths.TangentY * s + LogoPaths.TangentX * o);
    }

    /// <summary>The blade and what comes out of the cut each time the element changes: shards of ice, a curtain of flames, a bolt. Held at 15 images a second, like a drawing.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LogoSparks : MaskableGraphic
    {
        const float Images = 15f;
        VertexHelper _mesh;
        float _scale, _time;
        bool _drawn;

        /// <summary>Points drawn now, for the tests: 0 between two changes.</summary>
        public int Points { get; private set; }

        internal void Show(float time, float scale)
        {
            _time = time; _scale = scale;
            LogoFx.Clock(time, out float cut, out _, out float turn);
            bool live = cut >= 0f && turn < 1f;
            if (live || _drawn) SetVerticesDirty();
            _drawn = live;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Points = 0;
            LogoFx.Clock(_time, out float cut, out int turn, out float since);
            if (cut < 0f || since >= 1f) return;
            _mesh = vh;
            int k = Mathf.Max(0, turn), element = k % LogoFx.Elements.Length;
            var tones = LogoFx.Elements[element];
            // the blade: a crescent that runs along the cut, thinner when it only changes the element
            float q = turn > 0 || cut >= LogoFx.Freeze && turn >= 0 && k > 0 ? since : cut, end = LogoFx.Word + 95f;
            float to = Mathf.Lerp(-70f, end, LogoFx.Smooth(q / 0.075f)), from = Mathf.Lerp(-70f, end, LogoFx.Smooth((q - 0.10f) / 0.15f)), thick = (k > 0 ? 11f : 24f) * (1f - LogoFx.Smooth((q - 0.07f) / 0.19f));
            Blade(from, to, thick * 1.5f, tones.F);
            Blade(from + 3f, to - 2f, thick * 1.12f, tones.B);
            Blade(from + 8f, to - 5f, thick * 0.66f, Color.white);
            if (cut >= LogoFx.Freeze && !GameOptions.ReducedFlashes)
            {
                float force = k > 0 ? 0.8f : 1.15f;
                if (element == LogoFx.Ice) Shards(since, k * 31, force, tones);
                else if (element == LogoFx.Fire) Flames(since, k * 31, force, tones);
                else Lightning(since, k * 31, force, tones);
            }
            Points = vh.currentVertCount;
        }

        void Blade(float a, float b, float thick, Color32 tone)
        {
            if (b - a < 4f || thick <= 0f) return;
            const int n = 30;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, s = Mathf.Lerp(a, b, u), wide = thick * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 1.7f));
                Pair(LogoFx.OnLine(s, -wide * 0.62f), LogoFx.OnLine(s, wide * 0.38f), tone, i > 0);
            }
        }

        void Shards(float t, int g, float force, LogoFx.Tones e)
        {
            for (int i = 0; i < 20; i++)
            {
                float s = (i + LogoFx.Dice(i + g)) / 20f * LogoFx.Word, life = 0.55f * (0.7f + 0.6f * LogoFx.Dice(i * 3 + g)), age = t - 0.13f * s / LogoFx.Word;
                if (age < 0f || age > life) continue;
                float u = Mathf.Floor(age * Images) / Images / life, v = force * (0.45f + 0.75f * LogoFx.Dice(i * 7 + g)), side = i % 2 == 1 ? 1f : -1f, q = LogoFx.Out(u), big = LogoFx.Dice(i * 11 + g);
                var at = LogoFx.OnLine(s + q * (18f + 30f * LogoFx.Dice(i * 5 + g)), side * (2f + q * 58f * v));
                at.y += u * u * 20f;
                float gone = (u - 0.12f) / 0.88f, r = (8f + 12f * big * big) * force * (u < 0.12f ? 0.6f + u * 3.3f : 1f - gone * gone);
                if (r <= 0.4f) continue;
                Vector2 way = new Vector2(48f, side * 46f * v).normalized, across = new Vector2(-way.y, way.x);
                float length = r * 1.5f, wide = r * 0.36f;
                Vector2 tail = at - way * (length * 0.7f), nose = at + way * length;
                Pair(tail, tail, e.F, false); Pair(at - across * wide, at + across * wide, e.F, true); Pair(nose, nose, e.F, true);
                Pair(tail, tail, e.C, false); Pair(at - across * wide, at, e.C, true); Pair(nose, nose, e.C, true);
            }
        }

        static readonly Vector4[] Curtains = { new Vector4(1f, 1f, 0f), new Vector4(0.74f, 0.86f, 1f), new Vector4(0.48f, 0.7f, 2f), new Vector4(0.22f, 0.5f, 3f) };

        void Flames(float t, int g, float force, LogoFx.Tones e)
        {
            float held = Mathf.Floor(t * Images) / Images;
            for (int layer = 0; layer < 4; layer++)
            {
                var tone = layer == 0 ? e.F : layer == 1 ? e.B : layer == 2 ? e.M : e.C;
                float tall = Curtains[layer].x, wide = Curtains[layer].y;
                for (int i = 0; i < 18; i++)
                {
                    float s = (i + 0.5f + 0.5f * (LogoFx.Dice(i + g) - 0.5f)) / 18f * LogoFx.Word, q = held - 0.20f * s / LogoFx.Word, life = 0.50f + 0.22f * LogoFx.Dice(i * 3 + g);
                    if (q < 0f || q > life) continue;
                    float u = q / life, grow = u < 0.22f ? LogoFx.Out(u / 0.22f) : 1f - LogoFx.Smooth((u - 0.22f) / 0.78f);
                    float h = (34f + 44f * LogoFx.Dice(i * 7 + g)) * force * grow * tall * (0.9f + 0.2f * LogoFx.Dice(i + held * 77f)), w = (27f + 12f * LogoFx.Dice(i * 5 + g)) * wide * (0.55f + 0.45f * grow);
                    float lean = -h * (0.55f + 0.25f * Mathf.Sin(held * 19f + i * 2.1f));
                    Vector2 P(float x, float o) => LogoFx.OnLine(s + x + u * 16f, -o + 2.2f);
                    Vector2 a = P(-w, 0f), a1 = P(-w * 0.95f + lean * 0.1f, h * 0.42f), a2 = P(lean * 0.55f - w * 0.1f, h * 0.5f), tip = P(lean, h), b2 = P(lean * 0.35f + w * 0.35f, h * 0.72f), b1 = P(w * 0.75f + lean * 0.05f, h * 0.45f), b = P(w, 0f);
                    const int n = 9;
                    for (int j = 0; j <= n; j++) Pair(Curve(a, a1, a2, tip, j / (float)n), Curve(b, b1, b2, tip, j / (float)n), tone, j > 0);
                }
            }
        }

        static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float k = 1f - t;
            return a * (k * k * k) + b * (3f * k * k * t) + c * (3f * k * t * t) + d * (t * t * t);
        }

        void Lightning(float t, int g, float force, LogoFx.Tones e)
        {
            if (t > 0.46f) return;
            int image = Mathf.FloorToInt(t * Images);
            float end = LogoFx.Smooth(t / 0.10f) * (LogoFx.Word + 50f), thick = force * (1f - LogoFx.Smooth((t - 0.12f) / 0.34f));
            if (thick <= 0.05f) return;
            for (int tone = 0; tone < 3; tone++)
            {
                float w = (tone == 0 ? 5.4f : tone == 1 ? 3.7f : 1.7f) * thick;
                var colour = tone == 0 ? e.F : tone == 1 ? e.B : e.C;
                Zigzag(-40f, 0f, end, 0f, 15, 15f * force, image * 17 + g, w, colour, image + g);
                for (int i = 0; i < 7; i++)
                {
                    float s = (i + 0.3f + 0.5f * LogoFx.Dice(i + image * 3 + g)) / 7f * LogoFx.Word, side = i % 2 == 1 ? 1f : -1f;
                    if (s < end && LogoFx.Dice(i * 7 + image + g) > 0.25f)
                        Zigzag(s, 0f, s + 34f + 34f * LogoFx.Dice(i + image), side * (38f + 34f * LogoFx.Dice(i * 3 + image)) * force, 4, 9f, i * 31 + image * 7 + g, w * 0.62f, colour, image + g);
                }
            }
        }

        void Zigzag(float s0, float o0, float s1, float o1, int n, float amplitude, int seed, float w, Color32 tone, int seed2)
        {
            for (int i = 0; i <= n; i++)
            {
                bool inside = i > 0 && i < n;
                float u = i / (float)n, s = Mathf.Lerp(s0, s1, u) + (inside ? (LogoFx.Dice(i * 5 + seed) - 0.5f) * (s1 - s0) / n * 0.7f : 0f), o = Mathf.Lerp(o0, o1, u) + (inside ? (i % 2 == 1 ? 1f : -1f) * amplitude * (0.4f + 0.6f * LogoFx.Dice(i * 9 + seed)) : 0f);
                float half = w * (inside ? 0.55f + 0.45f * LogoFx.Dice(i * 3 + seed2) : 0.05f) * (1f - 0.5f * u);
                Pair(LogoFx.OnLine(s - half * 0.35f, o - half), LogoFx.OnLine(s + half * 0.35f, o + half), tone, i > 0);
            }
        }

        /// <summary>Two more points of a ribbon, joined to the two before.</summary>
        void Pair(Vector2 a, Vector2 b, Color32 tone, bool join)
        {
            int n = _mesh.currentVertCount;
            _mesh.AddVert(Local(a), tone, Vector4.zero);
            _mesh.AddVert(Local(b), tone, Vector4.zero);
            if (!join) return;
            _mesh.AddTriangle(n - 2, n - 1, n + 1);
            _mesh.AddTriangle(n - 2, n + 1, n);
        }

        Vector3 Local(Vector2 p) => new Vector3((p.x - LogoPaths.Width * 0.5f) * _scale, ((LogoPaths.Top + LogoPaths.Bottom) * 0.5f - p.y) * _scale, 0f);
    }

    /// <summary>The lower half of the word: the new colour runs through it behind a bright front, slanted like the blow.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LogoLower : MaskableGraphic
    {
        Texture _texture;
        Color _before, _after, _light, _core;
        float _front = float.NaN;

        public override Texture mainTexture => _texture != null ? _texture : base.mainTexture;
        internal void Dress(Texture texture) { _texture = texture; SetMaterialDirty(); }

        /// <summary><paramref name="front"/>: how far the new colour has come, in units of the logo; past the word it is all of it.</summary>
        internal void Show(Color before, Color after, Color light, Color core, float front)
        {
            if (front == _front && before == _before && after == _after) return;
            _before = before; _after = after; _light = light; _core = core; _front = front;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Band(vh, -9999f, _front - 26f, _after);
            Band(vh, _front - 26f, _front - 9f, _light);
            Band(vh, _front - 9f, _front + 7f, _core);
            Band(vh, _front + 7f, 9999f, _before);
        }

        void Band(VertexHelper vh, float from, float to, Color tone)
        {
            var r = rectTransform.rect;
            int n = vh.currentVertCount;
            for (int i = 0; i < 4; i++)
            {
                float y = i < 2 ? LogoPaths.Bottom : LogoPaths.Top, x = i == 0 || i == 3 ? from : to;
                float u = Mathf.Clamp01((x + 40f - (y + 220f) * (80f / 280f)) / LogoPaths.Width), v = i < 2 ? 0f : 1f;
                vh.AddVert(new Vector3(Mathf.Lerp(r.xMin, r.xMax, u), v < 0.5f ? r.yMin : r.yMax, 0f), tone, new Vector2(u, v));
            }
            vh.AddTriangle(n, n + 2, n + 1);
            vh.AddTriangle(n, n + 3, n + 2);
        }
    }
}
