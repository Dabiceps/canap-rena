// A low sheet of water rolling ahead (+Z): long back, curled lip, foam, round shoulders. The mesh is a grid (uv.x across 0-1, uv.y along the profile 0-1).
// _A: half width, height, time, strength. _B + _C.x: the five lanes still open. _C.y: collapse 0-1, _C.z: seed
// _D: matter taken from another spell (1 fire, 2 ice: give it a time that stands still, 3 lightning: still water, it carries the stroke), how much 0-1, time of the stroke
Shader "CanapRena/Magic/Wave"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite On Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 4.5
            #include "Magic.hlsl"
            static const float2 Key[8] = { float2(-1.5, 0), float2(-1.15, .02), float2(-.55, .26), float2(-.14, .82), float2(.14, 1), float2(.27, .74), float2(.13, .12), float2(.16, -.06) };
            float Open(float u) { float k = u * 5 - .5; float l[7] = { 0, _B.x, _B.y, _B.z, _B.w, _C.x, 0 }; int i = (int)clamp(floor(k) + 1, 0, 5); return smoothstep(.0, .75, lerp(l[i], l[i + 1], smoothstep(.15, .85, frac(k + 1)))); }
            float3 At(float2 uv)
            {
                float k = uv.y * 5, f; int i = min((int)floor(k), 4); f = k - i; float2 a = Key[i], b = Key[i + 1], c = Key[i + 2], d = Key[i + 3];
                float2 q = .5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
                float x = uv.x * 2 - 1, sh = Open(uv.x), n = bruit(float2(x * 2.6 + _C.z, _A.z * 2.4)), n2 = bruit(float2(x * 6.5 + _C.z, _A.z * 4));
                float high = _A.y * sh * (1 - .28 * x * x + .13 * n + .06 * n2) * (1 - _C.y), curl = .16 * n * q.y - .16 * x * x + .55 * _C.y * q.y;
                return float3(x * _A.x, q.y * high, q.x * (1 + .25 * _C.y) + curl);
            }
            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                MagicOut o; MAGIC_PASS(v, o); float3 q = At(v.uv), a = At(v.uv + float2(.02, 0)) - At(v.uv - float2(.02, 0)), b = At(saturate(v.uv + float2(0, .03))) - At(saturate(v.uv - float2(0, .03)));
                o.ws = TransformObjectToWorld(q); o.pos = Closer(o.ws, .04); o.normal = normalize(TransformObjectToWorldDir(cross(b, a) + float3(0, 1e-5, 0))); o.uv = v.uv; o.os = q; o.p = float2(q.x, v.uv.y * 2.4); return o;
            }
            float4 frag(MagicOut i, bool front : SV_IsFrontFace) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float3 N = normalize(i.normal), V = normalize(_WorldSpaceCameraPos - i.ws); if (dot(N, V) < 0) N = -N; float v = i.uv.y, sh = Open(i.uv.x), t = _A.z; Light sun = GetMainLight();
                float2 q = float2(i.p.x * 1.5 + _C.z, i.p.y * 1.1 + t * 1.9); q += .30 * float2(bruit(q * 1.3), bruit(q * 1.3 + 8)); float n = bruit(q * float2(1.6, .8)), n2 = bruit(q * float2(3.6, 1.7) + 11);
                float crest = smoothstep(.28, .62, v) * smoothstep(1, .72, v), l = dot(N, sun.direction) * .5 + .5; float3 deep = float3(.004, .085, .085), mid = float3(.012, .26, .205), clear_ = float3(.14, .62, .47);
                float3 c = lerp(deep, mid, smoothstep(.05, .75, l + .45 * n)); c = lerp(c, clear_, saturate(crest * (.55 + .5 * n) + .25 * smoothstep(.2, .5, n2))); // light comes through the thin crest
                float lip = smoothstep(.50, .60, v + .09 * n + .05 * n2) * smoothstep(.90, .74, v + .06 * n2), run = smoothstep(.22, .42, n2 + .25 * n) * smoothstep(.10, .45, v) * .6, foot = smoothstep(.90, .98, v + .04 * n);
                float foam = saturate(max(max(lip, run * .7), foot * .8) + .6 * _C.y); c = lerp(c, float3(.80, .97, .92) * (.72 + .35 * l), foam);
                c += float3(.5, .8, .75) * .35 * pow(saturate(dot(reflect(-V, N), normalize(sun.direction + float3(0, .4, 0)))), 14) * (1 - foam);
                float a = lerp(.74, .95, max(foam, crest * .5)) * smoothstep(.0, .30, v + .10 * n) * smoothstep(.10, .55, sh) * (1 - smoothstep(.35, 1, _C.y + .35 * n)) * _A.w;
                int kind = _D.y > .01 ? (int)(_D.x + .5) : 0;
                if (kind == 1)
                {   // a sheet of flames that rolls: they climb its face and tear at the lip
                    float tt = floor(t * 18) / 18; float2 w = float2(i.p.x * 1.9 + _C.z, v * 3.3 + tt * 3.2); w += .35 * float2(bruit(w * 1.1 + 5), bruit(w * 1.1 + 31)); float g = bruit(w) * .72 + bruit(w * 2.2 + 11) * .28, g2 = bruit(w * 1.5 + 40);
                    float body = smoothstep(.04, .46, v + .14 * g), F = lerp(-.22, .17, body) + .26 * g - .5 * (1 - smoothstep(.10, .60, sh)) - .7 * _C.y, lipped = smoothstep(.46, .60, v) * smoothstep(.86, .70, v);
                    float4 f = masse(F, (g2 - .10 + .30 * smoothstep(.50, .15, v)) * .42, F - .24 + .11 * lipped, .02); f.rgb *= lerp(float3(.72, .42, .34), 1, smoothstep(.20, .55, v)); c = lerp(c, f.rgb, _D.y); a = lerp(a, f.a, _D.y) * _A.w;
                }
                else if (kind == 2)
                {   // caught as it was: cut faces, white where it foamed
                    float4 e = Cells(float2(i.p.x * 1.7 + _C.z, v * 4.6)); float3 M = normalize(N + .75 * float3(h2(e.yy * 37), h1(e.y * 91) - .5).xzy); float face = saturate(dot(M, normalize(sun.direction + float3(0, .5, 0))) * .62 + .30 + .35 * (e.y - .5)), rim = 1 - smoothstep(.012, .05, e.x), snowy = saturate(lip * .85 + foot * .7 + .35 * smoothstep(.1, .5, n2));
                    float3 ice = lerp(IceTone(face), ICE_EDGE * (.70 + .35 * l), saturate(max(rim * .75, snowy))); ice += ICE_EDGE * .55 * smoothstep(.93, .985, dot(M, normalize(V + sun.direction)));
                    c = lerp(c, ice, _D.y); a = lerp(a, .96 * smoothstep(.0, .16, v) * smoothstep(.10, .40, sh) * (1 - smoothstep(.35, 1, _C.y + .35 * n)), _D.y) * _A.w;
                }
                else if (kind == 3)
                {   // darker water, the stroke running inside
                    float j = floor(_D.z * 12); float2 w = float2(i.p.x * 1.15 + j * 3.7, v * 2.3 + j * 1.9); float r = abs(bruit(w) + .35 * bruit(w * 2.7 + 5)), k = smoothstep(-.25, .25, bruit(float2(i.p.x * .8 + j * 5.1, v * 1.4 + j))), thin = 1 - smoothstep(.012, .035 + .5 * fwidth(r), r);
                    c = lerp(c, c * float3(.42, .46, .85) + float3(.012, .004, .05), .85 * _D.y); c += _D.y * k * (VOLT * (.42 * smoothstep(.26, 0, r) + .5 * thin) + VOLT_HEART * .85 * (1 - smoothstep(.0, .016 + .4 * fwidth(r), r)));
                }
                clip(a - .02); return float4(c * a, a);
            }
            ENDHLSL
        }
    }
}
