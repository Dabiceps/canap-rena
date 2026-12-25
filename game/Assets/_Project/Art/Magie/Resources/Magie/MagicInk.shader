// The shadow of a spell: a flat figure of soft violet ink, hooded, no legs, no face, its foot running into the ground. The sign of its caster glows on the chest.
// p in metres, y from the ground. _A: time, appearing 0-1, tearing 0-1, strength. _B: sign (0 circle, 1 triangle, 2 square, 3 diamond), lean, scale, seed. _C.x: arm raised by a blow 0-1, y: its side
Shader "CanapRena/Magic/Ink"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex QuadVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 4.5
            #include "Magic.hlsl"
            float Seg(float2 p, float2 a, float2 b, float ra, float rb) { float2 q = p - a, e = b - a; float h = saturate(dot(q, e) / dot(e, e)); return lerp(ra, rb, h) - length(q - e * h); }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float t = _A.x; float2 p = float2(i.p.x, i.p.y + ObjectSize().y * .5 - .12) / _B.z; float m = Pixel(p), low = saturate(1 - p.y / .75);
                p.x += _B.y * p.y * p.y * .22 + .055 * low * sin(p.y * 7 - t * 4 + _B.w) + .02 * sin(t * 2.1 + p.y * 3);
                float n = bruit(float2(p.x * 3.2, p.y * 2.2 - t * .75) + _B.w), n2 = bruit(float2(p.x * 7, p.y * 4.5 - t * 1.3) + _B.w + 20);
                float hood = uni(Seg(p, float2(0, 1.13), float2(0, 1.17), .165, .155), Seg(p, float2(0, 1.20), float2(-.10 * sign(_B.y + .001), 1.40), .12, .012), .10);       // a hood drawn to a point
                float cape = Seg(p, float2(0, .86), float2(0, .30), .235, .33), should = Seg(p, float2(-.17, .90), float2(.17, .90), .125, .125), d = uni(uni(cape, should, .12), hood, .07);
                if (_C.x > 0) d = uni(d, Seg(p, float2(.18 * _C.y, .88), float2((.30 + .34 * _C.x) * _C.y, .90 + .30 * _C.x), .085, .03), .08);
                float tongues = .5 + .5 * sin(p.x * 21 + 2.4 * n + _B.w); d = min(d, p.y - .02 - .34 * tongues * (.55 + .45 * abs(p.x) / .3) + .05 * n);                               // the foot ends in tongues of ink
                d += .035 * n + .015 * n2 - .02;
                float2 q = float2(abs(p.x), p.y - .72) * 1.3; float sg; int k = (int)(_B.x + .5);
                if (k == 0) sg = .135 - length(q); else if (k == 1) sg = min(q.y + .115, (.165 - q.y) * .5 - q.x * .87); else if (k == 2) sg = .118 - max(q.x, abs(q.y)); else sg = (.170 - q.x - abs(q.y)) * .707;
                float born = _A.y * 1.7 + .12 * n; d = min(d, born - p.y); // it rises out of the ground
                float2 g = p * 3.4 + _B.w; float rag = Cells(g + .4 * n).x; d -= _A.z * (.34 - .55 * rag) + .10 * _A.z;
                float a = smoothstep(-.004, .035 + m, d) * lerp(.97, .74, smoothstep(.40, .02, p.y - .06 * n)) * (1 - _A.z); float3 c = lerp(float3(.040, .018, .100), float3(.150, .075, .330), smoothstep(-.1, .45, n + .5 * (1 - p.y)));
                float rim = exp(-max(d, 0) / .022); c = lerp(c * .8, float3(.72, .42, 1.45), rim * .95); c = lerp(c, float3(.95, .74, 1.5), smoothstep(-.012, .012 + m, sg)); c += float3(.42, .22, .85) * .7 * exp(min(sg, 0) / .05);                 // a soft violet edge
                float haze = .22 * exp(min(d, 0) / .07) * (1 - a) * step(-.4, d) * smoothstep(0, .25, p.y) * (1 - _A.z) * smoothstep(.05, .2, .62 - abs(i.p.x) / _B.z);
                float4 s = float4(c * a, a); Over(s, float3(.10, .06, .20), haze * (1 - a)); return s * _A.w;
            }
            ENDHLSL
        }
    }
}
