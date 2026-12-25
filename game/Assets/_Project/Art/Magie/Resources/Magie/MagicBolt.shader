// A stroke of lightning along x: broken, white heart, violet sheath, a few branches, then nothing. Readable on pale stone thanks to its dark violet edge.
// _A: seed, width of the heart (m), swing (m), strength. _B: part drawn 0-1, branches 0-1, taper at the far end 0-1, length of a break (m)
Shader "CanapRena/Magic/Bolt"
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
            #pragma multi_compile_instancing
            #include "Magic.hlsl"
            MagicOut vert(MagicIn v) { MAGIC_BEGIN(v); MagicOut o = QuadVert(v); o.pos = Closer(o.ws, .12); return o; }
            float Way(float x, float L, float seed, out float slope)
            {
                float s1 = _B.w, s2 = _B.w * .37, i = floor(x / s1), j = floor(x / s2), a = h1(i + seed) - .5, b = h1(i + 1 + seed) - .5, c = h1(j + seed + 90) - .5, d = h1(j + 1 + seed + 90) - .5;
                float hold = smoothstep(0, min(.5, L * .3), x) * smoothstep(0, min(.5, L * .3), L - x); // both ends stay on their mark
                slope = ((b - a) / s1 + .35 * (d - c) / s2) * 2 * _A.z * hold; return (lerp(a, b, x / s1 - i) + .35 * lerp(c, d, x / s2 - j)) * 2 * _A.z * hold;
            }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float L = ObjectSize().x, x = i.p.x + L * .5, y = i.p.y, seed = _A.x, sl, m = Pixel(i.p); float c = Way(x, L, seed, sl), d = abs(y - c) / sqrt(1 + sl * sl);
                float u = x / L, w = _A.y * lerp(1, 1 - u * .85, _B.z) * (.75 + .5 * h1(floor(x / _B.w) + seed + 5)); w *= step(u, _B.x);
                if (_B.y > 0)
                    for (int n = 0; n < 4; n++)
                    {
                        float x0 = L * (.12 + .2 * n + .12 * h1(n + seed * 1.7)), len = min(.35 + .5 * h1(n + seed + 40), L * .3), k = (x - x0) / len; if (k < 0 || k > 1 || x0 > L * _B.x) continue;
                        float s0, y0 = Way(x0, L, seed, s0), dir = h1(n + seed + 60) > .5 ? 1 : -1, z = y0 + dir * (k * len * .75 + .10 * (h1(floor(k * 4) + n * 9 + seed) - .5)), e = abs(y - z) * .8, wb = w * .5 * (1 - k) * _B.y;
                        d = min(d, max(e - wb + w, 0) + step(wb, .002) * 9);
                    }
                float a = 1 - smoothstep(w * .5, w * .5 + max(m, w * .35), d), sheath = 1 - smoothstep(w, w * 1.9 + m, d), edge = smoothstep(0, .12, .5 - abs(y / ObjectSize().y)) * step(u, _B.x); float4 s = 0;
                Over(s, float3(.10, .025, .34), (1 - smoothstep(w * 1.3, w * 2.3 + m, d)) * .42 * step(.001, w)); Over(s, float3(.50, .18, 1.05), sheath * step(.001, w)); Over(s, float3(1.35, 1.2, 1.5), a * step(.001, w));
                s.rgb += float3(.34, .12, .85) * .42 * exp(-d / max(w * 1.7, .02)) * edge * (1 - s.a) * step(.001, w); return s * _A.w;
            }
            ENDHLSL
        }
    }
}
