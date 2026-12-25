// A crown thrown up by a blow, water or ink: a thin wall leaning outward, torn into fingers, round drops at their ends; it opens in holes and falls. Mesh: open tube.
// _A: 0 water / 1 ink, time, age 0-1, strength. _B: radius at the foot, radius at the top, height, seed
Shader "CanapRena/Magic/Crown"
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
            #pragma target 4.5
            #include "Magic.hlsl"
            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                MagicOut o; MAGIC_PASS(v, o); float h = v.uv.y, a = v.uv.x * 6.28318, sway = 1 + .16 * sin(a * 3 + _B.w) + .09 * sin(a * 5 + _B.w * 2), r = lerp(_B.x, _B.y * sway, h);
                float3 q = float3(cos(a) * r, h * _B.z * (1 + .22 * sin(a * 2 + _B.w * 3)) - .02, sin(a) * r); o.ws = TransformObjectToWorld(q); o.pos = Closer(o.ws, .03); o.normal = normalize(float3(cos(a), .5, sin(a))); o.uv = v.uv; o.os = q; o.p = v.uv; return o;
            }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float N = max(9, floor(_B.y * 13)), u = i.uv.x * N, id = floor(u); id -= N * floor(id / N); float f = frac(u) - .5, y = i.uv.y, k = _A.z, s = _B.w;
                float tall = .55 + .45 * h1(id + s), body = .42 + .10 * sin(i.uv.x * 6.28318 * 3 + s), w = .30 * (1 - .55 * smoothstep(body, 1, y));                       // the wall, then a finger
                float finger = min((w - abs(f)) * 1.6, (tall - y) * 1.6), wall = (body - y) * 1.6 + .12 * (1 - abs(f) * 2), d = uni(finger, wall, .20);
                float2 at = float2(i.uv.x * N * .55, y * 1.7); float n = bruit(float2(at.x + s, at.y - k * 1.5)) + .4 * bruit(at * 2.7 + s); d -= k * k * k * (.62 + .8 * smoothstep(-.4, .5, n)); d += .05 * n;
                float m = max(fwidth(y) * 1.6, .02), a = smoothstep(0, m + .03, d) * _A.w, rim = 1 - smoothstep(.02, .13, d); float4 c = 0;
                if (_A.x < .5) { float light = saturate(dot(normalize(i.normal), GetMainLight().direction) * .5 + .5); Over(c, lerp(lerp(float3(.010, .17, .15), float3(.10, .52, .42), saturate(y * .95 + .45 * n - .08)), float3(.84, 1, .95) * (.8 + .3 * light), max(rim, smoothstep(.32, .55, n) * .7)), a * lerp(.90, .98, rim)); }
                else Over(c, lerp(lerp(float3(.030, .015, .075), float3(.12, .065, .27), y), float3(.46, .29, .84), rim * .75), a * .93);
                return c;
            }
            ENDHLSL
        }
    }
}
