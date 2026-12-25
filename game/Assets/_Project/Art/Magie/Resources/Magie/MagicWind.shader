// Rolls of dust winding up a funnel, lit from the side of the moon. The back wall is dark and thick, the front one is torn open: the body inside reads against the dark.
// Mesh: uv.x along the ribbon 0-1, uv.y across -1..1, normal.x = number of the ribbon. _A: time, radius of the core, height, strength. _B: turns, width. _C.rgb dust
// _B.z = 1: the wall of the funnel itself (mesh Funnel, normal = way out), _B.x = -1 its back half, +1 its front half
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
                return float4(c * a, a) * ends * _A.w;
            }
            ENDHLSL
        }
    }
}
