using CanapRena.Core;
using UnityEngine;

namespace CanapRena.LookTest
{
    /// <summary>
    /// Runtime materials of the looks: one per decor kit, one per player colour, one outline per player. Created once, shared.
    /// Decor: A = per-block painted, B and D = flat toon, C = painted in world space (continuous). Players: A and D = painted, B and C = toon + outline.
    /// </summary>
    public static class LookMaterials
    {
        public const string ShaderA = "CanapRena/LookTest/A Painted";
        public const string ShaderB = "CanapRena/LookTest/B Toon";
        public const string ShaderWorld = "CanapRena/LookTest/A Painted World";
        public const string ShaderOutline = "CanapRena/LookTest/B Outline";
        public const string NamePrefix = "Look";
        // One material per shader under LookTest/Resources: it pulls the shader into player builds (Shader.Find alone does not).
        const string HolderA = "LookTestShader_A";
        const string HolderB = "LookTestShader_B";
        const string HolderWorld = "LookTestShader_World";
        const string HolderOutline = "LookTestShader_Outline";

        /// <summary>Colour codes of the game kept under the looks (bouncing wall teal, ice slab pale blue), as a multiplier of the kit texture.</summary>
        public enum Tint { Bounce = 0, Ice = 1 }
        const int TintCount = 2;

        const int KitCount = 7;
        const int LookCount = 5; // Default, A, B, C, D
        static Material[] _blocks = new Material[LookCount * KitCount];
        static Material[] _players = new Material[LookCount * 4];
        static Material[] _outlines = new Material[4];
        static Material[] _tinted = new Material[LookCount * TintCount];
        static Material[] _ramps = new Material[LookCount];

        // ---- Light pass of look C (tuning in one place) ----
        /// <summary>Shadow light colour of the decor in C (sRGB Color, so linear about 0.50 / 0.46 / 0.72): cold violet, about 50 % of the lit luminance (was 0.62 / 0.58 / 0.80 sRGB, about 33 %). Never black.</summary>
        public static readonly Color ShadowTintC = new Color(0.735f, 0.710f, 0.860f, 1f);
        /// <summary>Light rim of the ramps and fall edges in C: pale warm, below the bloom threshold (1.0), readable in shadow.</summary>
        public static readonly Color EdgeLightC = new Color(0.96f, 0.90f, 0.76f, 1f);
        public const float EdgeGlowRamp = 0.9f;
        public const float EdgeGlowFallEdge = 0.9f;
        public const float EdgeWidthRamp = 0.09f;   // block UV (a ramp is 1 m wide, 1.41 m long)
        public const float EdgeWidthFallEdge = 0.07f;
        /// <summary>Bouncing wall sign in C: pale cool stone top + chevrons, one code everywhere (no red).</summary>
        public static readonly Color BounceMarkC = new Color(0.74f, 0.78f, 0.86f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _blocks = new Material[LookCount * KitCount];
            _players = new Material[LookCount * 4];
            _outlines = new Material[4];
            _tinted = new Material[LookCount * TintCount];
            _ramps = new Material[LookCount];
        }

        public static bool IsLookMaterial(Material m) => m != null && m.name.StartsWith(NamePrefix, System.StringComparison.Ordinal);

        /// <summary>True when the shaders of this look are found (they are compiled in the project).</summary>
        public static bool Ready(Look look)
        {
            switch (look)
            {
                case Look.Default: return true;
                case Look.A: return FindShader(ShaderA) != null;
                case Look.B: return FindShader(ShaderB) != null && FindShader(ShaderOutline) != null;
                case Look.C: return FindShader(ShaderWorld) != null && FindShader(ShaderB) != null && FindShader(ShaderOutline) != null;
                default: return FindShader(ShaderB) != null && FindShader(ShaderA) != null; // D
            }
        }

        /// <summary>Characters get the toon outline in B and C (toon characters).</summary>
        public static bool HasOutline(Look look) => look == Look.B || look == Look.C;

        // Decor style of a look: A painted per block, C painted in world space, B and D flat toon.
        static bool DecorToon(Look look) => look == Look.B || look == Look.D;
        // Character style of a look: A and D painted, B and C toon.
        static bool PlayerToon(Look look) => look == Look.B || look == Look.C;

