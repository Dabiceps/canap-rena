// Look B "toon propre a la Hades / Wakfu": flat colour, 3 hard cel bands (shadow / mid / lit), stylised hard specular,
// optional hard rim light. The character outline is a separate shader (LookB_Outline). Test de style, not final.
Shader "CanapRena/LookTest/B Toon"
{
    Properties
    {
        [MainTexture] _BaseMap ("Flat albedo (joints, cracks, rims only)", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _TeamColor ("Player colour, where the albedo alpha is 1 (white: no effect)", Color) = (1, 1, 1, 1)
        [HideInInspector] _TrimTint ("Tint of the trims, where the albedo alpha is 0.5 (white: no effect)", Color) = (1, 1, 1, 1)
        _ShadowTint ("Cold shadow tint", Color) = (0.50, 0.48, 0.70, 1)
        _Band1 ("Band 1 threshold (shadow / mid)", Range(0, 1)) = 0.15
        _Band2 ("Band 2 threshold (mid / lit)", Range(0, 1)) = 0.5
        _SideTint ("Side faces tint (linear multiplier)", Vector) = (0.72, 0.74, 0.88, 1)
        [HideInInspector] _LookFade ("Marker read by OcclusionFader (dithered fade)", Float) = 1
        _SideDarken ("Side faces darken", Range(0, 1)) = 0.35
        _SpecTint ("Specular colour", Color) = (1, 0.93, 0.78, 1)
        _SpecStrength ("Specular strength", Range(0, 1)) = 0
        _SpecCut ("Specular cut", Range(0.5, 0.99)) = 0.9
        _Gloss ("Specular gloss", Range(4, 128)) = 40
        _RimColor ("Rim light colour", Color) = (1, 0.78, 0.48, 1)
        _RimCut ("Rim cut", Range(0.3, 0.95)) = 0.65
        _RimStrength ("Rim strength", Range(0, 2)) = 0
        [HideInInspector] _HitColor ("Colour of that flash", Color) = (1, 1, 1, 1)
        [HideInInspector] _HitFlash ("White of a blow received (looks only, set by the hero)", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _TeamColor;
            half4 _TrimTint;
            half4 _ShadowTint;
            half4 _SideTint;
            half _LookFade;
            half4 _SpecTint;
            half4 _RimColor;
            half _Band1;
            half _Band2;
            half _SideDarken;
            half _SpecStrength;
            half _SpecCut;
            half _Gloss;
            half _RimCut;
            half _RimStrength;
            half _HitFlash;
            half4 _HitColor;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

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
            Stencil { Ref 64 WriteMask 64 Pass Replace } // what lies on the ground stays under

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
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
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            // Hard step with a screen-space anti-aliased edge.
            half Band(half x, half threshold)
            {
                half w = (half)(fwidth(x) * 0.75) + 0.003h;
                return smoothstep(threshold - w, threshold + w, x);
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                LookFadeClip(input.positionCS.xy, _BaseColor.a);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;
                half team = tex.a * 2.0h - 1.0h;
                albedo *= lerp(half3(1, 1, 1), _TeamColor.rgb, saturate(team)) * lerp(_TrimTint.rgb, half3(1, 1, 1), abs(team));

                half3 N = normalize(input.normalWS);
                half3 V = (half3)GetWorldSpaceNormalizeViewDir(input.positionWS);

                half side = 1.0h - saturate(abs(N.y));
                albedo *= lerp(half3(1, 1, 1), _SideTint.rgb, _SideDarken * side);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half att = mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half x = saturate(dot(N, mainLight.direction)) * att;

                half b1 = Band(x, _Band1);
                half b2 = Band(x, _Band2);
                half3 midLight = lerp(_ShadowTint.rgb, mainLight.color, 0.55h);
                half3 light = lerp(_ShadowTint.rgb, midLight, b1);
                light = lerp(light, mainLight.color, b2);
                light += SampleSH(N) * 0.2h;
                #if defined(_ADDITIONAL_LIGHTS)
                // lanterns and spell lights: two hard steps, like the main light
                uint lightCount = GetAdditionalLightsCount();
                for (uint l = 0; l < lightCount; l++)
                {
                    Light a = GetAdditionalLight(l, input.positionWS);
                    half reach = saturate(a.distanceAttenuation * 6.0h);
                    light += a.color * min(a.distanceAttenuation, 0.12h) * (0.35h + 0.65h * Band(saturate(dot(N, a.direction)) * reach, 0.25h));
                }
                #endif
                half3 color = albedo * light;

                // Stylised specular: one hard highlight, only on the lit band.
                half3 H = normalize(mainLight.direction + V);
                half spec = pow(saturate(dot(N, H)), _Gloss);
                half specMask = Band(spec, _SpecCut) * _SpecStrength * b2;
                color += _SpecTint.rgb * specMask;

                // Hard rim light (liseré de lumière) on the silhouette.
                half rimBase = 1.0h - saturate(dot(N, V));
                half rim = Band(rimBase, _RimCut) * _RimStrength * saturate(b1 + 0.4h);
                color += _RimColor.rgb * rim;
                color = lerp(color, _HitColor.rgb, _HitFlash);
                return half4(color, 1.0h);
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
