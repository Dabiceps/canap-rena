using System.Collections.Generic;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// The three ranks of a card, written in the language of the game (the cards are writing): Griffonnée (scribbled), Gravée (engraved),
    /// Interdite (forbidden). A rank is read from afar by the SHAPE of the edge first, the colour second, so a colour-blind player sees it too:
    /// <list type="bullet">
    /// <item>1 Griffonnée: one thin line, drawn by hand (wobbly), graphite.</item>
    /// <item>2 Gravée: a straight double line with a stud on every corner, copper-brown.</item>
    /// <item>3 Interdite: a thick band with saw teeth pointing inwards, ink black with a dusk-grey tooth edge.</item>
    /// </list>
    /// None of the three colours is a player colour (checked by a test: <see cref="MinDistanceToPlayers"/>), none is gold.
    /// Ids stay RAR_SILVER, RAR_GOLD and RAR_PRISMATIC: only names, colours and edges are new.
    /// </summary>
    public static class RarityStyle
    {
        public const int None = 0, Scribbled = 1, Engraved = 2, Forbidden = 3;

        // Graphite, dark copper and ink black with a dusk-grey edge: far from the eight player colours (CIE Lab distance >= 30).
        public static readonly Color ScribbledColor = new Color32(0x6E, 0x76, 0x83, 255);
        public static readonly Color EngravedColor = new Color32(0x8C, 0x5A, 0x2B, 255);
        public static readonly Color ForbiddenColor = new Color32(0x0E, 0x0C, 0x18, 255);
        public static readonly Color ForbiddenEdge = new Color32(0x8E, 0x86, 0xA0, 255);

        /// <summary>1 to 3 for the three ranks, 0 for no rank (a malus, a weapon, a spell).</summary>
        public static int RankOf(RarityDefinition rarity)
        {
            if (rarity == null || rarity.isMalus) return None;
            if (rarity.animatedFrame || rarity.requiresFusionParents) return Forbidden;
            string id = rarity.id ?? "";
            if (id.IndexOf("PRISM", System.StringComparison.OrdinalIgnoreCase) >= 0 || id.IndexOf("FORBID", System.StringComparison.OrdinalIgnoreCase) >= 0) return Forbidden;
            if (id.IndexOf("GOLD", System.StringComparison.OrdinalIgnoreCase) >= 0 || id.IndexOf("ENGRAV", System.StringComparison.OrdinalIgnoreCase) >= 0) return Engraved;
            return Scribbled;
        }

        public static int Clamp(int rank) => rank < None ? None : rank > Forbidden ? Forbidden : rank;

        public static string Name(int rank) => rank == Forbidden ? UiStrings.RarityForbidden : rank == Engraved ? UiStrings.RarityEngraved : rank == Scribbled ? UiStrings.RarityScribbled : "";

        public static Color ColorOf(int rank) => rank == Forbidden ? ForbiddenColor : rank == Engraved ? EngravedColor : ScribbledColor;

        /// <summary>The colour used to write the rank on a light card (steel) or on the night background.</summary>
        public static Color TextOn(int rank, bool lightBackground)
        {
            if (rank == Forbidden) return lightBackground ? ForbiddenColor : ForbiddenEdge;
            if (rank == Engraved) return lightBackground ? EngravedColor : new Color32(0xD0, 0x9A, 0x66, 255);
            return lightBackground ? ScribbledColor : new Color32(0xB4, 0xBC, 0xC8, 255);
        }

        // ---- distance to the player colours --------------------------------------------------------------------------

        /// <summary>CIE Lab distance (dE76) between two colours.</summary>
        public static float Distance(Color a, Color b)
        {
            var la = Lab(a);
            var lb = Lab(b);
            return Vector3.Distance(la, lb);
        }

        /// <summary>The smallest distance between a rank colour and any of the player colours.</summary>
        public static float MinDistanceToPlayers(Color c)
        {
            float best = float.MaxValue;
            for (int i = 0; i < CanapRena.Core.PlayerPalette.Count; i++) best = Mathf.Min(best, Distance(c, CanapRena.Core.PlayerPalette.ColorOfIndex(i)));
            return best;
        }

        static Vector3 Lab(Color c)
        {
            float r = Lin(c.r), g = Lin(c.g), b = Lin(c.b);
            float x = (0.4124f * r + 0.3576f * g + 0.1805f * b) / 0.95047f, y = 0.2126f * r + 0.7152f * g + 0.0722f * b, z = (0.0193f * r + 0.1192f * g + 0.9505f * b) / 1.08883f;
            float fx = F(x), fy = F(y), fz = F(z);
            return new Vector3(116f * fy - 16f, 500f * (fx - fy), 200f * (fy - fz));
        }

        static float Lin(float c) => c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
        static float F(float t) => t > 0.008856f ? Mathf.Pow(t, 1f / 3f) : 7.787f * t + 16f / 116f;

        // ---- the edges -----------------------------------------------------------------------------------------------

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>The edge of a card of this size and rank (transparent inside), to lay over the plate. Null for no rank.</summary>
        public static Sprite CardFrame(int w, int h, int rank)
        {
            if (rank <= None) return null;
            string key = "cf" + w + "x" + h + "r" + rank;
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = Draw(w, h, rank, Outline(w, h, 3f, 58f), 1f);
            return s;
        }

        /// <summary>The same edge on a small chip (the Tab screen): same shapes, thinner.</summary>
        public static Sprite ChipFrame(int w, int h, int rank)
        {
            if (rank <= None) return null;
            string key = "ch" + w + "x" + h + "r" + rank;
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = Draw(w, h, rank, ChipOutline(w, h), 0.55f);
            return s;
        }

        /// <summary>A short flag for a rank (the announcement): the frame shape on a plain rectangle.</summary>
        public static Sprite FlagFrame(int w, int h, int rank)
        {
            if (rank <= None) return null;
            string key = "fl" + w + "x" + h + "r" + rank;
            if (!Cache.TryGetValue(key, out var s) || s == null) Cache[key] = s = Draw(w, h, rank, ChipOutline(w, h), 0.7f);
            return s;
        }

        // The outline of UiShapes.Card (cut top, notch on the right edge), moved inwards by d.
        static List<Vector2> Outline(int w, int h, float d, float k)
        {
            return new List<Vector2>
            {
                new Vector2(d, k + d * 0.4f), new Vector2(w * 0.62f, d), new Vector2(w - d, k * 0.8f + d * 0.4f), new Vector2(w - d, h * 0.5f),
                new Vector2(w - d - 9f, h * 0.5f + 9f), new Vector2(w - d, h * 0.5f + 30f), new Vector2(w - d, h - d), new Vector2(d, h - d),
            };
        }

        static List<Vector2> ChipOutline(int w, int h)
        {
            float c = Mathf.Min(h * 0.45f, 12f);
            return new List<Vector2> { new Vector2(2, c + 2), new Vector2(c + 2, 2), new Vector2(w - 2, 2), new Vector2(w - 2, h - 2), new Vector2(2, h - 2) };
        }

        static Sprite Draw(int w, int h, int rank, List<Vector2> edge, float scale)
        {
            var c = new SpriteCanvas(w, h);
            float line = Mathf.Max(2.5f, 5.5f * scale);
            if (rank == Scribbled)
            {
                // two pencil strokes, not quite on the same path: the hand shakes, the ends cross over
                var a = Inset(edge, 4f * scale + 2f, w, h);
                var b = Inset(edge, 7f * scale + 2f, w, h);
                c.Poly(Wobble(a, 3f * scale, 1.3f, 14f * scale, 1), Color.clear, ScribbledColor, line);
                c.Poly(Wobble(b, 2f * scale, 2.1f, 22f * scale, 7), Color.clear, new Color(ScribbledColor.r, ScribbledColor.g, ScribbledColor.b, 0.55f), Mathf.Max(1.5f, line * 0.55f));
            }
            else if (rank == Engraved)
            {
                // a straight double line, a stud on each corner of the outer one
                var outer = Inset(edge, 4f * scale + 2f, w, h);
                var inner = Inset(edge, 4f * scale + 2f + 9f * scale, w, h);
                c.Poly(outer, Color.clear, EngravedColor, line);
                c.Poly(inner, Color.clear, EngravedColor, Mathf.Max(1.5f, line * 0.5f));
                float r = 5.5f * scale + 1.5f;
                for (int i = 0; i < inner.Count; i++)
                {
                    if (i == 4 || i == 5) continue; // not on the notch
                    c.Poly(Diamond(inner[i], r), EngravedColor, UiStyle.Ink, Mathf.Max(1f, 1.5f * scale));
                }
            }
            else if (scale < 0.8f)
            {
                // a small chip: a thin black band all round, saw teeth only on the two short sides (so the text keeps its room)
                var ring = Inset(edge, 3f, w, h);
                c.Poly(ring, Color.clear, ForbiddenColor, 6f);
                c.Poly(Inset(edge, 6.5f, w, h), Color.clear, ForbiddenEdge, 1.5f);
                var inner = Inset(edge, 6.5f, w, h);
                float sign = Orientation(inner);
                for (int i = 0; i < inner.Count; i++)
                {
                    var p0 = inner[i];
                    var p1 = inner[(i + 1) % inner.Count];
                    var d = p1 - p0;
                    if (Mathf.Abs(d.y) < Mathf.Abs(d.x)) continue;
                    var inward = new Vector2(d.normalized.y, -d.normalized.x) * sign;
                    int n = Mathf.Max(1, Mathf.FloorToInt(d.magnitude / 8f));
                    for (int t = 0; t < n; t++)
                    {
                        var q0 = p0 + d * ((t + 0.1f) / n);
                        var q1 = p0 + d * ((t + 0.9f) / n);
                        var qm = p0 + d * ((t + 0.5f) / n) + inward * 7f;
                        c.Poly(new[] { q0, q1, qm }, ForbiddenColor, ForbiddenEdge, 1f);
                    }
                }
            }
            else
            {
                // a thick band of ink, saw teeth pointing inwards
                float band = 11f * scale + 2f;
                var outer = Inset(edge, 1f + band * 0.5f, w, h);
                var inner = Inset(edge, 1f + band, w, h);
                c.Poly(outer, Color.clear, ForbiddenColor, band);
                c.Poly(inner, Color.clear, ForbiddenEdge, Mathf.Max(1.5f, 2f * scale));
                float tooth = 9f * scale + 3f, depth = 10f * scale + 3f;
                for (int i = 0; i < inner.Count; i++)
                {
                    var a = inner[i];
                    var b = inner[(i + 1) % inner.Count];
                    float len = Vector2.Distance(a, b);
                    int n = Mathf.Max(1, Mathf.FloorToInt(len / (tooth * 2f)));
                    var dir = (b - a) / Mathf.Max(0.001f, len);
                    var inward = new Vector2(dir.y, -dir.x) * Orientation(inner);
                    for (int t = 0; t < n; t++)
                    {
                        float u0 = (t + 0.1f) / n, u1 = (t + 0.9f) / n, um = (t + 0.5f) / n;
                        var p0 = a + (b - a) * u0;
                        var p1 = a + (b - a) * u1;
                        var pm = a + (b - a) * um + inward * depth;
                        c.Poly(new[] { p0, p1, pm }, ForbiddenColor, ForbiddenEdge, Mathf.Max(1f, 1.5f * scale));
                    }
                }
            }
            return c.ToSprite();
        }

        // +1 or -1 so that (dir.y, -dir.x) * sign points inside the outline.
        static float Orientation(IList<Vector2> p)
        {
            float area = 0f;
            for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; area += a.x * b.y - b.x * a.y; }
            return area > 0f ? -1f : 1f;
        }

        // The outline moved inwards by d: every point goes towards the centre of its two neighbours' normals (good enough for these shapes).
        static List<Vector2> Inset(List<Vector2> p, float d, int w, int h)
        {
            var res = new List<Vector2>(p.Count);
            float sign = Orientation(p);
            for (int i = 0; i < p.Count; i++)
            {
                var prev = p[(i + p.Count - 1) % p.Count];
                var cur = p[i];
                var next = p[(i + 1) % p.Count];
                var d0 = (cur - prev).normalized;
                var d1 = (next - cur).normalized;
                var n0 = new Vector2(d0.y, -d0.x) * sign;
                var n1 = new Vector2(d1.y, -d1.x) * sign;
                var m = n0 + n1;
                float k = 1f + Vector2.Dot(n0, n1);
                var off = k < 0.2f ? n0 * d : m / k * d;
                res.Add(cur + off);
            }
            return res;
        }

        static Vector2[] Diamond(Vector2 c, float r) => new[] { c + new Vector2(0, -r), c + new Vector2(r, 0), c + new Vector2(0, r), c + new Vector2(-r, 0) };

        // A hand-drawn line: each edge is cut into short steps, each step pushed sideways by a small deterministic amount.
        static List<Vector2> Wobble(List<Vector2> p, float amp, float freq, float step, int seed)
        {
            var res = new List<Vector2>();
            float sign = Orientation(p);
            int k = seed;
            for (int i = 0; i < p.Count; i++)
            {
                var a = p[i];
                var b = p[(i + 1) % p.Count];
                float len = Vector2.Distance(a, b);
                var dir = (b - a) / Mathf.Max(0.001f, len);
                var n = new Vector2(dir.y, -dir.x) * sign;
                int steps = Mathf.Max(1, Mathf.RoundToInt(len / step));
                for (int s = 0; s < steps; s++)
                {
                    k = k * 1103515245 + 12345;
                    float r = ((k >> 8) & 255) / 255f * 2f - 1f;
                    res.Add(a + (b - a) * (s / (float)steps) + n * (r * amp * freq * 0.5f));
                }
            }
            return res;
        }
    }
}
