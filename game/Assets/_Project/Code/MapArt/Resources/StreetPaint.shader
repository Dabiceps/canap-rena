// Decor of the lantern street (look C: painted in world coordinates, no texture). Port of mat() and relief() of docs/art/map/src/monde.js.
// Height rule: higher = lighter, light rim along a drop, shade at the foot of a wall, all read from the height map of the grid (_StreetHeight).
// The paint follows the OBJECT position (= grid coordinates): a zone that slides away keeps its paint.
// _Window = 1: opened in front of a hidden player (_StreetHeads: torso position, w = how open). _Alarm: the zone is about to fall.
Shader "CanapRena/Street Paint"
{
    Properties
    {
        _Window ("Opens in front of hidden players", Float) = 0
        _Alarm ("About to fall (0-1)", Float) = 0
        _Far ("Backdrop: no height rule, fades into the night", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float _Window;
            float _Alarm;
            float _Far;
        CBUFFER_END

        float4 _StreetHeads[4];

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };

        // Dithered hole around the line camera -> hidden player (radius 1.9 m), only in front of the player.
        void OpenWindow(float3 positionWS, float2 pixel)
        {
            if (_Window < 0.5) return;
            float open = 0;
            for (int i = 0; i < 4; i++)
            {
                float w = _StreetHeads[i].w;
                if (w <= 0.001) continue;
                float3 to = _StreetHeads[i].xyz - _WorldSpaceCameraPos;
                float len = length(to);
                float3 dir = to / len, p = positionWS - _WorldSpaceCameraPos;
                float along = dot(p, dir);
                float away = length(p - dir * along);
                open = max(open, w * smoothstep(1.95, 1.35, away) * step(along, len - 0.35));
            }
            if (open <= 0) return;
            float ign = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
            clip(1 - open * 0.93 - ign);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _StreetSide[16], _StreetTop[16], _StreetEdge[16], _StreetParam[16];
            float4 _StreetSky, _StreetBounce, _StreetNight, _StreetAlarmColor, _StreetSize, _StreetLevels;
            TEXTURE3D(_StreetNoise); SAMPLER(sampler_StreetNoise);
            TEXTURE2D(_StreetHeight);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 gridPos : TEXCOORD2;
                float3 gridNormal : TEXCOORD3;
                nointerpolation float paint : TEXCOORD4;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.gridPos = v.positionOS.xyz;
                o.gridNormal = v.normalOS;
                o.paint = v.uv.x;
                return o;
            }

            float n3(float3 p)
            {
                float3 i = floor(p), f = p - i;
                f = f * f * (3 - 2 * f);
                return SAMPLE_TEXTURE3D_LOD(_StreetNoise, sampler_StreetNoise, (i + f + 0.5) / 32, 0).r;
            }
            float h1(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float2 h2(float2 p) { return float2(h1(p + 3.7), h1(p + 71.3)); }

            float Height(float2 p)
            {
                int2 c = (int2)floor(p);
                if (any(c < 0) || any(c >= (int2)_StreetSize.xy)) return -99;
                return _StreetHeight.Load(int3(c, 0)).r;
            }

            // Light of one pattern (multiplier around 1).
            float Pattern(int kind, float3 p, float3 n)
            {
                float2 u = abs(n.y) > 0.6 ? p.xz : (abs(n.x) > abs(n.z) ? p.zy : p.xy);
                if (kind == 1) // bricks, tiles
                {
                    u += (n3(p * 2) - 0.5) * 0.07;
                    float r = floor(u.y / 0.34);
                    u.x += r * 0.37 + h1(float2(r, 1)) * 0.4;
                    float2 c = float2(u.x / 0.72, u.y / 0.34), f = frac(c);
                    float e = min(min(f.x, 1 - f.x) * 0.72, min(f.y, 1 - f.y) * 0.34);
                    return (0.84 + 0.3 * h1(floor(c))) * lerp(0.68, 1, smoothstep(0.012, 0.04, e));
                }
                if (kind == 2) // flagstones
                {
                    float2 q = p.xz * 0.82 + (n3(p * 1.3) - 0.5) * 0.3, g = floor(q), f = frac(q);
                    float a = 9, b = 9, id = 0;
                    for (int j = -1; j < 2; j++)
                        for (int i = -1; i < 2; i++)
                        {
                            float2 o = float2(i, j), d = o + 0.5 + 0.42 * (h2(g + o) * 2 - 1) - f;
                            float l = dot(d, d);
                            if (l < a) { b = a; a = l; id = h1(g + o + 9); } else if (l < b) b = l;
                        }
                    return (0.9 + 0.18 * id) * lerp(0.74, 1, smoothstep(0.03, 0.09, sqrt(b) - sqrt(a)));
                }
                if (kind == 3) // planks
                {
                    float r = floor(u.y / 0.3), f = frac(u.y / 0.3);
                    return (0.84 + 0.28 * h1(float2(r, floor(u.x / 1.7 + h1(float2(r, 2)))))) * lerp(0.66, 1, smoothstep(0.03, 0.1, min(f, 1 - f)));
                }
                return 1;
            }

            half4 frag(Varyings i) : SV_Target
            {
                OpenWindow(i.positionWS, i.positionCS.xy);
                int id = (int)(i.paint + 0.5);
                float3 p = i.gridPos, n = normalize(i.gridNormal);
                bool up = n.y > 0.62;
                float4 base = up ? _StreetTop[id] : _StreetSide[id], edge = _StreetEdge[id], param = _StreetParam[id];

                // brushed paint
                float b3 = n3(p * 0.4 + 3);
                float b1 = n3(p * float3(3, 7, 3) + n3(p * 1.7) * 2), b2 = n3(p.zyx * float3(7.8, 18.2, 7.8) + 7);
                float k = 1 + (smoothstep(0.3, 0.7, b1) * 0.5 + smoothstep(0.35, 0.65, b2) * 0.25 + b3 * 0.6 - 0.68) * param.x;
                k *= Pattern((int)(base.w + 0.5), p, n);
                float3 c = base.rgb * k * lerp(1, float3(1.07, 0.98, 0.88), smoothstep(0.45, 0.7, b3) * 0.5);
                float3 an = abs(n);
                float worn = smoothstep(0.1, 0.28, 1 - max(an.x, max(an.y, an.z))) * step(0.35, n3(p * 4) * 0.6 + 0.35) * step(-0.2, n.y);
                c = lerp(c, edge.rgb, worn * edge.w);

                // height rule (street and walls only: ids 1 to 5)
                if (_Far < 0.5 && id <= 5)
                {
                    float level = saturate((p.y - _StreetLevels.x) / (_StreetLevels.y - _StreetLevels.x));
                    if (up)
                    {
                        c *= lerp(1, lerp(float3(0.70, 0.69, 0.80), float3(1.16, 1.12, 1.04), level), _StreetLevels.z);
                        float2 P = p.xz + (float2(n3(p * 2.2), n3(p * 2.2 + 9)) - 0.5) * 0.22;
                        if (abs(Height(p.xz - n.xz * 0.3) - p.y) < 0.5)
                        {
                            float ao = 0, lip = 0;
                            for (int a = 0; a < 8; a++)
                            {
                                float2 o;
                                sincos(a * 0.7853982, o.y, o.x);
                                ao += step(p.y + 0.6, Height(P + o * 0.32)) * 0.6 + step(p.y + 0.6, Height(P + o * 0.75)) * 0.4;
                                lip = max(lip, step(Height(P + o * 0.22), p.y - 0.6));
                            }
                            c *= 1 - 0.36 * min(ao / 3.2, 1);
                            c = lerp(c, c * 1.25 + float3(0.16, 0.15, 0.12), lip * 0.85);
                        }
                    }
                    else if (n.y < 0.45)
                    {
                        float foot = Height(p.xz + normalize(n.xz + 1e-4) * 0.7);
                        c *= lerp(1, float3(0.62, 0.62, 0.74), _StreetLevels.z);
                        if (foot > -50) c *= lerp(0.68, 1, smoothstep(0, 1.1, p.y - foot));
                    }
                }

                // light: cold moon, high ambient so the shade stays readable, warm lanterns
                float3 N = normalize(i.normalWS);
                Light moon = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 light = lerp(_StreetBounce.rgb, _StreetSky.rgb, N.y * 0.5 + 0.5);
                light += moon.color * (saturate(dot(N, moon.direction)) * moon.shadowAttenuation);
                float3 warm = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint l = 0; l < count; l++)
                {
                    Light a = GetAdditionalLight(l, i.positionWS);
                    warm += a.color * (a.distanceAttenuation * saturate(dot(N, a.direction) * 0.8 + 0.2));
                }
                #endif
                light += warm / (1 + dot(warm, 0.22)); // soft shoulder: no burnt disc under a lantern
                float3 color = param.y > 0.5 ? c * param.y : c * light + c * param.y; // lanterns and windows: their own light only
                if (id == 15) // bronze: one hard painted highlight
                {
                    float3 V = normalize(_WorldSpaceCameraPos - i.positionWS), H = normalize(moon.direction + V);
                    color += float3(0.55, 0.75, 0.62) * smoothstep(0.55, 0.62, pow(saturate(dot(N, H)), 28)) * 0.7;
                    color += float3(0.45, 0.62, 0.6) * smoothstep(0.62, 0.7, 1 - saturate(dot(N, V))) * 0.35;
                }
                // deep walls and the far city sink into the night
                float sink = _Far > 0.5 ? 0.3 + 0.45 * saturate(length(p.xz - _StreetSize.xy * 0.5) / 70) : max(saturate(-p.y / 8) * 0.85, saturate((-6 - i.positionWS.y) / 10)); // a fallen zone dives into it
                color = lerp(color, _StreetNight.rgb, sink);
                if (_Alarm > 0.001)
                {
                    float pulse = 0.6 + 0.4 * sin(_Time.y * 14);
                    float bands = smoothstep(0.35, 0.5, abs(frac((p.x + p.z) * 0.45 - _Time.y * 0.7) - 0.5) * 2 - 0.1);
                    color = lerp(color, color * 0.55 + _StreetAlarmColor.rgb * (0.28 + 0.5 * bands * (up ? 1 : 0.4)), _Alarm * pulse);
                }
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS), _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct DepthVaryings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            DepthVaryings DepthVert(Attributes v)
            {
                DepthVaryings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            half DepthFrag(DepthVaryings i) : SV_Target
            {
                OpenWindow(i.positionWS, i.positionCS.xy);
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