        public static Material Block(Look look, Kit kit)
        {
            int i = (int)look * KitCount + (int)kit;
            if (_blocks[i] != null) return _blocks[i];
            if (look == Look.C) { _blocks[i] = WorldBlock(look, kit); return _blocks[i]; }
            bool a = !DecorToon(look);
            var m = Create(a ? ShaderA : ShaderB, NamePrefix + look + "_" + kit);
            m.SetTexture("_BaseMap", PaintedTextures.Get(kit, a));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_SideDarken", a ? 0.30f : 0.35f);
            m.SetFloat("_RimStrength", 0f); // no rim light on the decor
            if (kit == Kit.Wall || kit == Kit.Cover) m.SetVector("_SideTint", WarmSideTint);
            if (!a)
            {
                // Stylised specular: a small hard highlight on stone / wood, none on the floor (calm, readable).
                bool shiny = kit == Kit.Wall || kit == Kit.Cover || kit == Kit.Destructible || kit == Kit.Pillar;
                m.SetFloat("_SpecStrength", shiny ? 0.16f : 0f);
            }
            _blocks[i] = m;
            return m;
        }

        /// <summary>The kit material of this look, tinted to keep a gameplay colour code (bouncing wall, ice slab).</summary>
        public static Material Tinted(Look look, Kit kit, Tint tint)
        {
            int i = (int)look * TintCount + (int)tint;
            if (_tinted[i] != null) return _tinted[i];
            var m = new Material(Block(look, kit)) { name = NamePrefix + look + "_" + kit + "_" + tint, enableInstancing = true };
            // Bouncing wall: warm stone with a faint cool shift (client: walls in warm stone, never green-blue; the game teal #3F7F86
            // turned every arena wall teal). Ice slab: ratio game colour / floor kit colour (gamma), IceSlab #A8D4E0 over floor #B9A58A.
            var kitBase = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white; // keeps the C wall multiplier
            m.SetColor("_BaseColor", kitBase * (tint == Tint.Bounce ? new Color(0.94f, 0.97f, 1.00f, 1f) : new Color(0.91f, 1.29f, 1.62f, 1f)));
            if (look == Look.C && tint == Tint.Bounce)
            {
                m.SetFloat("_BounceMark", 1f);
                m.SetColor("_BounceColor", BounceMarkC);
            }
            _tinted[i] = m;
            return m;
        }

        /// <summary>Ramp material: the floor kit, plus (look C only) a light rim on every edge that stays visible in shadow.</summary>
        public static Material Ramp(Look look)
        {
            if (look != Look.C) return Block(look, Kit.Floor);
            int i = (int)look;
            if (_ramps[i] != null) return _ramps[i];
            var m = new Material(Block(look, Kit.Floor)) { name = NamePrefix + look + "_Ramp", enableInstancing = true };
            m.SetFloat("_EdgeGlow", EdgeGlowRamp);
            m.SetFloat("_EdgeWidth", EdgeWidthRamp);
            m.SetColor("_EdgeColor", EdgeLightC);
            m.SetFloat("_EdgeTopOnly", 0f);
            _ramps[i] = m;
            return m;
        }

        public static Material Player(Look look, int playerId)
        {
            int id = ((playerId % 4) + 4) % 4;
            int i = (int)look * 4 + id;
            if (_players[i] != null) return _players[i];
            bool a = !PlayerToon(look);
            var m = Create(a ? ShaderA : ShaderB, NamePrefix + look + "_Player" + id);
            m.SetTexture("_BaseMap", PaintedTextures.Get(Kit.Player, a));
            m.SetColor("_BaseColor", PlayerPalette.Get(id)); // read from the palette, never copied
            m.SetFloat("_SideDarken", 0.2f);
            m.SetFloat("_RimStrength", 1f);
            m.SetColor("_RimColor", new Color32(0xFF, 0xC7, 0x7A, 0xFF)); // warm light
            if (!a) m.SetFloat("_SpecStrength", 0.35f);
            _players[i] = m;
            return m;
        }

        static readonly Vector4 WarmSideTint = new Vector4(0.76f, 0.72f, 0.74f, 1f); // side faces of stone: no blue shift

