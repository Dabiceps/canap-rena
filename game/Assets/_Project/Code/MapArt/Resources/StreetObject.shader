// Manufactured objects of the street (crates, bells, lanterns): one flat colour per part, three sharp tones of shade, thin dark outline.
// No painted texture, no noise, no highlight: the ground is painted, the objects are made (docs/art/map/src/objets.js).
// uv0 = linear colour, w = 1 for paper and glass (own light only). uv1 = normal of the welded part, for the outline; zero = no outline.
Shader "CanapRena/Street Object"
{
    Properties
    {
        _Window ("Opens in front of hidden players", Float) = 0
        _Alarm ("About to fall (0-1)", Float) = 0
        _Far ("Unused here, same block as Street Paint", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "StreetCommon.hlsl"
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : TEXCOORD0; float3 shell : TEXCOORD1; };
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

            #define LANTERN_SHARE 0.45 // more, and the wood turns to the yellow of a player or the orange of a spell

            float4 _StreetSky, _StreetBounce;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 gridPos : TEXCOORD2;
                float4 color : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.gridPos = v.positionOS.xyz;
                o.color = v.color;
                return o;
            }

            float Tone(float d) { return d > 0.3333 ? 1 : d > -0.3333 ? 0.745 : 0.412; }

            half4 frag(Varyings i) : SV_Target
            {
                OpenWindow(i.positionWS, i.positionCS.xy);
                float3 N = normalize(i.normalWS), c = i.color.rgb;
                Light moon = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 light = lerp(_StreetBounce.rgb, _StreetSky.rgb, N.y * 0.5 + 0.5);
                light += moon.color * (Tone(dot(N, moon.direction)) * moon.shadowAttenuation * 0.8);
                float3 warm = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint l = 0; l < count; l++)
                {
                    Light a = GetAdditionalLight(l, i.positionWS);
                    warm += a.color * (a.distanceAttenuation * Tone(dot(N, a.direction)));
                }
                #endif
                light += LANTERN_SHARE * warm / (1 + dot(warm, 0.22));
                float3 color = lerp(c * light, c, i.color.w);
                color = lerp(color, _StreetNight.rgb, Sunk(i.gridPos.y, i.positionWS.y));
                return half4(AlarmGlow(color, i.gridPos, N.y > 0.62), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            #define WIDTH 1.7 // pixels on a 1080 line screen, at any distance

            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float gridY : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.gridY = v.positionOS.y;
                if (dot(v.shell, v.shell) < 0.01) { o.positionCS = float4(0, 0, 0, 1); return o; } // no outline: folded into a point
                float2 d = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(v.shell)).xy * _ScreenParams.xy;
                d *= rsqrt(max(dot(d, d), 1e-8));
                o.positionCS.xy += d * (WIDTH * _ScreenParams.y / 1080 * 2 / _ScreenParams.xy) * o.positionCS.w;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                OpenWindow(i.positionWS, i.positionCS.xy);
                return half4(lerp(float3(0.0130, 0.0086, 0.0296), _StreetNight.rgb, Sunk(i.gridY, i.positionWS.y)), 1); // #1E1730
            }
            ENDHLSL
        }

        UsePass "CanapRena/Street Paint/SHADOWCASTER"
        UsePass "CanapRena/Street Paint/DEPTHONLY"
    }
    Fallback Off
}
