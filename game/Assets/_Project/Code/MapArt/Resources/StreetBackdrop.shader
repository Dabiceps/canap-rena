// What lies far below the map, and its still waters: one painted plane per map. Port of bg() and water() of docs/art/map/src.
// _Kind: MapTheme.Backdrop. Unlit: its colours are the final ones.
Shader "CanapRena/Street Backdrop"
{
    Properties { _Kind ("Which picture", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        Pass
        {
            Name "Backdrop"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind;
            CBUFFER_END
            float4 _StreetNight, _StreetBeyond, _StreetOrigin;
            TEXTURE3D(_StreetNoise); SAMPLER(sampler_StreetNoise);

            float n3(float3 p)
            {
                float3 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return SAMPLE_TEXTURE3D_LOD(_StreetNoise, sampler_StreetNoise, (i + f + 0.5) / 32, 0).r;
            }
            float fb(float3 p) { return n3(p) * 0.5 + n3(p * 2.1 + 3) * 0.28 + n3(p * 4.3 + 7) * 0.22; }
            float h1(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };

            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                float3 local = positionOS.xyz;
                o.p = float2(local.x - _StreetOrigin.x, _StreetOrigin.y - local.z);
                return o;
            }

            half4 frag(Varyings v) : SV_Target
            {
                float2 p = v.p;
                float3 a = _StreetNight.rgb, b = _StreetBeyond.rgb, c = a;
                int kind = (int)(_Kind + 0.5);
                if (kind == 1) // plain with a river
                {
                    float h = fb(float3(p * 0.035, 1)), st = (n3(float3(p * 0.5, 3)) - 0.5) * 0.12;
                    c = lerp(a * 0.62, a * 0.85, smoothstep(0.3, 0.5, h + st));
                    c = lerp(c, lerp(a, b, 0.45), smoothstep(0.5, 0.53, h + st));
                    c = lerp(c, lerp(a, b, 0.8), smoothstep(0.62, 0.66, h + st));
                    float r = abs(n3(float3(p * 0.022, 9)) - 0.5);
                    c = lerp(c, float3(0.75, 0.88, 0.84), 1 - smoothstep(0.008, 0.013, r));
                }
                else if (kind == 2) // fields and a river
                {
                    float g = n3(float3(p * 0.05, 2));
                    float2 u = p * 0.09 + g * 1.4, cell = floor(u), f = frac(u);
                    float id = h1(cell), e = min(min(f.x, 1 - f.x), min(f.y, 1 - f.y));
                    c = lerp(a * 0.8, lerp(a, b, 0.75), id);
                    c *= 0.9 + 0.2 * step(0.5, frac((id > 0.5 ? u.x : u.y) * 6)) * step(0.3, id);
                    c = lerp(a * 0.55, c, smoothstep(0.03, 0.07, e));
                    float r = abs(p.x + sin(p.y * 0.085) * 7) - 3;
                    c = lerp(float3(0.12, 0.42, 0.44), c, smoothstep(0, 0.5, r));
                    c = lerp(c, b * 0.95, (1 - smoothstep(0, 0.35, abs(r))) * 0.7);
                }
                else if (kind == 3) // inside of a hollow tree
                {
                    float r = length(p), g = n3(float3(atan2(p.y, p.x) * 9, r * 0.12, 1)) * 0.6 + n3(float3(p * 0.25, 4)) * 0.4;
                    c = lerp(a * 0.7, b, smoothstep(0.1, 0.7, g) * 0.55);
                    c *= 0.86 + 0.18 * smoothstep(-0.1, 0.1, sin(r * 0.75 + g * 7));
                }
                else if (kind == 4) // dunes
                {
                    float w = n3(float3(p * 0.05, 1)) * 9, l = p.y * 0.28 + p.x * 0.06 + w, f = frac(l * 0.35);
                    c = lerp(a, b, smoothstep(0, 0.75, f));
                    c = lerp(c, a * 0.82, smoothstep(0.86, 0.9, f));
                    c *= 0.96 + 0.08 * step(0.5, frac(l * 3 + n3(float3(p * 0.4, 2))));
                }
                else if (kind == 5) // autumn forest and a river
                {
                    float k = fb(float3(p * 0.12, 1)) + (n3(float3(p * 0.9, 4)) - 0.5) * 0.25;
                    c = lerp(a * 0.7, a, smoothstep(0.36, 0.4, k));
                    c = lerp(c, lerp(a, b, 0.5), smoothstep(0.47, 0.5, k));
                    c = lerp(c, b, smoothstep(0.6, 0.63, k));
                    float r = abs(n3(float3(p * 0.02, 9)) - 0.5);
                    c = lerp(c, float3(0.42, 0.55, 0.66), 1 - smoothstep(0.012, 0.016, r));
                }
                else if (kind == 6) // layers of round clouds, drifting
                {
                    for (int l = 0; l < 4; l++)
                    {
                        float L = l;
                        float2 u = p * (0.085 + 0.02 * L) * 1.5 + L * 7.3 + _Time.y * float2(0.012, 0.004) * (1 + L);
                        u += (n3(float3(u * 2.5, L)) - 0.5) * 0.35;
                        float2 g = floor(u), f = frac(u);
                        float m = -1, sh = 0;
                        for (int j = -1; j < 2; j++)
                            for (int i = -1; i < 2; i++)
                            {
                                float2 o = float2(i, j), id = g + o + L * 31;
                                if (n3(float3((g + o) * 0.45, L * 3)) < 0.36 + 0.05 * L) continue;
                                float2 at = o + 0.5 + 0.35 * (float2(h1(id), h1(id + 5)) * 2 - 1);
                                float r = 0.45 + 0.3 * h1(id + 9), d = r - length(f - at);
                                if (d > m) { m = d; sh = dot(normalize(f - at + 0.001), normalize(float2(-0.2, -1))) * length(f - at) / r; }
                            }
                        float3 k = lerp(a, b, 0.12 + 0.25 * L);
                        k = lerp(k * float3(0.93, 0.91, 0.97), k, smoothstep(-0.9, 0.5, sh)) + 0.05 * smoothstep(0.1, 0.8, sh);
                        c = lerp(c, k, smoothstep(0, 0.02, m));
                    }
                }
                else // still water: deep lake, or bright honey dew
                {
                    float2 s = p * 0.4 + float2(n3(float3(p * 0.5, 8)), n3(float3(p * 0.5, 12))) * 1.5;
                    float l = abs(n3(float3(s * float2(1, 1.7), 2 + _Time.y * 0.05)) - 0.5);
                    bool honey = kind == 8;
                    c = lerp(honey ? float3(0.1, 0.5, 0.52) : float3(0.02, 0.2, 0.25), honey ? float3(0.2, 0.68, 0.64) : float3(0.05, 0.34, 0.38), n3(float3(p * 0.16, 1)));
                    c = lerp(c, honey ? float3(0.75, 0.98, 0.9) : float3(0.3, 0.66, 0.64), (1 - smoothstep(0.01, 0.035, l)) * 0.5);
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
