// A line drawn by MagicStrokes: white heart, violet body, thin dark violet edge that keeps it readable on pale stone. No halo.
// Strength above 2 = a line of black powder lying on the ground (strength - 2): dark, matt, crumbled at its edge.
// Above 4, 6, 8: a stroke of air, of foam, of ink.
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
                if (i.info.w > 3.5)
                {   // the other families: 4 = air, 6 = foam, 8 = ink (strength - that number)
                    float n = bruit(i.ws.xz * 5) + .5 * bruit(i.ws.xz * 13 + 3), a = i.info.w - 4; int kind = a > 3.5 ? 2 : a > 1.5 ? 1 : 0; a -= kind * 2;
                    if (kind == 0) { Over(s, float3(.16, .17, .22), smoothstep(1, .55, d) * .42); Over(s, float3(.86, .96, .92), smoothstep(.62 + m, .40 - m, d) * .85); }
                    else if (kind == 1) { float F = 1 - d + .45 * n - .18; Over(s, float3(.03, .24, .20), smoothstep(-.12, .12, F) * .50); Over(s, float3(.80, .98, .93), smoothstep(.22, .22 + max(m, .12), F) * .90); }
                    else { float F = 1 - d + .30 * n - .12; Over(s, float3(.040, .020, .095), smoothstep(0, max(m, .12), F) * .90); Over(s, float3(.46, .27, .92), smoothstep(.16, .04, abs(F - .16)) * smoothstep(0, .08, F) * .60); }
                    return s * a;
                }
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
