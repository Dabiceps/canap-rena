using System;
using System.Collections.Generic;
using System.Globalization;
using CanapRena.Core.Augmentations;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// Placeholder pictograms of augmentations, fusions and maluses, drawn by code (white on transparent, tinted by the
    /// caller): one big shape per family and a small badge that tells the cards apart. A card without its own badge shows
    /// its family shape alone. Replace with real art by returning other sprites from <see cref="Get"/>.
    /// </summary>
    public static class AugmentationIcons
    {
        public const int Size = 96;

        // Drawings on a -10..10 grid, y up. Commands separated by ';':
        // d x y r = disc, o x y r = ring, l x1 y1 x2 y2 = line, p x y x y x y... = filled polygon.
        static readonly Dictionary<string, string> Families = new Dictionary<string, string>
        {
            { "PROJ", "d 3 0 6;l -9 4 -5 4;l -10 0 -5 0;l -9 -4 -5 -4" },
            { "MELEE", "p 9 9 7 2 -3 -6 -6 -3 2 7;l -8 -1 -1 -8;l -5 -5 -9 -9" },
            { "DASH", "p -9 8 -3 8 3 0 -3 -8 -9 -8 -3 0;p 0 8 6 8 10 0 6 -8 0 -8 4 0" },
            { "ELEM", "p 0 10 6 1 0 1 -6 1;d 0 -2 6.4" },
            { "TERRAIN", "p -10 -9 -1 -9 -1 0 -10 0;p 1 -9 10 -9 10 0 1 0;p -4.5 1 4.5 1 4.5 10 -4.5 10" },
            { "DEF", "p -8 8 0 10 8 8 7 -2 0 -10 -7 -2" },
            { "STAT", "p 0 10 9 0 3.5 0 3.5 -10 -3.5 -10 -3.5 0 -9 0" },
            { "PRISM", "p 0 10 8.7 -5 -8.7 -5;p 0 -10 8.7 5 -8.7 5" },
            { "META", "p -9 -10 -6 -2 4 9 10 10 9 4 -2 -6;l -10 -10 0 0" }, // a quill: these cards rewrite the build
            { "MAL", "l 0 9 9 -8;l 9 -8 -9 -8;l -9 -8 0 9;l 0 3 0 -2;d 0 -5 1.2" },
        };

        static readonly Dictionary<string, string> Badges = new Dictionary<string, string>
        {
            { "AUG_META_DRAFT", "l -8 6 -2 2;l -2 2 -5 -2;l -5 -2 3 -4;l 3 -4 8 6" },
            { "AUG_META_ERASE", "l -9 4 9 4;l -9 -4 9 -4;l -7 -9 7 9" },
            { "AUG_META_MARKET", "l -9 5 9 5;p 9 9 9 1 3 5;l -9 -5 9 -5;p -9 -9 -9 -1 -3 -5" },
            { "AUG_META_PLAGIARISM", "p -9 -2 3 -2 3 9 -9 9;p -3 -9 9 -9 9 1 5 1 5 -4 -3 -4" },
            { "AUG_META_REWRITE", "p 0 10 8 2 -8 2;p -3 2 3 2 3 -9 -3 -9" },
            { "AUG_META_BLANK", "l -7 -9 -7 9;l -7 9 7 9;l 7 9 7 -9;l 7 -9 -7 -9" },
            { "AUG_META_QUILLS", "p -8 -9 -8 0 -3 9 -2 0;p 2 -9 2 0 7 9 8 0" },
            { "AUG_DASH_IMPACT", "l -8 -8 8 8;l -8 8 8 -8;l 0 -9 0 9;l -9 0 9 0" },
            { "AUG_DASH_TRAIL", "d -7 -5 2.5;d 0 0 3;d 7 5 3.5" },
            { "AUG_DEF_HEART", "d -4 3 4.6;d 4 3 4.6;p -8.4 1.5 8.4 1.5 0 -9" },
            { "AUG_DEF_THORNS", "p -9 -6 -6 7 -3 -6;p -3 -6 0 9 3 -6;p 3 -6 6 7 9 -6" },
            { "AUG_DEF_VAMP", "l -8 6 8 6;p -7 6 -2 6 -4.5 -8;p 2 6 7 6 4.5 -8" },
            { "AUG_ELEM_CATALYST", "o 0 0 7.5;d 0 0 3" },
            { "AUG_ELEM_FIRE", "p 0 10 4 2 7 4 7 -4 3 -9 -3 -9 -7 -4 -5 3 -2 1" },
            { "AUG_ELEM_WATER", "l -6 6 -3 -2;l 0 6 3 -2;l 6 6 9 -2" },
            { "AUG_ELEM_FROST", "l 0 -9 0 9;l -8 -4.5 8 4.5;l -8 4.5 8 -4.5" },
            { "AUG_ELEM_SHOCK", "p 2 10 -7 -1 -1 -1 -3 -10 7 2 1 2" },
            { "AUG_KILL_FIREWORK", "d 0 0 2;d 0 8 2;d 0 -8 2;d 8 0 2;d -8 0 2;d 6 6 2;d -6 6 2;d 6 -6 2;d -6 -6 2" },
            { "AUG_MELEE_ARC", "l -9 -3 -6 4;l -6 4 0 7;l 0 7 6 4;l 6 4 9 -3" },
            { "AUG_MELEE_BAT", "l -8 -8 3 3;d 4 4 4.5" },
            { "AUG_MELEE_THIRD", "l -6 -8 -6 8;l 0 -8 0 8;l 6 -8 6 8" },
            { "AUG_MELEE_WAVE", "l -9 -2 -5 4;l -5 4 0 -4;l 0 -4 5 4;l 5 4 9 -2" },
            { "AUG_PRISM_ECHO", "d 0 0 2.5;o 0 0 5.5;o 0 0 9" },
            { "AUG_PRISM_NOVA", "d 0 0 5;l 0 -10 0 10;l -10 0 10 0" },
            { "AUG_PRISM_TITAN", "p -8 -8 8 -8 8 8 -8 8" },
            { "AUG_PROJ_BIG", "d 0 0 9" },
            { "AUG_PROJ_BOOMERANG", "l -7 8 6 5;l 6 5 8 -8" },
            { "AUG_PROJ_BOUNCE", "l -9 8 0 -4;l 0 -4 9 8;l -10 -8 10 -8" },
            { "AUG_PROJ_EXPLODE", "p 0 10 2.5 3 9 6 5 0 10 -4 3 -4 0 -10 -3 -4 -10 -4 -5 0 -9 6 -2.5 3" },
            { "AUG_PROJ_MULTI", "d -6 -4 3.3;d 0 5 3.3;d 6 -4 3.3" },
            { "AUG_PROJ_PIERCE", "l 0 -9 0 9;l -10 0 6 0;p 10 0 3 5 3 -5" },
            { "AUG_PROJ_SEEK", "o 0 0 6;d 0 0 2;l 0 6 0 10;l 0 -6 0 -10;l 6 0 10 0;l -6 0 -10 0" },
            { "AUG_PROJ_SPLIT", "l 0 -9 0 0;l 0 0 -7 8;l 0 0 7 8" },
            { "AUG_PROJ_TRAIL", "l -9 -7 -5 -4;l -2 -1 2 1;l 5 4 9 7" },
            { "AUG_STAT_TURBO", "l -8 -5 0 2;l 0 2 8 -5;l -8 2 0 9;l 0 9 8 2" },
            { "AUG_TERRAIN_DRILL", "p -7 8 7 8 0 -10;l -8 9 8 9" },
            { "AUG_TERRAIN_ICEBRIDGE", "l -10 4 10 4;l -8 4 -8 -8;l 8 4 8 -8;l -5 -3 0 1;l 0 1 5 -3" },
            { "AUG_TERRAIN_PILLAR", "p -3.5 -8 3.5 -8 3.5 6 -3.5 6;l -7 8 7 8;l -7 -9 7 -9" },
            { "FUS_INFERNO", "p -4 9 -1 1 -2 -8 -7 -7 -8 -1;p 5 9 8 -1 7 -7 2 -8 1 1" },
            { "FUS_PINBALL", "d 0 0 4;l -10 -9 -4 -2;l 10 -9 4 -2;l -5 9 5 9" },
            { "MAL_BALLOON", "d 0 3 6.5;l 0 -3 -2 -7;l -2 -7 1 -10" },
            { "MAL_BIGHEAD", "d 0 3 7;p -2.5 -4 2.5 -4 2.5 -9 -2.5 -9" },
            { "MAL_FOAM", "o -4 -3 5;o 5 -1 3.5;o 0 7 3" },
            { "MAL_GLASS", "l -7 9 7 9;l -7 9 -4 -9;l 7 9 4 -9;l -4 -9 4 -9;l 2 9 -2 2;l -2 2 3 -2" },
            { "MAL_HICCUP", "l -4 9 -4 -2;d -4 -7 2.2;l 5 9 5 -2;d 5 -7 2.2" },
            { "MAL_HOTPOTATO", "d -2 -2 5;d 2 -3 4.5;l 0 4 0 9;l 5 3 9 7;l -5 3 -9 7" },
            { "MAL_MAGNET", "l -7 9 -7 -2;l -7 -2 -4 -8;l -4 -8 4 -8;l 4 -8 7 -2;l 7 -2 7 9;l -9 4 -5 4;l 5 4 9 4" },
            { "MAL_SOAP", "p -9 -8 6 -8 8 -6 8 0 6 2 -9 2 -10 0 -10 -6;o 4 7 2.5;d -3 7 1.8" },
            { "MAL_TIN_CANS", "p -9 -8 -1 -8 -1 4 -9 4;p 1 -8 9 -8 9 4 1 4;l -5 6 0 9;l 0 9 5 6" },
            { "MAL_WOBBLY", "l -9 0 -6 7;l -6 7 -2 -7;l -2 -7 2 7;l 2 7 6 -7;l 6 -7 9 0" },
        };

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        /// <summary>Family key of a card: from its id (AUG_PROJ_..., MAL_...), else its family asset, else its first fusion parent.</summary>
        public static string FamilyOf(string id, AugmentationDefinition def = null)
        {
            string key = FamilyInName(id);
            if (key != null) return key;
            if (def != null)
            {
                if (def.family != null && (key = FamilyInName(def.family.name)) != null) return key;
                if (def.rarity != null && def.rarity.isMalus) return "MAL";
                if (def.fusionParents != null && def.fusionParents.Count > 0 && def.fusionParents[0] != null)
                    return FamilyOf(def.fusionParents[0].id, def.fusionParents[0]);
            }
            return "STAT";
        }

        static string FamilyInName(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string[] parts = name.Split('_');
            for (int i = 0; i < parts.Length; i++)
                if (Families.ContainsKey(parts[i])) return parts[i];
            return null;
        }

        public static bool HasBadge(string id) => id != null && Badges.ContainsKey(id);

        public static Sprite Get(string id, AugmentationDefinition def = null)
        {
            id = id ?? "";
            if (Cache.TryGetValue(id, out var cached) && cached != null) return cached;

            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 0);
            string family = Families[FamilyOf(id, def)];
            string badge;
            if (Badges.TryGetValue(id, out badge) || (id.Length > 0 && (badge = GeneratedBadge(id)) != null))
            {
                Draw(pixels, family, new Vector2(-2.2f, 2.2f), 0.74f, false);
                Draw(pixels, "d 0 0 13", new Vector2(4.6f, -4.6f), 0.45f, true); // cut a gap around the badge
                Draw(pixels, badge, new Vector2(4.8f, -4.8f), 0.47f, false);
            }
            else Draw(pixels, family, Vector2.zero, 0.95f, false);

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Icon_" + id, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tex.SetPixels32(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = tex.name;
            sprite.hideFlags = HideFlags.DontSave;
            Cache[id] = sprite;
            return sprite;
        }

        // Provisional badge for a card nobody drew yet: dots and a line placed from the id, so two cards never look the same.
        static string GeneratedBadge(string id)
        {
            uint h = 2166136261u;
            foreach (char c in id) h = (h ^ c) * 16777619u;
            string result = "";
            for (int i = 0; i < 4; i++)
            {
                h = h * 1664525u + 1013904223u;
                int x = (int)((h >> 8) % 15u) - 7, y = (int)((h >> 16) % 15u) - 7;
                result += (i > 0 ? ";" : "") + (i % 2 == 0 ? "d " + x + " " + y + " " + (int)(2 + (h >> 28) % 3u) : "l " + x + " " + y + " " + -y + " " + x);
            }
            return result;
        }

        static void Draw(Color32[] pixels, string drawing, Vector2 offset, float scale, bool erase)
        {
            foreach (string command in drawing.Split(';'))
            {
                string[] parts = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var v = new float[parts.Length - 1];
                for (int i = 0; i < v.Length; i++) v[i] = float.Parse(parts[i + 1], CultureInfo.InvariantCulture);
                char kind = parts[0][0];
                Box(kind, v, offset, scale, out int x0, out int x1, out int y0, out int y1);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    // pixel centre in the drawing's own grid (the texture spans -11..11)
                    var p = (new Vector2((x + 0.5f) / Size * 22f - 11f, (y + 0.5f) / Size * 22f - 11f) - offset) / scale;
                    float distance = Distance(kind, v, p) * scale * Size / 22f; // in pixels, negative inside
                    float coverage = Mathf.Clamp01(0.5f - distance);
                    if (coverage <= 0f) continue;
                    int index = y * Size + x;
                    byte alpha = (byte)Mathf.RoundToInt(coverage * 255f);
                    if (erase) pixels[index].a = (byte)Mathf.Min(pixels[index].a, 255 - alpha);
                    else if (alpha > pixels[index].a) pixels[index].a = alpha;
                }
            }
        }

        // The pixels a shape can reach: the others are never looked at.
        static void Box(char kind, float[] v, Vector2 offset, float scale, out int x0, out int x1, out int y0, out int y1)
        {
            float left = float.MaxValue, right = float.MinValue, low = float.MaxValue, high = float.MinValue, around = kind == 'd' || kind == 'o' ? v[2] + HalfLine : kind == 'l' ? HalfLine : 0f;
            int points = kind == 'd' || kind == 'o' ? 1 : v.Length / 2;
            for (int i = 0; i < points; i++)
            {
                left = Mathf.Min(left, v[2 * i]); right = Mathf.Max(right, v[2 * i]);
                low = Mathf.Min(low, v[2 * i + 1]); high = Mathf.Max(high, v[2 * i + 1]);
            }
            int First(float g, float o) => Mathf.Clamp(Mathf.FloorToInt(((g - around) * scale + o + 11f) * Size / 22f) - 2, 0, Size - 1);
            int Last(float g, float o) => Mathf.Clamp(Mathf.CeilToInt(((g + around) * scale + o + 11f) * Size / 22f) + 2, 0, Size - 1);
            x0 = First(left, offset.x); x1 = Last(right, offset.x); y0 = First(low, offset.y); y1 = Last(high, offset.y);
        }

        const float HalfLine = 1.15f;

        static float Distance(char kind, float[] v, Vector2 p)
        {
            switch (kind)
            {
                case 'd': return Vector2.Distance(p, new Vector2(v[0], v[1])) - v[2];
                case 'o': return Mathf.Abs(Vector2.Distance(p, new Vector2(v[0], v[1])) - v[2]) - HalfLine * 0.8f;
                case 'l': return Segment(p, new Vector2(v[0], v[1]), new Vector2(v[2], v[3])) - HalfLine;
                default: return Polygon(p, v);
            }
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }

        static float Polygon(Vector2 p, float[] v)
        {
            int n = v.Length / 2;
            bool inside = false;
            float best = float.MaxValue;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                var a = new Vector2(v[2 * i], v[2 * i + 1]);
                var b = new Vector2(v[2 * j], v[2 * j + 1]);
                best = Mathf.Min(best, Segment(p, a, b));
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -best : best;
        }
    }
}
