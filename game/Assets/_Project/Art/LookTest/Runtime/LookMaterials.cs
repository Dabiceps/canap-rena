using CanapRena.Core;
using UnityEngine;

namespace CanapRena.LookTest
{
    /// <summary>Runtime materials of the two looks: one per decor kit, one per player colour, one outline per player. Created once, shared.</summary>
    public static class LookMaterials
    {
        public const string ShaderA = "CanapRena/LookTest/A Painted";
        public const string ShaderB = "CanapRena/LookTest/B Toon";
        public const string ShaderOutline = "CanapRena/LookTest/B Outline";
        public const string NamePrefix = "Look";
        // One material per shader under LookTest/Resources: it pulls the shader into player builds (Shader.Find alone does not).
        const string HolderA = "LookTestShader_A";
        const string HolderB = "LookTestShader_B";
        const string HolderOutline = "LookTestShader_Outline";

        /// <summary>Colour codes of the game kept under the looks (bouncing wall teal, ice slab pale blue), as a multiplier of the kit texture.</summary>
        public enum Tint { Bounce = 0, Ice = 1 }
        const int TintCount = 2;

        const int KitCount = 7;
        static Material[] _blocks = new Material[3 * KitCount];
        static Material[] _players = new Material[3 * 4];
        static Material[] _outlines = new Material[4];
        static Material[] _tinted = new Material[3 * TintCount];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _blocks = new Material[3 * KitCount];
            _players = new Material[3 * 4];
            _outlines = new Material[4];
            _tinted = new Material[3 * TintCount];
        }

        public static bool IsLookMaterial(Material m) => m != null && m.name.StartsWith(NamePrefix, System.StringComparison.Ordinal);

        /// <summary>True when the shaders of this look are found (they are compiled in the project).</summary>
        public static bool Ready(Look look)
        {
            if (look == Look.Default) return true;
            if (FindShader(look == Look.A ? ShaderA : ShaderB) == null) return false;
            return look != Look.B || FindShader(ShaderOutline) != null;
        }

        public static Material Block(Look look, Kit kit)
        {
            int i = (int)look * KitCount + (int)kit;
            if (_blocks[i] != null) return _blocks[i];
            bool a = look == Look.A;
            var m = Create(a ? ShaderA : ShaderB, NamePrefix + look + "_" + kit);
            m.SetTexture("_BaseMap", PaintedTextures.Get(kit, a));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_SideDarken", a ? 0.30f : 0.35f);
            m.SetFloat("_RimStrength", 0f); // no rim light on the decor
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
            // Ratio game colour / look kit colour (gamma): WallBounce #3F7F86 over wall #8A7D70, IceSlab #A8D4E0 over floor #B9A58A.
            m.SetColor("_BaseColor", tint == Tint.Bounce ? new Color(0.46f, 1.02f, 1.20f, 1f) : new Color(0.91f, 1.29f, 1.62f, 1f));
            _tinted[i] = m;
            return m;
        }

        public static Material Player(Look look, int playerId)
        {
            int id = ((playerId % 4) + 4) % 4;
            int i = (int)look * 4 + id;
            if (_players[i] != null) return _players[i];
            bool a = look == Look.A;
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
            string holder = shaderName == ShaderA ? HolderA : shaderName == ShaderB ? HolderB : HolderOutline;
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
