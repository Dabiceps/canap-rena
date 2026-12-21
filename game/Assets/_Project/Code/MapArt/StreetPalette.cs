using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>Pushes the colours and lights of a <see cref="MapTheme"/> to the shaders: one row per <see cref="Paint"/>.</summary>
    public static class StreetPalette
    {
        public const string ShaderName = "StreetPaint", ObjectShaderName = "StreetObject", BackdropShaderName = "StreetBackdrop";

        public static readonly Color LanternLight = new Color32(0xFF, 0xC4, 0x74, 0xFF);
        public const float GarlandIntensity = 10f, GarlandRange = 9f, LampIntensity = 7f, LampRange = 7f;
        /// <summary>Danger of the sudden death: hot red, far from the lantern orange.</summary>
        public static readonly Color Alarm = new Color32(0xFF, 0x4A, 0x3A, 0xFF);

        static Color Hex(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        static Vector4 Linear(Color c, float w)
        {
            c = c.linear;
            return new Vector4(c.r, c.g, c.b, w);
        }

        public static void Push(MapTheme theme)
        {
            var side = new Vector4[16];
            var top = new Vector4[16];
            var edge = new Vector4[16];
            var param = new Vector4[16];
            foreach (var r in theme.Rows)
            {
                int i = (int)r.Paint;
                side[i] = Linear(Hex(r.Side), (int)r.SidePattern);
                top[i] = Linear(Hex(r.Top), (int)r.TopPattern);
                edge[i] = Linear(Hex(r.EdgeColor), r.Edge);
                param[i] = new Vector4(r.Amount, r.Glow, 0f, 0f);
            }
            Shader.SetGlobalVectorArray("_StreetSide", side);
            Shader.SetGlobalVectorArray("_StreetTop", top);
            Shader.SetGlobalVectorArray("_StreetEdge", edge);
            Shader.SetGlobalVectorArray("_StreetParam", param);
            Shader.SetGlobalVector("_StreetSky", Linear(theme.Sky, 1f) * theme.Ambient);
            Shader.SetGlobalVector("_StreetBounce", Linear(theme.Bounce, 1f) * theme.Ambient);
            Shader.SetGlobalVector("_StreetNight", Linear(theme.Void, 1f));
            Shader.SetGlobalVector("_StreetBeyond", Linear(theme.Far, 1f));
            Shader.SetGlobalVector("_StreetLevels", new Vector4(theme.Low, theme.High, theme.HeightContrast, 0f));
            Shader.SetGlobalVector("_StreetSink", theme.Sink);
            Shader.SetGlobalVector("_StreetFar", theme.FarFade);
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

        public static Material Create(string name, string shader = ShaderName)
            => new Material(Resources.Load<Shader>(shader)) { name = name, hideFlags = HideFlags.DontSave };
    }
}
