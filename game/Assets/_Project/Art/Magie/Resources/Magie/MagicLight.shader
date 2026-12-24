// The light of a spell on the ground: it multiplies what is already painted there, so the stones stay stones. Round, or stretched along a line.
// _A.rgb = colour x strength, _B.x = reach (m)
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
            #include "Magic.hlsl"
            half4 frag(MagicOut i) : SV_Target
            {
                float half_ = max(ObjectSize().z * .5 - _B.x, 0); float2 q = float2(max(abs(i.p.x) - half_, 0), i.p.y); float d2 = dot(q, q) / (_B.x * _B.x);
                float f = pow(max(1 - d2, 0), 2) / (1 + 3 * d2); return half4(_A.rgb * f, 0);
            }
            ENDHLSL
        }
    }
}
