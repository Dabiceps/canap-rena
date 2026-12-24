// A line drawn by MagicStrokes: white heart, violet body, thin dark violet edge that keeps it readable on pale stone. No halo.
// Strength above 2 = a line of black powder lying on the ground (strength - 2): dark, matt, crumbled at its edge.
// info: x / y = side (-1..1), z = half width in metres, w = strength
Shader "CanapRena/Magic/Stroke"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Magic.hlsl"
            struct In { float3 pos : POSITION; float4 info : TEXCOORD0; };
            struct Out { float4 pos : SV_POSITION; float4 info : TEXCOORD0; float3 ws : TEXCOORD1; };
            Out vert(In v) { Out o; o.pos = Closer(v.pos, .10); o.info = v.info; o.ws = v.pos; return o; }
            float4 frag(Out i) : SV_Target
            {
                float d = abs(i.info.x / max(i.info.y, 1e-5)), m = max(fwidth(d), .03); float4 s = 0;
                if (i.info.w > 1.5)
                {
                    float n = bruit(i.ws.xz * 9) + .5 * bruit(i.ws.xz * 21 + 7), F = 1 - d + .30 * n - .16;
                    Over(s, float3(.022, .015, .022), smoothstep(0, max(m, .10), F) * .92);
                    Over(s, float3(.075, .055, .065), smoothstep(.45, .62, F + .22 * n) * .55); // the ridge of the heap takes the light
                    return s * (i.info.w - 2);
                }
                Over(s, float3(.10, .03, .34), (1 - smoothstep(1 - max(m, .16), 1, d)) * .55);
                Over(s, float3(.46, .17, 1.0), 1 - smoothstep(.76 - m * .5, .76 + m * .5, d));
                Over(s, float3(1.30, 1.18, 1.5), 1 - smoothstep(.44 - m * .5, .44 + m * .5, d));
                return s * i.info.w;
            }
            ENDHLSL
        }
    }
}
