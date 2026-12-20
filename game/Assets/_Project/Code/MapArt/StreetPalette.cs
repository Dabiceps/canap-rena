using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>
    /// Every colour and light of the lantern street, in one place (values of docs/art/map/src/lieux.js, « rue »). Pushed as shader
    /// globals: one row per <see cref="Paint"/>.
    /// </summary>
    public static class StreetPalette
    {
        public const string ShaderName = "StreetPaint";

        // pattern of the faces: 0 plain, 1 bricks / tiles, 2 flagstones, 3 planks
        struct Row { public uint Side, Top; public int SidePattern, TopPattern; public float Edge, Amount, Glow; public uint EdgeColor; }
        static readonly Row[] Rows = new Row[16];

        public static readonly Color Night = new Color32(0x0D, 0x13, 0x26, 0xFF);
        public static readonly Color Moon = new Color32(0xA9, 0xBC, 0xFF, 0xFF);
        public const float MoonIntensity = 0.95f;
        public static readonly Color Sky = new Color32(0xB4, 0xBC, 0xF0, 0xFF);
        public static readonly Color Bounce = new Color32(0x9A, 0x86, 0xA8, 0xFF);
        public const float AmbientIntensity = 0.5f;
        public static readonly Color LanternLight = new Color32(0xFF, 0xC4, 0x74, 0xFF);
        public const float GarlandIntensity = 10f, GarlandRange = 9f, LampIntensity = 7f, LampRange = 7f;
        /// <summary>Danger of the sudden death: hot red, far from the lantern orange.</summary>
        public static readonly Color Alarm = new Color32(0xFF, 0x4A, 0x3A, 0xFF);

        static void Set(Paint p, uint side, uint top, int sidePattern, int topPattern, float edge, float amount, float glow = 0f, uint edgeColor = 0xFFF3DA)
            => Rows[(int)p] = new Row { Side = side, Top = top, SidePattern = sidePattern, TopPattern = topPattern, Edge = edge, Amount = amount, Glow = glow, EdgeColor = edgeColor };

        static Color Hex(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        static Vector4 Linear(Color c, float w)
        {
            c = c.linear;
            return new Vector4(c.r, c.g, c.b, w);
        }

        public static void Push()
        {
            Set(Paint.Pave, 0x7F7390, 0xB3A6B4, 1, 2, 0.35f, 0.3f);
            Set(Paint.WoodFloor, 0x7F7390, 0x9A6C56, 1, 3, 0.3f, 0.3f);
            Set(Paint.Plaster, 0xD9C6B0, 0x8A5E4C, 0, 3, 0.25f, 0.35f);
            Set(Paint.PlasterDark, 0xB9A9B8, 0x8A5E4C, 0, 3, 0.25f, 0.35f);
            Set(Paint.Crate, 0x8A5E4C, 0xA06A50, 3, 3, 0.45f, 0.3f);
            Set(Paint.Tread, 0xEBDCC0, 0xEBDCC0, 0, 0, 0f, 0.2f, 0.12f);
            Set(Paint.RoofBlue, 0x3E5A74, 0x3E5A74, 1, 1, 0.5f, 0.3f, 0f, 0x9FB0D8);
            Set(Paint.RoofPurple, 0x5A4A78, 0x5A4A78, 1, 1, 0.5f, 0.3f, 0f, 0x9FB0D8);
            Set(Paint.RoofGreen, 0x4A6470, 0x4A6470, 1, 1, 0.5f, 0.3f, 0f, 0x9FB0D8);
            Set(Paint.Window, 0xFFBE5A, 0xFFBE5A, 0, 0, 0f, 0f, 1.3f);
            Set(Paint.Lantern, 0xFFB347, 0xFFB347, 0, 0, 0f, 0f, 1.6f);
            Set(Paint.Post, 0x5C4038, 0x5C4038, 0, 0, 0f, 0.2f);
            Set(Paint.City, 0x6A6088, 0x4A5680, 0, 1, 0f, 0.3f);
            Set(Paint.CityWindow, 0xE0A865, 0xE0A865, 0, 0, 0f, 0f, 0.9f);
            Set(Paint.Bronze, 0x3F7F72, 0x3F7F72, 0, 0, 0.5f, 0.35f, 0f, 0xCFE9C8);

            var side = new Vector4[16];
            var top = new Vector4[16];
            var edge = new Vector4[16];
            var param = new Vector4[16];
            for (int i = 0; i < 16; i++)
            {
                var r = Rows[i];
                side[i] = Linear(Hex(r.Side), r.SidePattern);
                top[i] = Linear(Hex(r.Top), r.TopPattern);
                edge[i] = Linear(Hex(r.EdgeColor), r.Edge);
                param[i] = new Vector4(r.Amount, r.Glow, 0f, 0f);
            }
            Shader.SetGlobalVectorArray("_StreetSide", side);
            Shader.SetGlobalVectorArray("_StreetTop", top);
            Shader.SetGlobalVectorArray("_StreetEdge", edge);
            Shader.SetGlobalVectorArray("_StreetParam", param);
            Shader.SetGlobalVector("_StreetSky", Linear(Sky, 1f) * AmbientIntensity);
            Shader.SetGlobalVector("_StreetBounce", Linear(Bounce, 1f) * AmbientIntensity);
            Shader.SetGlobalVector("_StreetNight", Linear(Night, 1f));
            Shader.SetGlobalVector("_StreetAlarmColor", Linear(Alarm, 1f));
            Shader.SetGlobalTexture("_StreetNoise", NoiseVolume());
        }

        static Texture3D _noise;

        // 32^3 white noise, repeated: one trilinear sample with smoothed coordinates = one octave of value noise.
        static Texture3D NoiseVolume()
        {
            if (_noise != null) return _noise;
            const int size = 32;
            var data = new byte[size * size * size];
            uint s = 12345;
            for (int i = 0; i < data.Length; i++)
            {
                s = unchecked(s * 1664525u + 1013904223u);
                data[i] = (byte)(s >> 24);
            }
            _noise = new Texture3D(size, size, size, TextureFormat.R8, false)
            {
                name = "StreetNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            _noise.SetPixelData(data, 0);
            _noise.Apply(false, true);
            return _noise;
        }

        public static Material Create(string name)
            => new Material(Resources.Load<Shader>(ShaderName)) { name = name, hideFlags = HideFlags.DontSave };
    }
}
