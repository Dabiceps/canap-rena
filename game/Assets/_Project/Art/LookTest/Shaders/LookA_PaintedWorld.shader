// Look A "peint" for the decor, continuous version (looks C): the paint is projected in WORLD space (triplanar by normal,
// only the dominant axis is sampled on axis-aligned cubes), never in block UV: no seam every 1 m. On top of it:
// low-frequency macro variation (several metres), moss on top faces, dirt at the foot of side faces, patchy edge wear
// (walls and covers only), slab joints on a 1.37 m grid that is rotated and offset (independent of the 1 m block grid).
// Gameplay marks (cracks, warm rim of destructibles, light rim of fall edges) stay in block UV on purpose (_MarksMap).
// Texture samples per pixel: paint 1 (3 on ramps) + macro 1 + marks 1 (destructible / pillar / fall edge only) = 2 typical, 3 max on blocks, 5 on a marked ramp.
// Light pass (look C): _EdgeGlow = light rim on the block-UV edges (ramps, fall edges), added AFTER the lighting so it stays
// visible in shadow (no key light dependency); _BounceMark = pale cool chevrons + pale cool top on bouncing walls. Pure
// arithmetic (0 extra texture sample), both 0 (off) by default: every other material renders as before.
// Test de style (docs/art/BIBLE_DA.md section 7), not a final shader. URP forward, SRP Batcher compatible.
Shader "CanapRena/LookTest/A Painted World"
{
    Properties
    {
        [NoScaleOffset] _PaintMap ("Paint noise (R strokes, G tint, B blobs, A grain; tileable, linear)", 2D) = "gray" {}
        [NoScaleOffset] _MarksMap ("Gameplay marks (premultiplied RGBA, block UV)", 2D) = "black" {}
        [MainColor] _BaseColor ("Tint (a = dithered fade, written by OcclusionFader)", Color) = (1, 1, 1, 1)
        [HideInInspector] _LookFade ("Marker read by OcclusionFader (dithered fade)", Float) = 1
        _KitColor ("Kit colour", Color) = (0.73, 0.65, 0.54, 1)
        _KitAlt ("Kit alternate tone", Color) = (0.78, 0.70, 0.59, 1)
        _JointColor ("Joint colour", Color) = (0.44, 0.38, 0.33, 1)
        _MossColor ("Moss colour", Color) = (0.43, 0.50, 0.35, 1)
        _DirtColor ("Dirt colour", Color) = (0.29, 0.25, 0.21, 1)
        _ShadowTint ("Cold shadow tint", Color) = (0.62, 0.58, 0.80, 1)
        _SideTint ("Side faces tint (linear multiplier)", Vector) = (0.70, 0.72, 0.86, 1)
        _CelCenter ("Cel centre", Range(0, 1)) = 0.42
        _CelSoft ("Cel softness", Range(0.01, 0.5)) = 0.22
        _SideDarken ("Side faces darken", Range(0, 1)) = 0.3
        _PaintScale ("Paint scale (tiles per metre)", Float) = 0.2
        _MacroScale ("Macro scale (tiles per metre)", Float) = 0.04
        _PaintAngle ("Paint angle on top faces (rad)", Float) = 0.35
        _StrokeAmp ("Brush stroke amplitude", Range(0, 0.4)) = 0.08
        _Variation ("Tint patches", Range(0, 1)) = 0.5
        _MacroValue ("Macro value variation", Range(0, 0.4)) = 0.08
        _MacroHue ("Macro tone variation", Range(0, 1)) = 0.6
        _JointScale ("Joint scale (1 / slab size in m)", Float) = 0.73
        _JointWidth ("Joint width (slab units)", Float) = 0.012
        _JointStrength ("Joint strength", Range(0, 1)) = 0.3
        _JointAngle ("Joint grid angle (rad)", Float) = 0.29
        _JointOffset ("Joint grid offset", Vector) = (0.31, 0.17, 0, 0)
        _SlabVar ("Per slab value variation", Range(0, 0.3)) = 0.05
        _Moss ("Moss on top faces", Range(0, 1)) = 0.3
        _Dirt ("Dirt at the foot of side faces", Range(0, 1)) = 0
        _DirtHeight ("Dirt height (m)", Float) = 1.2
        _GroundY ("Ground level (m)", Float) = 0
        _EdgeWear ("Edge wear (block UV, patchy)", Range(0, 1)) = 0
        _UseMarks ("Use the gameplay marks map", Range(0, 1)) = 0
        _EdgeGlow ("Light rim on block-UV edges (independent of the key light)", Range(0, 1)) = 0
        _EdgeWidth ("Light rim width (block UV)", Range(0.01, 0.2)) = 0.07
        _EdgeColor ("Light rim colour", Color) = (0.96, 0.90, 0.76, 1)
        _EdgeTopOnly ("Light rim on top faces only (1) or every face (0)", Range(0, 1)) = 0
        _BounceMark ("Bouncing wall sign (chevrons)", Range(0, 1)) = 0
        _BounceColor ("Bouncing wall sign colour", Color) = (0.74, 0.78, 0.86, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _KitColor;
            half4 _KitAlt;
            half4 _JointColor;
            half4 _MossColor;
            half4 _DirtColor;
            half4 _ShadowTint;
            half4 _SideTint;
            float4 _JointOffset;
            half _LookFade;
            half _CelCenter;
            half _CelSoft;
            half _SideDarken;
            float _PaintScale;
            float _MacroScale;
            float _PaintAngle;
            half _StrokeAmp;
            half _Variation;
            half _MacroValue;
            half _MacroHue;
            float _JointScale;
            float _JointWidth;
            half _JointStrength;
            float _JointAngle;
            half _SlabVar;
            half _Moss;
            half _Dirt;
            float _DirtHeight;
            float _GroundY;
            half _EdgeWear;
            half _UseMarks;
            half _EdgeGlow;
            half _EdgeWidth;
            half4 _EdgeColor;
            half _EdgeTopOnly;
            half _BounceMark;
            half4 _BounceColor;
        CBUFFER_END

        TEXTURE2D(_PaintMap);
        SAMPLER(sampler_PaintMap);
        TEXTURE2D(_MarksMap);
        SAMPLER(sampler_MarksMap);

        // Dithered transparency (no transparent pass): OcclusionFader writes the fade into _BaseColor.a.
        void LookFadeClip(float2 pixel, half alpha)
        {
            if (alpha < 0.999h)
            {
                float ign = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
                clip(alpha - ign);
            }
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = (half3)TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            float2 Rot2(float2 p, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            // Slab joints on a brick-staggered grid (cell = 1 slab). Returns the joint mask, slab = random value per slab.
            half JointMask(float2 p, float width, float wobble, out half slab)
            {
                float2 q = p;
                q.x += 0.5 * floor(q.y);
                float2 cell = floor(q);
                float2 f = frac(q);
                float d = min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y)) + wobble;
                slab = (half)frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
                return (half)(1.0 - smoothstep(width - 0.004, width, d));
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                float3 P = input.positionWS;
                half3 N = normalize(input.normalWS);

                // Triplanar weights: sharp, so a cube face samples one axis only.
                float3 w = pow(abs((float3)N), 6.0);
                w /= max(w.x + w.y + w.z, 1e-4);
                w *= step(0.03, w);
                w /= max(w.x + w.y + w.z, 1e-4);

                // Derivatives first (uniform flow), samples afterwards (branches on the weights).
                float2 uvT = Rot2(P.xz, _PaintAngle) * _PaintScale;
                float2 uvX = float2(P.z, P.y) * _PaintScale + float2(0.37, 0.11);
                float2 uvZ = float2(P.x, P.y) * _PaintScale + float2(0.71, 0.53);
                float2 dTx = ddx(uvT), dTy = ddy(uvT);
                float2 dXx = ddx(uvX), dXy = ddy(uvX);
                float2 dZx = ddx(uvZ), dZy = ddy(uvZ);
                float2 dUx = ddx(input.uv), dUy = ddy(input.uv);
                LookFadeClip(input.positionCS.xy, _BaseColor.a); // after the derivatives: the quad stays complete on every API

                half4 paint = half4(0, 0, 0, 0);
                if (w.y > 0.0) paint += (half4)SAMPLE_TEXTURE2D_GRAD(_PaintMap, sampler_PaintMap, uvT, dTx, dTy) * (half)w.y;
                if (w.x > 0.0) paint += (half4)SAMPLE_TEXTURE2D_GRAD(_PaintMap, sampler_PaintMap, uvX, dXx, dXy) * (half)w.x;
                if (w.z > 0.0) paint += (half4)SAMPLE_TEXTURE2D_GRAD(_PaintMap, sampler_PaintMap, uvZ, dZx, dZy) * (half)w.z;

                // Macro variation: one low-frequency sample (oblique projection, continuous on every face).
                float2 uvM = float2(P.x + 0.5 * P.y, P.z + 0.5 * P.y) * _MacroScale;
                half4 macro = (half4)SAMPLE_TEXTURE2D(_PaintMap, sampler_PaintMap, uvM);

                // Base tone: patches + macro hue/value + brush strokes + a little baked warm / cold light.
                half3 c = _KitColor.rgb;
                half patches = saturate((paint.g - 0.35h) * 1.6h) * _Variation;
                half macroTone = saturate((macro.g - 0.30h) * 2.0h) * _MacroHue;
                c = lerp(c, _KitAlt.rgb, saturate(patches * 0.7h + macroTone));
                c *= 1.0h + (macro.b - 0.5h) * 2.0h * _MacroValue;
                half shift = (paint.r - 0.5h) * _StrokeAmp + (paint.a - 0.5h) * _StrokeAmp * 0.45h;
                c *= half3(1.0h + shift * 1.05h, 1.0h + shift, 1.0h + shift * 0.9h);
                half bake = saturate(0.5h + (macro.b - 0.5h) * 1.4h);
                c *= lerp(half3(0.92h, 0.91h, 0.98h), half3(1.05h, 1.03h, 0.96h), bake);

                // Slab joints, independent of the 1 m grid (1.37 m, rotated, offset). Side faces: courses.
                if (_JointStrength > 0.001h)
                {
                    half slabT, slabS;
                    float wob = (paint.a - 0.5) * 0.012;
                    float2 pT = Rot2(P.xz, _JointAngle) * _JointScale + _JointOffset.xy;
                    float hs = (w.x > w.z) ? P.z : P.x;
                    float2 pS = float2(hs * _JointScale, P.y * _JointScale * 1.65) + _JointOffset.xy;
                    half jT = JointMask(pT, _JointWidth, wob, slabT);
                    half jS = JointMask(pS, _JointWidth, wob, slabS);
                    half joint = lerp(jS, jT, (half)w.y);
                    half slab = lerp(slabS, slabT, (half)w.y);
                    c *= 1.0h + (slab - 0.5h) * 2.0h * _SlabVar;
                    c = lerp(c, _JointColor.rgb, joint * _JointStrength);
                }

                // Patchy edge wear (block UV: walls and covers only, broken up by the world noise).
                if (_EdgeWear > 0.001h)
                {
                    half dEdge = min(min(input.uv.x, 1.0h - input.uv.x), min(input.uv.y, 1.0h - input.uv.y));
                    half wobble = (paint.a - 0.5h) * 0.05h;
                    half patchy = smoothstep(0.40h, 0.65h, paint.b + (macro.b - 0.5h) * 0.4h);
                    half wear = (1.0h - smoothstep(0.0h, 0.08h, dEdge + wobble)) * patchy * _EdgeWear;
                    c = lerp(c, lerp(c, half3(1.0h, 0.93h, 0.75h), 0.30h), wear * 0.75h);
                }

                // Moss on top faces (macro patches), dirt at the foot of side faces (by world height).
                half topness = smoothstep(0.55h, 0.95h, N.y);
                half mossN = paint.b * 0.55h + macro.b * 0.45h + (paint.r - 0.5h) * 0.15h;
                half moss = smoothstep(0.52h, 0.72h, mossN) * topness * _Moss;
                c = lerp(c, _MossColor.rgb, moss * 0.8h);

                half sideness = 1.0h - smoothstep(0.3h, 0.8h, abs(N.y));
                half foot = 1.0h - saturate((half)((P.y - _GroundY) / max(_DirtHeight, 0.01)));
                half dirt = saturate(sideness * foot * (0.55h + paint.b * 0.9h) * _Dirt);
                c = lerp(c, _DirtColor.rgb, dirt * 0.7h);

                half3 albedo = c * _BaseColor.rgb;

                // Side faces a bit darker and colder than tops (readability from the iso camera).
                half side = 1.0h - saturate(abs(N.y));
                albedo *= lerp(half3(1, 1, 1), _SideTint.rgb, _SideDarken * side);

                // Bouncing walls: pale cool stone on top, discreet chevrons on the sides (world space, continuous over the wall).
                if (_BounceMark > 0.001h)
                {
                    float hs2 = (w.x > w.z) ? P.z : P.x;
                    float tc = P.y * 2.2 + abs(frac(hs2 + 0.5) - 0.5) * 1.6;
                    half ft = (half)frac(tc);
                    half chev = smoothstep(0.28h, 0.34h, ft) * (1.0h - smoothstep(0.60h, 0.66h, ft));
                    half bm = saturate(chev * (1.0h - (half)w.y) * 0.8h + (half)w.y * 0.5h) * _BounceMark;
                    albedo = lerp(albedo, _BounceColor.rgb, bm);
                }

                // Gameplay marks in block UV (cracks, warm rim, light rim): a signal, not decor.
                if (_UseMarks > 0.5h)
                {
                    half4 mk = (half4)SAMPLE_TEXTURE2D_GRAD(_MarksMap, sampler_MarksMap, input.uv, dUx, dUy);
                    albedo = albedo * (1.0h - mk.a) + mk.rgb;
                }

                float4 shadowCoord = TransformWorldToShadowCoord(P);
                Light mainLight = GetMainLight(shadowCoord);
                half halfLambert = dot(N, mainLight.direction) * 0.5h + 0.5h;
                half lit = halfLambert * mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half ramp = smoothstep(_CelCenter - _CelSoft, _CelCenter + _CelSoft, lit);

                half3 ambient = SampleSH(N);
                half3 light = lerp(_ShadowTint.rgb, mainLight.color, ramp) + ambient * 0.3h;
                half3 col = albedo * light;

                // Light rim on the block-UV edges (ramps, fall edges): added after the lighting, so shadow does not hide it.
                if (_EdgeGlow > 0.001h)
                {
                    half dE = min(min(input.uv.x, 1.0h - input.uv.x), min(input.uv.y, 1.0h - input.uv.y));
                    half wobE = (paint.a - 0.5h) * 0.02h;
                    half rimM = 1.0h - smoothstep(_EdgeWidth * 0.55h, _EdgeWidth, dE + wobE);
                    half topM = smoothstep(0.45h, 0.65h, N.y);
                    rimM *= lerp(1.0h, topM, _EdgeTopOnly);
                    col = lerp(col, _EdgeColor.rgb, saturate(rimM * _EdgeGlow));
                }
                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                LookFadeClip(input.positionCS.xy, _BaseColor.a);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
