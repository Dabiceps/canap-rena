// Look A "peint a la Arcane": painted albedo (light partly baked in the texture), soft cel ramp, cold violet shadow, no outline.
// Test de style (docs/art/BIBLE_DA.md section 7), not a final shader. URP forward, SRP Batcher compatible.
Shader "CanapRena/LookTest/A Painted"
{
    Properties
    {
        [MainTexture] _BaseMap ("Painted albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _ShadowTint ("Cold shadow tint", Color) = (0.62, 0.58, 0.80, 1)
        _CelCenter ("Cel centre", Range(0, 1)) = 0.42
        _CelSoft ("Cel softness", Range(0.01, 0.5)) = 0.22
        _SideTint ("Side faces tint (linear multiplier)", Vector) = (0.70, 0.72, 0.86, 1)
        [HideInInspector] _LookFade ("Marker read by OcclusionFader (dithered fade)", Float) = 1
        _SideDarken ("Side faces darken", Range(0, 1)) = 0.3
        _RimColor ("Rim light colour", Color) = (1, 0.78, 0.48, 1)
        _RimPower ("Rim power", Range(0.5, 8)) = 3
        _RimStrength ("Rim strength", Range(0, 2)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _ShadowTint;
            half4 _SideTint;
            half _LookFade;
            half4 _RimColor;
            half _CelCenter;
            half _CelSoft;
            half _SideDarken;
            half _RimPower;
            half _RimStrength;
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
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                LookFadeClip(input.positionCS.xy, _BaseColor.a);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;

                half3 N = normalize(input.normalWS);
                half3 V = (half3)GetWorldSpaceNormalizeViewDir(input.positionWS);

                // Side faces (walls of the blocks) a bit darker and colder than tops: keeps the floor readable from the iso camera.
                half side = 1.0h - saturate(abs(N.y));
                albedo *= lerp(half3(1, 1, 1), _SideTint.rgb, _SideDarken * side);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half halfLambert = dot(N, mainLight.direction) * 0.5h + 0.5h;
                half lit = halfLambert * mainLight.distanceAttenuation * mainLight.shadowAttenuation;
                half ramp = smoothstep(_CelCenter - _CelSoft, _CelCenter + _CelSoft, lit);

                half3 ambient = SampleSH(N);
                half3 light = lerp(_ShadowTint.rgb, mainLight.color, ramp) + ambient * 0.3h;
                half3 color = albedo * light;

                half rim = pow(1.0h - saturate(dot(N, V)), _RimPower) * _RimStrength * saturate(ramp + 0.35h);
                color += _RimColor.rgb * rim;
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
