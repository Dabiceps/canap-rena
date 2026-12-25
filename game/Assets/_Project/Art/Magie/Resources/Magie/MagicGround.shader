// Marks lying on the ground, one per family. p in metres, x along the direction of the spell. Edges fade or break up: the ground shows through.
// _A: mode, time, growth 0-1, strength. _B: radius or half width, second length (foam: metres run), seed, fade 0-1. _C.rgb: colour (dust of the map)
// modes: 0 frost plates | 1 lane of the lightning (half width _B.x) | 2 foam and puddle (half width _B.x) | 3 draught (outer _B.x, core _B.y)
//        4 ink | 5 dust ring | 6 ink stroke (reach _B.x) | 7 arcs crawling in a circle | 8 band of frost (half width _B.x, place of its middle along its way _B.y; _A.y, _A.z = seconds left at its start and at its end)
//        10 embers at the edge of a blow of powder (radius _B.x: they never pass it), they die one by one as the strength goes down
//        9 light in the cracks of a blow (radius _B.x, growth _A.z, colour _C.rgb; same cracks as Shade 5 with the same seed)
Shader "CanapRena/Magic/Ground"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha Stencil { Ref 64 ReadMask 64 Comp NotEqual } // under the characters
            HLSLPROGRAM
            #pragma vertex GroundVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 4.5
            #include "Magic.hlsl"

            float4 Frost(float2 p, float m)
            {
                float R = _B.x, r = length(p) / R; float4 c = Cells(p * 2.6 + _B.z), s = 0;
                float2 at = c.zw / 2.6; float cell = length(c.zw - _B.z) / 2.6 / R; // whole plates appear or not: no curve
                float on = step(cell + .30 * (c.y - .5), _A.z * .92); float edge = smoothstep(0, .05 + m, c.x);
                float3 col = lerp(float3(.10, .33, .47), float3(.50, .80, .92), c.y); Over(s, col, on * (.30 + .30 * c.y)); Over(s, float3(.85, .97, 1), on * (1 - edge) * .75);
                return s * smoothstep(1.15, .8, r);
            }

            // broken line: distance to a jagged thread running along x
            float Jag(float x, float step_, float seed) { float i = floor(x / step_), f = x / step_ - i; return lerp(h1(i + seed), h1(i + 1 + seed), f) - .5; }

            float4 Lane(float2 p, float m)
            {
                float L = ObjectSize().z * .5 - _B.x, w = _B.x, k = _A.z, seed = floor(_A.y * 22); float4 s = 0;
                float2 q = float2(max(abs(p.x) - L, 0), p.y); float d = w - length(q); // a capsule: exactly what will be struck
                float inside = smoothstep(0, .06, d), line_ = 1 - smoothstep(.012, .030 + m, abs(d - .03));
                float run = smoothstep(-.6, 0, (-L + 2 * L * saturate(k * 2.2) - p.x)); // it draws itself from the caster
                float dash = smoothstep(.25, .35, abs(frac(p.x * 1.1 - _A.y * 5) - .5) * 2);
                Over(s, float3(.10, .03, .28), inside * run * (.16 + .20 * k)); Over(s, float3(.42, .18, .95), line_ * run * (.45 + .5 * k) * lerp(dash, 1, k));
                float y = Jag(p.x, .45, seed) * .30 + Jag(p.x, .17, seed + 50) * .12, th = abs(p.y - y) * .8;
                Over(s, float3(.45, .16, 1), (1 - smoothstep(.02, .055 + m, th)) * run); Over(s, float3(1.1, 1, 1.25), (1 - smoothstep(.006, .022 + m, th)) * run);
                return s;
            }

            float4 Foam(float2 p, float m)
            {
                float2 g = p + float2(_B.y, 0), h = float2(ObjectSize().z * .5, _B.x); // g stays on the ground while the wave goes on
                float2 q = float2(max(p.x - (h.x - h.y * .5), 0) / .5, p.y); float d = (1 - length(q) / h.y) * h.y + .16 * bruit(g * 1.9 + _B.z) + .06 * bruit(g * 5 + 3);
                float tail = smoothstep(-h.x, -h.x + min(2.0, h.x * 1.2), p.x), fade = _B.w; float4 s = 0;
                Over(s, float3(.012, .16, .13), smoothstep(0, .12, d) * tail * .42 * (1 - fade));
                float2 w = g * 1.15 + _B.z + .62 * float2(bruit(g * 1.4 + _A.y * .7), bruit(g * 1.4 + 20 - _A.y * .6)); float net = Cells(w).x; // a net of foam that opens and breaks
                float lace = (1 - smoothstep(.01, .07 + .10 * h1(floor(_B.z)) + .09 * bruit(g * 2.7 + 5) + m, net)) * smoothstep(-.18, .30, bruit(g * 1.5 + 40 + _B.z) + .6 * bruit(g * 3.4 + 70) - .16 + .75 * smoothstep(-.2 * h.x, h.x, p.x) - 1.1 * fade);
                Over(s, float3(.55, .90, .82), lace * smoothstep(.02, .10, d) * tail * .8);
                Over(s, float3(.86, 1, .96), (1 - smoothstep(.03, .09 + m, abs(d - .05))) * tail * tail * .55 * (1 - fade) * smoothstep(-.1, .35, bruit(g * 2.2 + 9)));
                float sheen = smoothstep(.35, .6, bruit(g * float2(.9, 2.4) + _B.z + _A.y * .3)); s.rgb += float3(.25, .45, .42) * sheen * .5 * smoothstep(.05, .3, d) * tail * (1 - fade);
                return s;
            }

            float4 Draught(float2 p, float m)
            {
                float r = length(p), a = atan2(p.y, p.x) / 6.28318; float4 s = 0; float R = _B.x, c0 = _B.y, k = saturate((r - c0) / (R - c0));
                {   // five sheets of dust dragged in over the paving, thick near the column, torn at the edge of its reach
                    float u = (a + .5) * 5 + r * 1.05 + _A.y * 1.9, id = floor(u), y = (frac(u) - .5) * 2, g = bruit(float2(r * 1.6 + _A.y * 3.4, y * 1.6 + 5 * (id - 5 * floor(id / 5)))) + .5 * bruit(float2(r * 4.2 + _A.y * 6, y * 4 + 9));
                    float sheet = smoothstep(.95, .25, abs(y) + .55 * g + .45 * k) * step(c0 * .8, r) * smoothstep(1, .82, k);
                    Over(s, lerp(_C.rgb, 1, .22 + .18 * g), sheet * .34 * (1 - .5 * k));
                }
                float ring = .5 + .5 * bruit(float2(a * 14, _A.y * 3)) , e = abs(r - c0 * (.97 + .05 * bruit(float2(a * 20 + _A.y * 4, 5)))); // the core, at its true size: a rim of dust turning
                float turn = smoothstep(-.3, .3, bruit(float2(cos(6.28318 * (a + _A.y * 1.1)), sin(6.28318 * (a + _A.y * 1.1))) * 2.2));
                Over(s, _C.rgb * .30, (1 - smoothstep(.05, .17, abs(r - c0 - .05))) * .45); Over(s, lerp(_C.rgb, 1, .45), (1 - smoothstep(.02, .075 + m, e)) * (.45 + .5 * turn));
                Over(s, _C.rgb * .8, smoothstep(c0, c0 * .5, r) * .28 * (.6 + ring * .8));
                return s;
            }

            float4 Ink(float2 p, float m)
            {
                float R = _B.x, r = length(p), a = atan2(p.y, p.x); float2 dir = p / max(r, 1e-3); float n = bruit(dir * 1.8 + _B.z + _A.y * .35) + .5 * bruit(p * 4 / R + _B.z - _A.y * .5);
                float d = R * _A.z * (.86 + .20 * n) - r; float4 s = 0; Over(s, lerp(float3(.040, .022, .085), float3(.17, .10, .30), smoothstep(.28 * R, 0, d)), smoothstep(0, .16 * R + m, d) * .80);
                s.rgb += float3(.20, .12, .34) * .5 * exp(-abs(d) / .03) * s.a; return s;
            }

            float4 Dust(float2 p, float m)
            {
                float r = length(p), R = _B.x * _A.z; float n = bruit(p * 2.4 + _B.z) + .5 * bruit(p * 5.2 + _B.z), a = smoothstep(.45, 0, abs(r - R * .85) / (.35 * _B.x) - .25 * n) * (1 - _B.w); float4 s = 0;
                Over(s, _C.rgb * (.85 + .25 * n), a * .55); return s;
            }

            // a brush of ink sweeping in front of the shadow, as far as the blow reaches
            float4 Stroke(float2 p, float m)
            {
                float r = length(p), a = atan2(p.y, p.x), R = _B.x, k = _A.z, head = lerp(-1.25, 1.15, k), len = 1.9, u = (head - a) / len; float4 s = 0; if (u < 0 || u > 1) return s;
                float w = (R * .42) * pow(1 - u, .7) * smoothstep(0, .10, u), mid = R - w * .55 - .10 * u, hair = bruit(float2(r * 17, a * 1.2 + _B.z)) * .5 + bruit(float2(r * 41, a * 2)) * .25;
                float d = w * .55 - abs(r - mid) - .10 * u * (hair + .3); float al = smoothstep(0, .05 + m, d) * smoothstep(1, .55, u + hair * .4) * step(r, R + .01);
                Over(s, lerp(float3(.030, .016, .070), float3(.24, .14, .44), smoothstep(.06, .0, d) + .25 * max(hair, 0)), al * .90); Over(s, float3(.80, .50, 1.55), al * smoothstep(R - .16, R - .03, r) * smoothstep(.75, .1, u) * .85); return s;
            }

            float4 Crawl(float2 p, float m)
            {
                float r = length(p), a = atan2(p.y, p.x) / 6.28318 + .5, seed = floor(_A.y * 14); float4 s = 0; float R = _B.x;
                Over(s, float3(.10, .03, .28), smoothstep(R, R * .5, r) * .16);
                for (int n = 0; n < 3; n++)
                {
                    float q = R * (.35 + .27 * n) + (Jag(a * 9, 1, seed + n * 17) * .5 + Jag(a * 23, 1, seed + n * 31) * .22) * R * .4, d = abs(r - q) * .7, on = step(.45, h1(floor(a * 5) + seed * 3 + n * 7));
                    Over(s, float3(.45, .16, 1), (1 - smoothstep(.02, .06 + m, d)) * on * step(r, R)); Over(s, float3(1.1, 1, 1.25), (1 - smoothstep(.004, .018 + m, d)) * on * step(r, R));
                }
                return s;
            }

            // thin ice along a line, as wide as what it slows: long flat plates leaning along the way, paler toward the limit. They melt one by one.
            float4 Band(float2 p, float m)
            {
                float w = _B.x, L = ObjectSize().z * .5 - w; float4 c = Cells(float2((p.x + _B.y + .7 * abs(p.y)) * 2.7, p.y * 6.4 + _B.z)), s = 0;
                float2 at; at.y = (c.w - _B.z) / 6.4; at.x = c.z / 2.7 - _B.y - .7 * abs(at.y); // middle of the plate, in metres
                float r = length(float2(max(abs(at.x) - L, 0), at.y)), here = length(float2(max(abs(p.x) - L, 0), p.y)), rim = smoothstep(w * .45, w, here);
                float left = lerp(_A.y, _A.z, saturate(at.x / max(2 * L, .01) + .5)), melt = 1 - saturate((left - .55 * c.y) / .30); // a plate shrinks where it lies
                float on = step(r, w - .045) * step(melt, .99) * smoothstep(-.03, -.03 + m, w - here), plate = smoothstep(melt * .5, melt * .5 + .035 + m * 5, c.x);
                Over(s, lerp(float3(.55, .76, .88), float3(.80, .94, 1), rim), on * plate * (.16 + .28 * rim + .12 * c.y));
                Over(s, float3(.90, .98, 1), on * (1 - plate) * (.22 + .30 * rim) * pow(1 - melt, 3)); // the joints, thin
                return s;
            }

            float4 Embers(float2 p, float m)
            {
                float R = _B.x * _A.z, r = length(p), hot = _A.w; float2 dir = p / max(r, 1e-3); float n = bruit(dir * 4.2 + _B.z) + .5 * bruit(dir * 12 + _B.z), g = bruit(p * 7 + _B.z) + .5 * bruit(p * 15 - _B.z);
                float u = atan2(p.y, p.x) / 6.28318 * 23 + _B.z, id = floor(u); u -= id; id -= 23 * floor(id / 23); // tongues thrown out from the middle: their points give the edge, no line is drawn
                float len = R * (.80 + .20 * h1(id + _B.z)), wide = _B.x * (.16 + .26 * h1(id * 3 + _B.z)), k = saturate((r - len + wide) / wide), w = (.46 * (1 - k) * smoothstep(0, .35, k) + .05 * (1 - k)) * (.55 + .45 * h1(id * 5 + _B.z));
                float d = w - abs(u - .5 - .25 * (h1(id * 7 + _B.z) - .5) - .10 * g), a = smoothstep(0, .10, d) * step(r, len) * smoothstep(-.35, .15, g + 1.6 * hot - .8); float4 s = 0;
                float spots = smoothstep(.34, .60, g + .25 * hot) * smoothstep(R, R * .55, r) * hot; // a few left inside
                Over(s, lerp(float3(.42, .030, .008), float3(1.25, .50, .07), saturate(hot * 1.25 - .35 + .8 * g)), saturate(a + spots * .8) * saturate(hot * 2.2)); return s;
            }

            // a cell of the street gone: one looks into it. Earth on the sides that still stand (_C: +X -X +Z -Z of the world), _B.x thick, then nothing
            float4 Hole(MagicOut i)
            {
                float3 v = normalize(i.ws - _WorldSpaceCameraPos); float2 p = float2(i.p.y, i.p.x), g = v.xz / max(-v.y, .15); // metres crossed for one metre down; p in the axes of the world
                float2 far = (sign(g) * .5 - p) / (abs(g) < 1e-3 ? 1e-3 : g); bool sideX = far.x < far.y; float deep = min(far.x, far.y);
                float wall = sideX ? (g.x > 0 ? _C.x : _C.y) : (g.y > 0 ? _C.z : _C.w); float along = sideX ? p.y + g.y * deep : p.x + g.x * deep; float2 q = float2(along * 2.1 + _B.z * 3.1 + (sideX ? 7 : 0), deep * 3.1);
                float n = bruit(q) + .6 * bruit(q * 2.3), torn = _B.x * (.86 + .30 * n); float2 st = Cells(q * 1.7).xy; float stone = smoothstep(.05, .13, st.x) * step(.70, st.y);
                float3 earth = lerp(float3(.060, .026, .030), float3(.33, .155, .090), saturate(.45 + .7 * n)); earth = lerp(earth, float3(.24, .21, .27), stone * .8); earth *= lerp(1.05, .30, saturate(deep / max(torn, .01))) * (sideX ? .72 : 1);
                earth = lerp(float3(.44, .40, .50), earth, smoothstep(.05, .10, deep + .03 * n)); // the thickness of the paving
                float3 night = float3(.010, .010, .030); return float4(lerp(night, earth, wall * smoothstep(0, .06, torn - deep)), 1);
            }

            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                int mode = (int)(_A.x + .5); float2 p = i.p; float m = Pixel(p); float4 c = 0;
                if (mode == 0) c = Frost(p, m); else if (mode == 1) c = Lane(p, m); else if (mode == 2) c = Foam(p, m); else if (mode == 3) c = Draught(p, m);
                else if (mode == 4) c = Ink(p, m); else if (mode == 5) c = Dust(p, m); else if (mode == 6) c = Stroke(p, m); else if (mode == 7) c = Crawl(p, m); else if (mode == 8) c = Band(p, m); else if (mode == 10) return Embers(p, m); else if (mode == 11) return Hole(i);
                else { float k = Radial(p, _B.x, _A.z, _B.z, m) * smoothstep(1.05, .2, length(p) / _B.x); c = float4(lerp(_C.rgb, 1.25, .55 * k) * k, k * .85); }
                return c * _A.w;
            }
            ENDHLSL
        }
    }
}
