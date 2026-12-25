// Rolls of dust winding up a funnel, lit from the side of the moon. The back wall is dark and thick, the front one is torn open: the body inside reads against the dark.
// Mesh: uv.x along the ribbon 0-1, uv.y across -1..1, normal.x = number of the ribbon. _A: time, radius of the core, height, strength. _B: turns, width. _C.rgb dust
// _B.z = 1: the wall of the funnel itself (mesh Funnel, normal = way out), _B.x = -1 its back half, +1 its front half
// _D: matter taken from another spell (1 fire, 2 ice, 3 lightning), how far up it has taken 0-1, 1 = no flashes
Shader "CanapRena/Magic/Wind"
{
    Properties { _Under ("Under the characters: 6, no matter: 8", Float) = 8 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha Stencil { Ref 64 ReadMask 64 Comp [_Under] } // the wall of the funnel never covers a body
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Magic.hlsl"
            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                if (_B.z > .5)
                {
                    float up_ = v.uv.y, r_ = _A.y * (.50 + .10 * sin(up_ * 8 - _A.x * 5) * up_ + .80 * pow(up_, 1.35)); float2 lean = float2(sin(_A.x * 2.3 + up_ * 2.4), cos(_A.x * 1.9 + up_ * 2.1)) * .16 * up_;
                    MagicOut f; MAGIC_PASS(v, f); f.os = float3(v.normal.x * r_ + lean.x, up_ * _A.z + .02, v.normal.z * r_ + lean.y); f.ws = TransformObjectToWorld(f.os); f.pos = TransformWorldToHClip(f.ws); f.normal = v.normal; f.uv = v.uv; f.p = 0; return f;
                }
                MagicOut o; MAGIC_PASS(v, o); float s = v.uv.x, id = v.normal.x, slide = frac(_A.x * .38 + id * .3819), h = saturate(s * .55 + slide * .62), up = h * _A.z; // each ribbon climbs, fades at the top, starts again at the foot
                float a = id * 2.3 + s * 6.28318 * _B.x + _A.x * 8 - 1.2 * h, r = _A.y * (.42 + .20 * sin(h * 9 - _A.x * 5 + id) * h + .85 * pow(h, 1.25));
                float2 bend = float2(sin(_A.x * 2.3 + h * 2.4), cos(_A.x * 1.9 + h * 2.1)) * .16 * h; float w = _B.y * (.55 + .9 * h) * sin(3.14159 * saturate(s));
                float3 q = float3(cos(a) * r + bend.x, up + .03 + v.uv.y * w, sin(a) * r + bend.y); o.ws = TransformObjectToWorld(q); o.pos = TransformWorldToHClip(o.ws);
                o.normal = float3(cos(a), 0, sin(a)); o.uv = float2(s, v.uv.y); o.os = q; o.p = float2(h, slide); return o;
            }
            // The same column once it burns, freezes or holds a storm. th = angle, h = height 0-1, f = facing the eye, edge = 1 on its outline
            float4 Taken(float th, float h, float f, float edge, float lit, float back)
            {
                int kind = (int)(_D.x + .5);
                if (kind == 1)
                {   // flames wound up: the fire of the ball, thick in the back, licking at the edges in front
                    float t = floor(_A.x * 18) / 18, a = th + h * 2.9 - t * 6; float g = bruit3(float3(cos(a), sin(a), h * 1.3 - t * 1.2) * 1.6), g2 = bruit3(float3(cos(a) * 1.7, sin(a) * 1.7, h * 3.2 - t * 3.4) * 2);
                    float roll = sin(th * 3 + h * 9.5 - t * 9 + 2.6 * g), F = .06 + .15 * roll + .20 * g + .12 * g2 + back * .11 - (1 - back) * (.24 * (1 - edge) * smoothstep(.02, .40, h) + .02) - .55 * smoothstep(.62, 1.02, h + .32 * g2 + .16 * roll);
                    float4 c = masse(F, (g2 * .8 + .4 * g - .20 + .35 * h) * .36, F - .20 - .16 * h + .06 * g2, .022); if (back > 0) c.rgb = c.rgb * float3(.66, .40, .34) + float3(.05, .006, .004); return c;
                }
                if (kind == 2)
                {   // plates of ice carried round, sharp, with the snow between them
                    const float N = 10; float2 q = float2((th / 6.28318 + .5) * N + h * 3.4 - _A.x * 5.4, h * 5.2 - _A.x * .8); float4 c = CellsRound(q, N); float a = th + h * 2.6 - _A.x * 4.5, g = bruit3(float3(cos(a), sin(a), h * 1.6) * 1.8), g2 = bruit3(float3(cos(a) * 2, sin(a) * 2, h * 5) * 2.4);
                    float on = step(back > 0 ? .22 : lerp(.93, .34, edge), c.y) * smoothstep(.015, .045, c.x), rim = 1 - smoothstep(.05, .12, c.x), tone = saturate(.15 + .60 * frac(c.y * 7.3) + .45 * lit + .25 * dot(q - c.zw, float2(-.4, .9)));
                    float3 ice = lerp(IceTone(tone), ICE_EDGE, max(rim * .85, .8 * smoothstep(.80, .95, tone))) * lerp(1, .62, back);
                    float snow = smoothstep(-.10, .55, sin(th * 3 + h * 9 - _A.x * 7 + 2 * g) * .5 + .6 * g + .4 * g2) * lerp(.30 + .4 * edge, .80, back); float4 s = 0; Over(s, lerp(float3(.12, .27, .42), float3(.72, .88, .97), saturate(.25 + .6 * lit + .5 * g2)) * lerp(1, .50, back), snow); Over(s, ice, on * lerp(.90, .96, back));
                    return float4(s.rgb / max(s.a, 1e-3), s.a);
                }
                {   // a storm cloud: dark, swollen, lit from inside where the stroke runs
                    float t = _A.x, a = th + h * 2.2 - t * 5; float g = bruit3(float3(cos(a), sin(a), h * 1.5 - t * .5) * 1.6), g2 = bruit3(float3(cos(a) * 1.7, sin(a) * 1.7, h * 4 - t * .8) * 2.2), roll = sin(th * 3 + h * 8 - t * 7.5 + 2.2 * g), thick = roll * .5 + .6 * g + .5 * g2;
                    float al = back > 0 ? smoothstep(-.95, -.40, thick) * .95 : smoothstep(.05 - .85 * edge, .35 - .75 * edge, thick) * lerp(.70, .96, edge), puff = saturate(.5 + .55 * g2 + .4 * roll);
                    float3 c = lerp(float3(.022, .018, .060), float3(.215, .175, .40), puff * (.35 + .75 * lit)) * lerp(1, .60, back);
                    float beat = floor(t * 11), at = h1(beat) * 6.28318 - 3.14159, d = abs(Mod(th - at + 3.14159, 6.28318) - 3.14159) / 1.1, e = (h - h1(beat + 7)) / .30, glow = exp(-d * d - e * e) * step(.35, h1(beat + 3)) * (1 - _D.z) + .22 * _D.z;
                    c += VOLT * glow * (.35 + .75 * puff) * 1.1; return float4(c, al);
                }
            }
            float4 Wall(MagicOut i)
            {   // three thick rolls of dust winding up, torn between them
                float3 V = normalize(_WorldSpaceCameraPos - i.ws), n = normalize(i.normal); float h = i.uv.y, f = dot(n.xz, normalize(V.xz)); if (f * _B.x < 0) return 0;
                float th = atan2(n.z, n.x), a = th + h * 2.6 - _A.x * 6.5; float g = bruit3(float3(cos(a), sin(a), h * 1.6 - _A.x * .7) * 1.5), g2 = bruit3(float3(cos(a) * 1.6, sin(a) * 1.6, h * 5) * 2.1);
                float phase = th * 3 + h * 10.5 - _A.x * 9 + 2.0 * g, roll = sin(phase), slope = cos(phase); // roll: thickness, slope: its lit side
                float2 moon = GetMainLight().direction.xz; float lit = .5 + .5 * dot(n.xz, moon / max(length(moon), 1e-3)), edge = 1 - abs(f);
                float thick = roll * .55 + .55 * g + .45 * g2, back = step(_B.x, 0);
                float a_ = back > 0 ? smoothstep(-.95, -.35, thick) * .92 : smoothstep(.02 - .80 * edge, .26 - .70 * edge, thick) * lerp(.66, .95, edge); // in front it opens in the middle: one sees who is inside
                float ridge = slope + .9 * g2 + .5 * g, tone = saturate(.55 * smoothstep(-.45, .05, ridge) * (.45 + .75 * lit) + .55 * smoothstep(.30, .70, ridge) * (.35 + .65 * lit)); float3 dark = float3(.050, .055, .135) + _C.rgb * .10; // the shade of the night, not grey dust: it reads on the paving
                float3 c = lerp(dark, lerp(_C.rgb * 1.2, float3(.80, .95, 1.06), .35 + .65 * tone), tone * lerp(1, .55, back)) * lerp(1, .55, back);
                if (_D.x > .5) { float4 other = Taken(th, h, f, edge, lit, back); float on = smoothstep(0, .16, _D.y * 1.25 - h + .10 * g); if (_D.x < 1.5) { a_ = lerp(a_ * smoothstep(1, .82, h + .22 * g + .10 * g2), other.a, on) * smoothstep(0, .06, h) * _A.w; c = lerp(c, other.rgb, on); return float4(c * a_, a_); } c = lerp(c, other.rgb, on); a_ = lerp(a_, other.a, on); } // the flames have their own top
                a_ *= smoothstep(0, .10, h) * smoothstep(1, .82, h + .22 * g + .10 * g2) * _A.w; return float4(c * a_, a_);
            }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                if (_B.z > .5) return Wall(i);
                float3 V = normalize(_WorldSpaceCameraPos - i.ws); float back = smoothstep(.15, -.35, dot(i.normal, V)), y = i.uv.y, ends = smoothstep(0, .22, i.uv.x) * smoothstep(1, .70, i.uv.x) * smoothstep(1, .84, i.p.x) * smoothstep(0, .10, i.p.y) * smoothstep(1, .86, i.p.y);
                float hair = bruit(float2(i.uv.x * 6 - _A.x * 6 + i.p.x * 3, y * 2.2)), fine = bruit(float2(i.uv.x * 9 - _A.x * 9, y * 6.5 + i.p.x * 4)), body = smoothstep(1, .45, abs(y) + .42 * hair + .22 * fine);
                float2 moon = GetMainLight().direction.xz; float lit = .5 + .5 * dot(i.normal.xz, moon / max(length(moon), 1e-3)), crest = smoothstep(-.75, .85, y + .7 * hair + .35 * fine), graze = 1 - saturate(abs(dot(i.normal, V)) / .55);
                float tone = saturate(.02 + .62 * crest * (.35 + .75 * lit) + .30 * smoothstep(.25, .6, y + hair) * lit); float3 dark = _C.rgb * .16 + float3(.010, .006, .022), c = lerp(dark, lerp(_C.rgb * 1.15, float3(.80, .86, .90), .20 + .45 * i.p.x), tone);
                c *= lerp(1, .42, back); float a = body * lerp(lerp(.40, .94, graze), .86, back) * lerp(1, .72, i.p.x);
                if (_D.x > .5)
                {   // the ribbons take it too
                    float on = smoothstep(0, .16, _D.y * 1.25 - i.p.x); float4 o;
                    if (_D.x < 1.5) { float F = (body - .42) * .30 + .10 * fine; o = masse(F, .05 * fine + .10 * i.p.x - .06, F - .13 - .12 * i.p.x, .02); o.rgb *= lerp(1, float3(.62, .36, .30), back); o.a *= .38 * lerp(lerp(.45, 1, graze), 1, back); }
                    else if (_D.x < 2.5) { o = float4(lerp(IceTone(tone * .9), ICE_EDGE, smoothstep(.45, .75, tone + .3 * hair)) * lerp(1, .55, back), a * .85); }
                    else o = float4(lerp(float3(.022, .018, .060), float3(.24, .19, .46), tone) * lerp(1, .6, back), a);
                    c = lerp(c, o.rgb, on); a = lerp(a, o.a, on);
                }
                return float4(c * a, a) * ends * _A.w;
            }
            ENDHLSL
        }
    }
}
