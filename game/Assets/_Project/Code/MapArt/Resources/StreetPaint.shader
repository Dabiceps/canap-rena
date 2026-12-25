// Ground, walls and scenery of the drawn maps (look C: painted in world coordinates, no texture). Port of mat() and relief() of docs/art/map/src/monde.js.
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
        #include "StreetCommon.hlsl"

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On
            Stencil { Ref 0 WriteMask 64 Pass Replace } // hides a character: takes its mark away

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _StreetSide[16], _StreetTop[16], _StreetEdge[16], _StreetParam[16];
            float4 _StreetSky, _StreetBounce, _StreetSize, _StreetLevels, _StreetFar;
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
                if (kind == 4) // strata
                {
                    float y = p.y * 3.2 + n3(p * 0.8) * 1.6, b = n3(float3(p.x * 0.35, y, p.z * 0.35));
                    return (0.8 + 0.42 * smoothstep(0.3, 0.7, b)) * (0.94 + 0.12 * step(0.5, frac(y * 0.5)));
                }
                if (kind == 5) // grass
                {
                    float a = n3(p * float3(1.1, 0.2, 1.1)), b = n3(float3(p.x * 7 + n3(p * 2) * 3, p.y * 2, p.z * 3));
                    return (0.84 + 0.3 * smoothstep(0.3, 0.7, a)) * (0.9 + 0.22 * step(0.58, b));
                }
                if (kind == 6) // honeycomb
                {
                    u /= 0.62;
                    const float2 R = float2(1, 1.732);
                    float2 A = u - R * floor(u / R) - R * 0.5, B = (u - R * 0.5) - R * floor((u - R * 0.5) / R) - R * 0.5;
                    float2 g = dot(A, A) < dot(B, B) ? A : B, id = u - g, q = abs(g);
                    float e = 0.5 - max(dot(q, normalize(R)), q.x);
                    return (0.88 + 0.22 * h1(floor(id * 3 + 0.5))) * lerp(0.72, 1, smoothstep(0.03, 0.1, e));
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

                // height rule (ground and walls only: ids 1 to 5)
                if (_Far < 0.5 && id <= 5)
                {
                    float level = saturate((p.y - _StreetLevels.x) / (_StreetLevels.y - _StreetLevels.x));
                    if (up)
                    {
                        c *= lerp(1, lerp(float3(0.70, 0.69, 0.80), float3(1.16, 1.12, 1.04), level), _StreetLevels.z);
                        float2 P = p.xz + (float2(n3(p * 2.2), n3(p * 2.2 + 9)) - 0.5) * 0.22;
                        float here = Height(p.xz - n.xz * 0.3);
                        if (abs(here - p.y) < 0.5)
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
                        else if (here > p.y) c *= 1 - 0.36; // ground of a cell taken by a bell or a crate: the shade goes on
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
                float3 color = param.y > 0.5 ? c * param.y : c * light + c * param.y; // windows: their own light only
                // deep walls and the far city sink into the night
                float sink = _Far > 0.5 ? saturate(_StreetFar.x + _StreetFar.y * saturate(length(p.xz - _StreetSize.xy * 0.5) * _StreetFar.z)) : Sunk(p.y, i.positionWS.y);
                color = lerp(color, _StreetNight.rgb, sink);
                return half4(AlarmGlow(color, p, up), 1);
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
            #pragma multi_compile_instancing // the stones of the spells borrow this pass
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;

            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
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