        /// <summary>Decor material of look C: world-space painted shader, one per kit, parameters per kit.</summary>
        static Material WorldBlock(Look look, Kit kit)
        {
            var m = Create(ShaderWorld, NamePrefix + look + "_" + kit);
            m.SetTexture("_PaintMap", PaintedTextures.WorldPaint());
            m.SetTexture("_MarksMap", PaintedTextures.Marks(kit));
            m.SetFloat("_UseMarks", PaintedTextures.HasMarks(kit) ? 1f : 0f);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_SideDarken", 0.30f);
            m.SetFloat("_GroundY", 0f); // floor top is y = 0 in ArenaBuilder
            m.SetColor("_ShadowTint", ShadowTintC); // lighter cold shadows (light pass)
            m.SetColor("_MossColor", new Color32(0x6E, 0x7F, 0x5A, 0xFF));
            m.SetColor("_DirtColor", new Color32(0x4A, 0x3F, 0x36, 0xFF));
            m.SetColor("_JointColor", new Color32(0x6F, 0x62, 0x54, 0xFF));
            switch (kit)
            {
                case Kit.Floor: // clear and calm: timid moss, joints very attenuated
                    SetKit(m, 0xB9A58A, 0xC6B396, 0.07f, 0.12f, 0.15f, 0.30f, 0f, 0f); // lead dev pass: joints 0.30 -> 0.15, macro 0.07 -> 0.12
                    break;
                case Kit.Wall: // warm stone #8A7D70, darker and a touch more saturated than the floor
                    SetKit(m, 0x8A7D70, 0x7E7165, 0.14f, 0.10f, 0.40f, 0.40f, 0.55f, 0.5f);
                    m.SetColor("_BaseColor", new Color(1.04f, 0.99f, 0.92f, 1f));
                    m.SetColor("_JointColor", new Color32(0x54, 0x48, 0x3E, 0xFF));
                    m.SetVector("_SideTint", WarmSideTint);
                    break;
                case Kit.Cover:
                    SetKit(m, 0x8E7456, 0x7B6249, 0.15f, 0.10f, 0.45f, 0f, 0.5f, 0.5f);
                    m.SetColor("_JointColor", new Color32(0x4F, 0x3F, 0x30, 0xFF));
                    m.SetVector("_SideTint", WarmSideTint);
                    break;
                case Kit.Destructible: // cracks + warm rim from the marks map
                    SetKit(m, 0xA88F66, 0x95794F, 0.12f, 0.08f, 0f, 0f, 0.3f, 0.3f);
                    break;
                case Kit.Pillar:
                    SetKit(m, 0x857F84, 0x716C77, 0.12f, 0.08f, 0f, 0f, 0.2f, 0.3f);
                    break;
                default: // Edge: dark base (floor joint colour, never darker) + light rim from the marks map
                    SetKit(m, 0x6F6254, 0x7C6E5E, 0.07f, 0.05f, 0f, 0f, 0.2f, 0f);
                    m.SetFloat("_EdgeGlow", EdgeGlowFallEdge); // light rim on the top face, independent of the key light
                    m.SetFloat("_EdgeWidth", EdgeWidthFallEdge);
                    m.SetColor("_EdgeColor", EdgeLightC);
                    m.SetFloat("_EdgeTopOnly", 1f);
                    break;
            }
            return m;
        }

        // colour, alternate, stroke amplitude, macro value, joint strength, moss, dirt, edge wear
        static void SetKit(Material m, uint rgb, uint alt, float stroke, float macroValue, float joint, float moss, float dirt, float wear)
        {
            m.SetColor("_KitColor", Hex(rgb));
            m.SetColor("_KitAlt", Hex(alt));
            m.SetFloat("_StrokeAmp", stroke);
            m.SetFloat("_MacroValue", macroValue);
            m.SetFloat("_JointStrength", joint);
            m.SetFloat("_Moss", moss);
            m.SetFloat("_Dirt", dirt);
            m.SetFloat("_EdgeWear", wear);
        }

        static Color Hex(uint rgb) => new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);

        /// <summary>Dark outline tinted by the player colour and the cold shadow colour #2B2A3A (never pure black).</summary>
        public static Material Outline(int playerId)
        {
            int id = ((playerId % 4) + 4) % 4;
            if (_outlines[id] != null) return _outlines[id];
            var m = Create(ShaderOutline, NamePrefix + "B_Outline" + id);
            var p = PlayerPalette.Get(id);
            var dark = new Color(p.r * 0.30f, p.g * 0.30f, p.b * 0.30f, 1f);
            var cold = new Color32(0x2B, 0x2A, 0x3A, 0xFF);
            m.SetColor("_OutlineColor", Color.Lerp(dark, cold, 0.5f));
            m.SetFloat("_OutlineWidth", 2.5f);
            m.SetFloat("_Radial", 1f);
            _outlines[id] = m;
            return m;
        }

        static Material Create(string shaderName, string name)
        {
            var m = new Material(FindShader(shaderName)) { name = name, enableInstancing = true };
            return m;
        }

        static Shader FindShader(string shaderName)
        {
            string holder = shaderName == ShaderA ? HolderA : shaderName == ShaderB ? HolderB : shaderName == ShaderWorld ? HolderWorld : HolderOutline;
            var mat = Resources.Load<Material>(holder);
            if (mat != null && mat.shader != null && mat.shader.isSupported) return mat.shader;
            return Shader.Find(shaderName); // editor fallback
        }

        /// <summary>Frees the materials (editor capture tool).</summary>
        public static void Clear()
        {
            Free(_blocks);
            Free(_players);
            Free(_outlines);
            Free(_tinted);
            Free(_ramps);
            ResetStatics();
        }

        static void Free(Material[] list)
        {
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == null) continue;
                if (Application.isPlaying) Object.Destroy(list[i]); else Object.DestroyImmediate(list[i]);
            }
        }
    }
}
