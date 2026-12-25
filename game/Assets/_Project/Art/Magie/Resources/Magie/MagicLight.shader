// The light of a spell on the ground: it multiplies what is already painted there, so the stones stay stones. Round, or stretched along a line.
// _A.rgb = colour x strength, _B.x = reach (m). _B.y > 0 = a front of light running outward: y = where it is (m), z = its depth (m)
Shader "CanapRena/Magic/Light"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend DstColor One Stencil { Ref 64 ReadMask 64 Comp NotEqual } // under the characters
            HLSLPROGRAM
            #pragma vertex GroundVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Magic.hlsl"
            half4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float half_ = max(ObjectSize().z * .5 - _B.x, 0); float2 q = float2(max(abs(i.p.x) - half_, 0), i.p.y); float d2 = dot(q, q) / (_B.x * _B.x);
                float f = pow(max(1 - d2, 0), 2) / (1 + 3 * d2); if (_B.y > 0) { float x = sqrt(dot(q, q)) - _B.y; f = (x > 0 ? smoothstep(_B.z * .75, 0, x) : pow(saturate(1 + x / _B.z), 2)) * saturate((1 - d2) * 1.6); }
                return half4(_A.rgb * f, 0);
            }
            ENDHLSL
        }
    }
}
