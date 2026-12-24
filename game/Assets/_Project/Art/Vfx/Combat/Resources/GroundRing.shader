// A ring lying around the feet of a player. In front of the relief of the ground it lies on, under every character (they mark the stencil, bit 64).
// _Lit = 1: takes the light of the map, like the ground around it.
Shader "CanapRena/Ground Ring"
{
    Properties
    {
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Lit ("Share of the light of the map", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-8" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual
            Stencil { Ref 64 ReadMask 64 Comp NotEqual }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "OnGround.hlsl"

            float4 _StreetSky, _StreetBounce;
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Lit;
            CBUFFER_END

            struct Varyings { float4 pos : SV_POSITION; float3 ws : TEXCOORD0; };

            Varyings vert(float4 pos : POSITION)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(pos.xyz);
                o.pos = OverRelief(o.ws);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 light = 1;
                if (_Lit > 0.001)
                {
                    float3 around = _StreetSky.rgb * 0.8 + _StreetBounce.rgb * 0.2;
                    if (dot(around, 1) < 0.001) around = SampleSH(float3(0, 1, 0));
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                    float3 lit = around + sun.color * (sun.shadowAttenuation * saturate(sun.direction.y));
                    #if defined(_ADDITIONAL_LIGHTS)
                    uint n = GetAdditionalLightsCount();
                    float3 lamps = 0;
                    for (uint l = 0; l < n; l++) { Light p = GetAdditionalLight(l, i.ws); lamps += p.color * p.distanceAttenuation; }
                    lit += 0.45 * lamps / (1 + dot(lamps, 0.22));
                    #endif
                    light = lerp(1, clamp(lit, 0.35, 1.25), _Lit); // never lost in the dark
                }
                return half4(_BaseColor.rgb * light, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
