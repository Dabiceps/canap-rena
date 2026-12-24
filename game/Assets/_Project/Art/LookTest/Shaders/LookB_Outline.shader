// Look B character outline: inverted hull (back faces pushed out along the normal in clip space, constant width in pixels).
// Applied by LookSwitcher on a child renderer of each character, never on the decor. Test de style, not final.
// _Radial = 1 pushes along the (object-space) position direction: right for the cube placeholders, whose normals are hard.
// Use 0 with real character meshes that have smoothed normals.
Shader "CanapRena/LookTest/B Outline"
{
    Properties
    {
        [MainColor] _OutlineColor ("Outline colour (dark, tinted)", Color) = (0.12, 0.10, 0.16, 1)
        _OutlineWidth ("Width (pixels)", Range(0.5, 8)) = 2.5
        _Radial ("Radial push (primitives)", Range(0, 1)) = 1
        _Behind ("Pushed away from the camera (metres): only the silhouette keeps its line", Range(0, 0.1)) = 0
        [HideInInspector] _LineFlash ("The line goes with the flash of a parry", Range(0, 1)) = 0
        [HideInInspector] _HitColor ("Colour of that flash", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor;
            half _OutlineWidth;
            half _Radial;
            half _Behind;
            half _LineFlash;
            half4 _HitColor;
        CBUFFER_END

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

        Varyings ShellVert(Attributes input)
        {
            Varyings output;
            UNITY_SETUP_INSTANCE_ID(input);
            float3 radialOS = input.positionOS.xyz;
            float3 dirOS = lerp(input.normalOS, radialOS, _Radial);
            dirOS = dirOS * rsqrt(max(dot(dirOS, dirOS), 1e-8));
            float3 dirWS = TransformObjectToWorldDir(dirOS, true);
            float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
            float3 away = unity_OrthoParams.w > 0.5 ? -UNITY_MATRIX_V[2].xyz : normalize(positionWS - _WorldSpaceCameraPos);
            float4 positionCS = TransformWorldToHClip(positionWS + away * _Behind);
            float2 dirCS = mul((float3x3)UNITY_MATRIX_VP, dirWS).xy;
            dirCS = dirCS * rsqrt(max(dot(dirCS, dirCS), 1e-8));
            positionCS.xy += dirCS * (_OutlineWidth * 2.0 / _ScreenParams.xy) * positionCS.w;
            output.positionCS = positionCS;
            return output;
        }
        ENDHLSL

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite On
            Stencil { Ref 64 WriteMask 64 Pass Replace } // what lies on the ground stays under

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShellVert
            #pragma fragment ShellFrag
            #pragma multi_compile_instancing

            half4 ShellFrag(Varyings input) : SV_Target
            {
                return half4(lerp(_OutlineColor.rgb, _HitColor.rgb, _LineFlash), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            Cull Front
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShellVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            half DepthFrag(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }

    Fallback Off
}
