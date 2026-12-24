// All the small flying things, in one mesh: each corner says what it is. uv = -1..1, info.x = kind, y = seed, z = part of its life
// kinds: 0 drop of fire, 1 puff of dust, 2 splinter of ice, 3 drop of water, 4 leaf, 5 spark, 6 grit, 7 drop of ink, 8 soft glow, 9 billow of dust, smoke or frost: round, lit from above, it breaks up instead of fading
Shader "CanapRena/Magic/Mote"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Magic.hlsl"
            struct In { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float3 info : TEXCOORD1; };
            struct Out { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; nointerpolation float3 info : TEXCOORD1; };
            Out vert(In v) { Out o; o.pos = Closer(v.pos, v.info.x > 8.5 ? .55 : .05) /* a billow is a ball: the ground does not cut it */; o.col = v.col; o.uv = v.uv; o.info = v.info; return o; }
            float4 frag(Out i) : SV_Target
            {
                float2 p = i.uv; int k = (int)(i.info.x + .5); float a = 0, m = max(fwidth(p.y), .02); float3 c = i.col.rgb;
                if (k == 1) { float r = length(p), n = bruit(p * 1.7 + i.info.y * 40) + .5 * bruit(p * 3.6 + i.info.y * 70); a = smoothstep(1, .25, r + .45 * n + .25 * i.info.z); a *= a; c *= .88 + .22 * (p.y * .6 + n); }
                else if (k == 2) { float d = 1 - abs(p.x) - abs(p.y); a = smoothstep(0, m * 1.5, d); c = lerp(c, float3(.85, .97, 1), step(0, p.y - p.x * .3) * .7); }
                else if (k == 4) { float w = .62 * (1 - p.x * p.x); float d = w - abs(p.y - .12 * p.x * p.x); a = smoothstep(0, m * 1.5, d); c *= p.y > 0 ? 1.15 : .72; c *= lerp(.6, 1, smoothstep(.03, .10, abs(p.y))); }
                else if (k == 5) { float d = (1 - abs(p.x)) - abs(p.y); a = smoothstep(0, .5, d); c = lerp(c, 1.2, smoothstep(.45, .8, d)); }
                else if (k == 6) { float s = i.info.y; float d = min(min(1 - abs(p.x + .15 * s), .78 + .2 * s - abs(p.y)), 1.15 - abs(p.x * .8 + p.y * (.6 + s * .5))); a = smoothstep(0, m * 1.5, d); c *= p.y + p.x * .4 > -.1 ? 1.2 : .62; }
                else if (k == 9)
                {
                    float s = i.info.y * 41, best = -9, n = bruit(p * 2.1 + s) + .5 * bruit(p * 4.7 + s * 1.7); float2 nn = 0;
                    [unroll] for (int j = 0; j < 6; j++)
                    {
                        float an = j * 1.2566 + s; float2 q = j == 5 ? 0 : (.40 + .12 * h1(j + s)) * float2(cos(an), sin(an)); float R = j == 5 ? .56 : .30 + .16 * h1(j + s + 3), e = R - length(p - q);
                        if (e > best) { best = e; nn = (p - q) / R; }
                    }
                    float age = i.info.z, d = best + .09 * n - .62 * age * age * (.65 + .8 * smoothstep(-.5, .5, bruit(p * 3.1 + s + 9)));
                    a = smoothstep(-.04, .34, d) * (1 - smoothstep(.50, 1, age)); float lit = smoothstep(-.55, .75, nn.y * .85 - nn.x * .35 + .35 * n);
                    c *= lerp(float3(.50, .48, .60), 1.12, lit); a *= lerp(.80, 1, lit);
                }
                else if (k == 3)
                {   // water: a round head, a tail that thins out behind it, dark under, one glint on top
                    float x = (p.x + 1) / 1.45, w = x < 1 ? .46 * x * x * (3 - 2 * x) : .46 * sqrt(saturate(1 - pow((x - 1) * 1.45 / .55, 2))), d = w - abs(p.y); a = smoothstep(0, max(m * 1.5, .06), d);
                    c *= lerp(.55, 1.5, smoothstep(-.4, .35, p.y)); c = lerp(c, float3(.80, 1, .95), max(smoothstep(.16, .06, length(p - float2(.42, .14))), .55 * smoothstep(.12, .02, d)));
                }
                else if (k == 8) { float g = saturate(1 - length(p)); return float4(c * g * g * i.col.a, 0); }
                else
                {   // a drop, its point behind
                    float w = (1 - .55 * p.x * -1) * .55 * sqrt(max(1 - p.x * p.x, 0)); w *= p.x > 0 ? 1 : 1 + p.x * .75; float d = w - abs(p.y); a = smoothstep(0, max(m * 1.5, .12), d);
                    if (k == 0) c = lerp(c, float3(1, .72, .12), smoothstep(.18, .42, d) * (1 - i.info.z));
                }
                a *= i.col.a; return float4(c * a, a);
            }
            ENDHLSL
        }
    }
}
