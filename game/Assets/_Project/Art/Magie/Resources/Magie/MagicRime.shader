// Thick ice: a dark blue heart one looks into, clouds and broken planes inside it, white rime on its edges and at its foot, sharp reflections. It hides what is behind it, almost.
// Same meshes as the other cut shapes: uv.x = distance to the edge of the face, uv.y = tone of the face.
// _A: seed, cracks 0-1 (along _Cuts: where it will break), whiteness of a blow, gone 0-1. _B, _C, _D: blows received: place in the object (xyz, m), growth 0-1. _E.x = 1: a stone that froze through: deeper, little rime
Shader "CanapRena/Magic/Rime"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-6" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite On Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 4.5
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Magic.hlsl"
            float4 _Cuts[5];
            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                MagicOut o; MAGIC_PASS(v, o); float3 s = ObjectSize(); o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.normal = TransformObjectToWorldNormal(v.normal);
                o.uv = float2(v.uv.x * min(s.x, s.y), v.uv.y); o.os = v.pos.xyz * s; o.p = float2(min(s.x, s.z), 0); return o;
            }
            float Fissure(float4 plane, float3 p, float m) { float d = abs(dot(plane.xyz, p) - plane.w); return 1 - smoothstep(.008, .008 + max(m, .010), d); }
            // a blow: a crushed spot, broken lines around it, two loose rings
            float Star(float3 p, float4 hit, float m)
            {
                if (hit.w <= .001) return 0;
                float2 q = p.xy - hit.xy; float r = length(q), s = hit.x * 7 + 3; float k = Spokes(q, .85, hit.w, s, 8, 0, .016, m), ring = abs(r - (.17 + .05 * bruit(q * 9 + s))), wide = abs(r - (.36 + .10 * bruit(q * 5 + s)));
                k = max(k, (1 - smoothstep(.002, .007 + m, ring)) * step(.35, hit.w)); k = max(k, (1 - smoothstep(.001, .005 + m, wide)) * step(.7, hit.w) * step(0, bruit(q * 4 + s)));
                return max(k, smoothstep(.10, .02, r + .04 * bruit(q * 20)));
            }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float ign = frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(.06711056, .00583715)))); clip(1.001 - _A.w - ign);
                float3 N = normalize(i.normal), V = normalize(_WorldSpaceCameraPos - i.ws), q = i.os + _A.x * 1.7; Light sun = GetMainLight(); float tone = frac(i.uv.y), up = saturate(N.y), m = max(fwidth(i.uv.x), 1e-4);
                float light = dot(N, normalize(sun.direction + float3(0, .5, 0))) * .5 + .5, big = saturate(i.p.x * 2.2);
                // what is inside: seen further back than the surface
                float3 into = TransformWorldToObjectDir(V) / max(dot(N, V), .40); float3 a = q - into * .10, b = q - into * .26;
                float cloud = bruit3(b * 2.1) + .4 * bruit3(b * 5.3), f1 = bruit3(a * float3(1.5, 1.1, 1.5) + 4), f2 = bruit3(b * float3(1.3, 1.9, 1.3) + 11);
                float inner = max((1 - smoothstep(.0, .035, abs(f1))) * smoothstep(-.1, .35, bruit3(a * 1.3 + 20)), .6 * (1 - smoothstep(.0, .05, abs(f2))) * smoothstep(0, .4, bruit3(b * 1.1 + 30)));
                float sheet = smoothstep(.02, .22, f1) * smoothstep(.34, .22, f1); // a broken plane catches the light on one side
                float3 deep = float3(.010, .095, .230), mid = float3(.045, .290, .510), pale = float3(.250, .610, .800);
                float t = saturate(light * .78 + (tone - .5) * .62 + .02); float3 c = lerp(deep, mid, smoothstep(.12, .62, t)); c = lerp(c, pale, smoothstep(.60, 1.0, t + .25 * up));
                c = lerp(c, mid * 1.30, .55 * smoothstep(.0, .55, cloud)); c = lerp(c, deep * 1.2, .45 * smoothstep(-.05, -.5, cloud) * (1 - up));
                c = lerp(c, pale, .30 * sheet * big); c = lerp(c, float3(.80, .95, 1), .55 * inner * big);
                // rime: along the edges, on what looks up, at the foot
                float n = bruit3(q * 8) + .5 * bruit3(q * 19), e = clamp(i.p.x * .10, .010, .060);
                float rime = smoothstep(e * 1.5, 0, i.uv.x + e * .9 * n), foot = smoothstep(.42, .0, i.os.y + .16 * n) * .62 * big, snow = smoothstep(.45, .9, up) * smoothstep(-.15, .55, n + .5 * bruit3(q * 3)) * .34 * big;
                foot *= 1 - .75 * _E.x; snow *= 1 - .4 * _E.x; rime *= 1 - .45 * _E.x; c *= 1 - .30 * _E.x;
                c = lerp(c, float3(.60, .82, .93) * (.66 + .30 * light), saturate(max(rime * .85 * lerp(.45, 1, big), max(foot, snow))));
                c = lerp(c, float3(.90, .99, 1.04), (1 - smoothstep(.004, .004 + max(m * 1.2, e * .16), i.uv.x)) * .85 * lerp(.35, 1, big));
                // reflections: straight bands across the large faces, one that travels, the glint of the moon
                float u = q.x * .75 + q.y * 1.05 + tone * 3, band = frac(u * .62), w = smoothstep(.40, .43, band) * smoothstep(.55, .52, band) + .6 * smoothstep(.60, .62, band) * smoothstep(.66, .64, band);
                c += float3(.55, .80, .90) * w * lerp(.32, .16, _E.x) * big * (1 - up) * smoothstep(.02, .10, i.uv.x) * (1 - rime);
                float walk = q.x * .8 + i.os.y * 1.0 - (frac(_Time.y * .42 + _A.x * .13) * 7 - 3); c += float3(.75, .95, 1) * exp(-walk * walk * 55) * lerp(.40, .18, _E.x) * big;
                float3 H = normalize(V + normalize(sun.direction + float3(.1, .4, 0))); c += float3(.80, .95, 1) * .55 * smoothstep(.90, .97, dot(normalize(N + .55 * float3(f1, f2, cloud)), H)) * smoothstep(.0, .25, cloud + .1);
                #if defined(_ADDITIONAL_LIGHTS)
                float3 near = 0; uint count = GetAdditionalLightsCount(); for (uint l = 0; l < count; l++) { Light x = GetAdditionalLight(l, i.ws); near += x.color * (x.distanceAttenuation * saturate(dot(N, x.direction) * .7 + .3)); }
                c += c * near / (1 + dot(near, .25)) * lerp(.7, .25, _E.x);
                #endif
                float crack = 0; float px = fwidth(i.os.x) + fwidth(i.os.y) + fwidth(i.os.z);
                if (_A.y > .001)
                {
                    float3 p = i.os; bool top = dot(_Cuts[0].xyz, p) > _Cuts[0].w; crack = Fissure(_Cuts[0], p, px);
                    if (!top) { crack = max(crack, Fissure(_Cuts[1], p, px)); if (dot(_Cuts[1].xyz, p) < _Cuts[1].w) crack = max(crack, Fissure(_Cuts[2], p, px)); }
                    else { crack = max(crack, Fissure(_Cuts[3], p, px)); if (dot(_Cuts[3].xyz, p) > _Cuts[3].w) crack = max(crack, Fissure(_Cuts[4], p, px)); }
                    crack *= smoothstep(0, .12, _A.y * 2.1 - length(p - float3(0, .85, 0)) - .05);
                }
                crack = max(crack, max(Star(i.os, _B, px), max(Star(i.os, _C, px), Star(i.os, _D, px))));
                c = lerp(c, float3(1.02, 1.10, 1.14), crack * .95); c = lerp(c, float3(.95, 1.08, 1.14), _A.z * (.75 + .25 * light));
                float o = lerp(.93, 1, saturate(max(max(rime, foot), crack) + _A.z)); return float4(c * o, o);
            }
            ENDHLSL
        }
        UsePass "CanapRena/Street Paint/SHADOWCASTER"
    }
}
