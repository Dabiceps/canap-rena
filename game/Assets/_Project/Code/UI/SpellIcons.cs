using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CanapRena.UI
{
    /// <summary>
    /// The small logos of the spells, from docs/art/ui (donnees.js, IC): three tones (mass, light, core) and strokes, drawn once from their
    /// outlines into 128 x 128 sprites. A lit card uses dark tones, a dark card light ones. The game's own spells that the mockup did not draw
    /// (Tapis de braises, Cercle froid, Poteau électrique) have a sign of the same style.
    /// </summary>
    public static class SpellIcons
    {
        public const int Size = 128;
        const float Scale = Size / 64f;

        static readonly Dictionary<string, (string cls, string d)[]> Drawings = new Dictionary<string, (string, string)[]>
        {
            { "bdf", new[] { ("a", "M3 27C16 9 33 5 45 11C58 18 63 33 56 45C49 58 31 61 20 51C25 50 28 48 29 45C19 48 9 46 2 40C10 40 15 38 17 34C11 34 6 31 3 27Z"), ("b", "M28 33A14 14 0 1 0 56 33A14 14 0 1 0 28 33Z"), ("c", "M38 30A7 7 0 1 0 52 30A7 7 0 1 0 38 30Z") } },
            { "souffle", new[] { ("a", "M2 32C16 27 22 8 42 5C37 12 39 17 45 17C53 17 58 12 61 9C62 20 57 26 51 28L63 32L50 37C57 40 62 46 61 56C55 48 49 47 44 48C39 50 40 55 43 60C24 56 16 38 2 32Z"), ("b", "M13 32C25 28 31 18 41 20C39 27 45 30 51 32C44 35 41 38 42 45C31 46 25 36 13 32Z"), ("c", "M23 32L36 27L42 32L36 37Z") } },
            { "pique", new[] { ("a", "M62 2L50 40L28 56L6 60L8 38L24 14Z"), ("b", "M62 2L24 14L8 38L32 33Z"), ("c", "M62 2L32 33L50 40Z"), ("a", "M50 46L60 44L56 60L46 56Z") } },
            { "mur", new[] { ("a", "M2 61V32L12 18L23 32V61ZM20 61V20L33 3L46 20V61ZM43 61V34L53 22L62 34V61Z"), ("b", "M12 18L2 32V61H11ZM33 3L20 20V61H31ZM53 22L43 34V61H52Z"), ("c", "M33 3L20 20L31 26ZM12 18L2 32L11 36ZM53 22L43 34L52 38Z") } },
            { "eclair", new[] { ("a", "M36 1L8 37H26L17 63L56 25H37L51 1Z"), ("b", "M37 7L18 32H34L28 49L44 30H29L42 7Z") } },
            { "orbe", new[] { ("a", "M13 32A19 19 0 1 0 51 32A19 19 0 1 0 13 32Z"), ("b", "M18 28A11 11 0 1 0 40 28A11 11 0 1 0 18 28Z"), ("c", "M31 18L22 31H29L26 40L38 27H31L35 18Z"), ("sa", "M10 22L3 17L8 13L4 5M54 42L61 47L56 51L60 59M42 10L47 3L51 8L59 4M22 54L17 61L13 56L5 60") } },
            { "onde", new[] { ("sa", "M42 5Q66 32 42 59"), ("sb", "M26 13Q43 32 26 51"), ("sc", "M11 22Q20 32 11 42") } },
            { "puits", new[] { ("sa", "M61 32A29 29 0 1 1 32 3"), ("sb", "M50 32A18 18 0 1 1 32 14"), ("c", "M24 32A8 8 0 1 0 40 32A8 8 0 1 0 24 32Z"), ("a", "M30 -4L44 4L30 13Z") } },
            { "echo", new[] { ("a", "M26 32A18 18 0 1 0 62 32A18 18 0 1 0 26 32Z"), ("b", "M28 14A18 18 0 0 0 28 50A24 24 0 0 1 28 14Z"), ("c", "M14 17A16 16 0 0 0 14 47A22 22 0 0 1 14 17Z") } },
            { "embers", new[] { ("a", "M5 50C2 36 12 37 14 24C18 35 26 38 23 50Z"), ("a", "M22 50C19 36 30 30 32 10C36 28 45 38 42 50Z"), ("a", "M41 50C38 36 48 36 50 22C54 34 62 38 59 50Z"), ("b", "M27 50C24 36 30 38 32 26C36 36 40 38 37 50Z"), ("c", "M29 50C26 36 30 44 32 38C36 42 38 38 35 50Z"), ("sa", "M2 57H62") } },
            { "coldcircle", new[] { ("sa", "M32 3V61M7 17.5L57 46.5M7 46.5L57 17.5"), ("sb", "M50 32A18 18 0 1 1 14 32A18 18 0 1 1 50 32Z"), ("c", "M24 32A8 8 0 1 0 40 32A8 8 0 1 0 24 32Z") } },
            { "splitspike", new[] { ("a", "M2 40L30 24L36 32L30 40Z"), ("b", "M2 40L30 24L32 32Z"), ("a", "M42 28L62 6L50 32Z"), ("c", "M44 32L63 30L46 38Z"), ("a", "M42 40L60 58L48 38Z") } },
            { "tornado", new[] { ("sa", "M4 12Q32 24 60 10"), ("sb", "M12 27Q32 37 52 25"), ("sa", "M20 41Q32 48 44 39"), ("sc", "M27 54Q32 58 38 53") } },
            { "zigzag", new[] { ("sa", "M4 54L22 34"), ("sb", "M22 34L34 48L46 22"), ("a", "M38 20L62 4L56 32L48 24Z") } },
            { "powder", new[] { ("sb", "M10 54Q2 34 20 26Q44 18 50 34Q54 50 34 48Q22 46 24 38"), ("a", "M24 40C14 32 20 22 26 12C28 22 38 26 34 36C32 42 28 42 24 40Z") } },
            { "jet", new[] { ("a", "M36 8L60 32L36 56L42 38H26V26H42Z"), ("b", "M22 26L4 32L22 38Z"), ("sc", "M16 14L4 18"), ("sc", "M16 50L4 46") } },
            { "wall", new[] { ("a", "M4 58V24L20 16L34 24V58Z"), ("b", "M8 38H30V44H8ZM8 28H18V34H8Z"), ("sc", "M42 22Q58 26 56 48"), ("a", "M46 44L56 58L64 42Z") } },
            { "opposite", new[] { ("a", "M8 60V30A10 10 0 1 1 26 30V60Z"), ("sc", "M32 6V60"), ("b", "M38 56V30A10 10 0 1 1 56 30V56L51 50L47 60L43 50Z") } },
            { "snare", new[] { ("sa", "M32 32V6M32 32L54.5 19M32 32L54.5 45M32 32V58M32 32L9.5 45M32 32L9.5 19"), ("b", "M32 1L39 12L32 18L25 12ZM59 16.5L53 28L46 24L46 16ZM59 47.5L46 48L46 40L53 36ZM32 63L25 52L32 46L39 52ZM5 47.5L11 36L18 40L18 48ZM5 16.5L18 16L18 24L11 28Z"), ("c", "M32 22L41 27V37L32 42L23 37V27Z") } },
            { "slider", new[] { ("a", "M20 34L30 22L52 20L62 32L60 48L48 56H28L18 48Z"), ("b", "M20 34L30 22L52 20L62 32L46 38L30 38Z"), ("sc", "M4 28H12"), ("sc", "M2 41H10"), ("sc", "M5 54H15") } },
            { "windshift", new[] { ("sa", "M8 58Q10 26 40 26"), ("sb", "M26 58Q28 42 44 41"), ("sc", "M4 36Q8 10 36 10"), ("a", "M40 8L63 26L40 46L46 27Z") } },
            { "double", new[] { ("b", "M30 58V28A11 11 0 1 1 52 28V58L46 51L41 60L36 51Z"), ("a", "M8 60V32A12 12 0 1 1 32 32V60L26 53L20 62L14 53Z"), ("c", "M14 40L20 33L26 40L20 47Z") } },
            { "moveout", new[] { ("a", "M8 20L32 8L56 20L52 34L42 44L32 40L22 46L12 34Z"), ("b", "M8 20L32 8L56 20L32 32Z"), ("sc", "M6 58H20"), ("sc", "M44 58H58"), ("a", "M28 50L34 48L37 55L31 58Z") } },
            { "surf", new[] { ("a", "M2 54C18 52 20 14 46 12C58 12 63 22 58 30C54 24 46 24 44 31C42 41 50 50 62 54Z"), ("b", "M12 54C26 48 28 24 44 20C38 28 36 44 48 54Z"), ("c", "M20 12A6 6 0 1 0 32 12A6 6 0 1 0 20 12Z") } },
            { "late", new[] { ("a", "M36 60V28A12 12 0 1 1 60 28V60L54 53L48 62L42 53Z"), ("c", "M42 34L48 27L54 34L48 41Z"), ("sb", "M4 54Q10 34 26 40"), ("sc", "M8 22V12H18"), ("sc", "M8 12L26 26") } },
            { "roll", new[] { ("a", "M4 22L60 42V54L4 34Z"), ("sb", "M12 14Q20 8 27 17Q34 26 42 20"), ("b", "M50 24L62 40L44 36Z"), ("sc", "M6 48Q14 44 20 50Q26 56 34 52") } },
            { "pole", new[] { ("a", "M28 8H36V60H28Z"), ("a", "M12 16H52V23H12Z"), ("b", "M16 23H22V34H16ZM42 23H48V34H42Z"), ("c", "M52 30L40 46H48L42 62L60 40H51L56 30Z") } }
        };

        static readonly Dictionary<string, string> KeyOf = new Dictionary<string, string>
        {
            { "SPELL_FIREBALL", "bdf" }, { "SPELL_BREATH", "souffle" }, { "SPELL_ICE_SPIKE", "pique" }, { "SPELL_FROST_WALL", "mur" },
            { "SPELL_LIGHTNING", "eclair" }, { "SPELL_STORM_ORB", "orbe" }, { "SPELL_WAVE", "onde" }, { "SPELL_WELL", "puits" },
            { "SPELL_DOUBLE", "echo" }, { "SPELL_EMBERS", "embers" }, { "SPELL_COLD_CIRCLE", "coldcircle" }, { "SPELL_POLE", "pole" }, { "SPELL_SHADOW_OPPOSITE", "opposite" }, { "SPELL_WALL", "wall" }, { "SPELL_ZIGZAG", "zigzag" }, { "SPELL_TORNADO", "tornado" },
            { "SPELL_SPLIT_SPIKE", "splitspike" },
            { "SPELL_JET", "jet" }, { "SPELL_POWDER_TRAIL", "powder" },
            { "SPELL_ICE_SNARE", "snare" }, { "SPELL_SLIDER", "slider" }, { "SPELL_WIND_SHIFT", "windshift" }, { "SPELL_SHADOW_DOUBLE", "double" }, { "SPELL_MOVE_OUT", "moveout" }, { "SPELL_SURF", "surf" }, { "SPELL_SHADOW_LATE", "late" }, { "SPELL_ROLL", "roll" },
        };

        static readonly Color LitA = new Color32(0x1B, 0x15, 0x28, 255), LitB = new Color32(0x5C, 0x6A, 0x80, 255), LitC = new Color32(0x8E, 0x9E, 0xB3, 255);
        static readonly Color DarkA = new Color32(0xDC, 0xE4, 0xEE, 255), DarkB = new Color32(0x8E, 0x9E, 0xB3, 255), DarkC = Color.white;
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static bool Has(string spellId) => spellId != null && KeyOf.ContainsKey(spellId);

        /// <summary>The logo of a spell (null when it has none); the Image using it stays white.</summary>
        public static Sprite Get(string spellId, bool lit)
        {
            if (!Has(spellId)) return null;
            string key = spellId + (lit ? "+" : "-");
            if (Cache.TryGetValue(key, out var cached) && cached != null) return cached;
            var canvas = new SpriteCanvas(Size, Size);
            foreach (var (cls, d) in Drawings[KeyOf[spellId]])
            {
                char tone = cls[cls.Length - 1];
                var color = tone == 'a' ? (lit ? LitA : DarkA) : tone == 'b' ? (lit ? LitB : DarkB) : (lit ? LitC : DarkC);
                var paths = Flatten(d);
                if (cls[0] == 's')
                {
                    foreach (var path in paths)
                        for (int i = 0; i + 1 < path.Length; i++) canvas.Line(path[i], path[i + 1], 7f * Scale, color);
                }
                else canvas.FillPaths(paths, color, 1f, Vector2.zero);
            }
            var sprite = canvas.ToSprite();
            sprite.name = "Spell_" + key;
            Cache[key] = sprite;
            return sprite;
        }

        // Path data (M L H V C Q A Z, absolute) to polylines in sprite pixels (y down, as in the sprite canvas).
        static List<Vector2[]> Flatten(string d)
        {
            var result = new List<Vector2[]>();
            var current = new List<Vector2>();
            Vector2 at = Vector2.zero, start = Vector2.zero;
            int i = 0;
            while (i < d.Length)
            {
                char cmd = d[i++];
                var n = new List<float>();
                int j = i;
                while (j < d.Length && !char.IsLetter(d[j]))
                {
                    if (d[j] == ' ' || d[j] == ',') { j++; continue; }
                    int k = j + 1;
                    bool dot = d[j] == '.';
                    while (k < d.Length && (char.IsDigit(d[k]) || (d[k] == '.' && !dot))) { if (d[k] == '.') dot = true; k++; }
                    n.Add(float.Parse(d.Substring(j, k - j), CultureInfo.InvariantCulture));
                    j = k;
                }
                i = j;
                int p = 0;
                switch (cmd)
                {
                    case 'M':
                        if (current.Count > 1) result.Add(current.ToArray());
                        current = new List<Vector2>();
                        at = start = P(n[0], n[1]); current.Add(at); p = 2;
                        while (p + 1 < n.Count) { at = P(n[p], n[p + 1]); current.Add(at); p += 2; }
                        break;
                    case 'L': for (; p + 1 < n.Count; p += 2) { at = P(n[p], n[p + 1]); current.Add(at); } break;
                    case 'H': for (; p < n.Count; p++) { at = new Vector2(n[p] * Scale, at.y); current.Add(at); } break;
                    case 'V': for (; p < n.Count; p++) { at = new Vector2(at.x, n[p] * Scale); current.Add(at); } break;
                    case 'C':
                        for (; p + 5 < n.Count; p += 6)
                        {
                            Vector2 a = at, b = P(n[p], n[p + 1]), c = P(n[p + 2], n[p + 3]), e = P(n[p + 4], n[p + 5]);
                            for (int s = 1; s <= 12; s++) { float t = s / 12f, u = 1f - t; current.Add(u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * e); }
                            at = e;
                        }
                        break;
                    case 'Q':
                        for (; p + 3 < n.Count; p += 4)
                        {
                            Vector2 a = at, b = P(n[p], n[p + 1]), e = P(n[p + 2], n[p + 3]);
                            for (int s = 1; s <= 12; s++) { float t = s / 12f, u = 1f - t; current.Add(u * u * a + 2f * u * t * b + t * t * e); }
                            at = e;
                        }
                        break;
                    case 'A':
                        for (; p + 6 < n.Count; p += 7)
                        {
                            var e = P(n[p + 5], n[p + 6]);
                            Arc(current, at, e, n[p] * Scale, n[p + 1] * Scale, n[p + 3] != 0f, n[p + 4] != 0f);
                            at = e;
                        }
                        break;
                    case 'Z':
                        if (current.Count > 0) current.Add(start);
                        at = start;
                        break;
                }
            }
            if (current.Count > 1) result.Add(current.ToArray());
            return result;
        }

        static Vector2 P(float x, float y) => new Vector2(x * Scale, y * Scale);

        // Circular arc between two points (our arcs are circles); same frame as the SVG (y down), so the flags keep their meaning.
        static void Arc(List<Vector2> into, Vector2 a, Vector2 b, float r, float ry, bool large, bool sweepSvg)
        {
            bool sweep = sweepSvg;
            Vector2 mid = (a + b) * 0.5f, half = (b - a) * 0.5f;
            float h2 = half.sqrMagnitude;
            if (h2 < 1e-6f) return;
            if (r * r < h2) r = Mathf.Sqrt(h2);
            float dist = Mathf.Sqrt(Mathf.Max(0f, r * r - h2));
            Vector2 normal = new Vector2(-half.y, half.x).normalized;
            Vector2 centre = mid + normal * dist * (large != sweep ? 1f : -1f);
            float a0 = Mathf.Atan2(a.y - centre.y, a.x - centre.x), a1 = Mathf.Atan2(b.y - centre.y, b.x - centre.x);
            float delta = a1 - a0;
            if (sweep && delta < 0f) delta += Mathf.PI * 2f;
            if (!sweep && delta > 0f) delta -= Mathf.PI * 2f;
            int steps = Mathf.Max(8, Mathf.CeilToInt(Mathf.Abs(delta) / (Mathf.PI * 2f) * 48f));
            for (int s = 1; s <= steps; s++)
            {
                float t = a0 + delta * s / steps;
                into.Add(centre + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r);
            }
        }
    }
}
