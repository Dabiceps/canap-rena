// Fire in layered masses (style validated on docs/art/magie/sorts/boule-animee.png, same formulas): a ball with its tail, curtains of flames
// standing on a real cone (the back wall passes behind the body, the front one is low), a sheet running on the ground, a burst.
// _A: mode (0 ball, 1 ribbon round the tail, 2 curtain, 3 ground, 4 burst, 5 star), time of the drawing, age, strength
//     7 jet (_B.y length, _B.z half width), 8 ball of powder: it swells, then blackens from its crust in (_A.y = seed, size in _B.x)
// _B: curtain = foot radius, slope, height, number of flames | ground = radius | burst, star = size | ball = size
// _C: curtain = seed, +1 back wall / -1 front wall, part of the height kept in front | ribbon = side
Shader "CanapRena/Magic/Fire"
{
    Properties { _Under ("Under the characters: 6, no matter: 8", Float) = 8 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha Stencil { Ref 64 ReadMask 64 Comp [_Under] } // on the ground: under the characters
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Magic.hlsl"
            static const float3 BRUN = float3(.35, .035, .02), ROUGE = float3(.80, .075, .012), ORANGE = float3(1, .235, .012), JAUNE = float3(1, .66, .055), PALE = float3(1, .90, .42), BLANC = float3(1.15, 1.1, .92);

            MagicOut vert(MagicIn v)
            {
                if (_A.x < 1.5 || _A.x > 3.5) return QuadVert(v);
                if (_A.x > 2.5) return GroundVert(v);
                // curtain: the mesh is a tube of radius 1 and height 1
                float up = v.pos.y * _B.z * 1.45 - 0.02; float3 q = float3(v.pos.x * (_B.x + _B.y * up), up, v.pos.z * (_B.x + _B.y * up));
                MagicOut o; o.os = q; o.ws = TransformObjectToWorld(q); o.pos = Closer(o.ws, 0.03); o.normal = TransformObjectToWorldNormal(float3(v.pos.x, 0, v.pos.z)); o.p = 0; o.uv = v.uv; return o;
            }

            // a mass of fire: F = thickness (0 at the edge), trou = hollows inside, chaud = heart. The edge lets the ground through.
            float4 masse(float F, float trou, float chaud, float px)
            {
                float s = max(px, .014);
                float3 c = ROUGE; c = lerp(c, ORANGE, pas(F - .024, s)); c = lerp(c, JAUNE, pas(F - .066, s * 1.3));
                c = lerp(c, ORANGE, pas(trou, s * 1.8)); c = lerp(c, ROUGE, pas(trou - .10, s * 1.8)); c = lerp(c, BRUN, pas(trou - .20, s * 1.8));
                c = lerp(c, PALE, pas(chaud, s * 2)); c = lerp(c, BLANC, pas(chaud - .11, s * 2));
                return float4(c, pas(F, s) * lerp(.62, 1, smoothstep(0, .07, F)));
            }

            float4 ruban(float2 p, float t, float T, float px, float cote)
            {
                float4 c = 0; float R = .43 * smoothstep(-.02, .07, T), L = min(1.6, .4 + T * 9), s = -p.x + .12, k = saturate(s / L);
                for (int i = 0; i < 2; i++)
                {
                    float ph = s * 4.4 - t * 19 + i * 3.1416, ray = R * 1.12 * pow(max(1 - k, 0), .55), z = cos(ph), y = ray * sin(ph) - .10 * k * sin(p.x * 3.2 + t * 17);
                    float dech = bruit(float2(s * 5 - t * 9, i * 9)), w = (.062 + .055 * dech) * smoothstep(.17, .36, k) * smoothstep(-.35, .1, dech) * pow(max(1 - k, 0), .7) * smoothstep(-.05, .75, z * cote);
                    float F = w - abs(p.y - y) / sqrt(1 + pow(ray * z * 4.4, 2)) - step(1, k) - step(s, 0);
                    if (w < .012) continue;
                    float3 a = cote > 0 ? lerp(ORANGE, JAUNE, pas(F - .016, px)) : lerp(BRUN, ROUGE, pas(F - .018, px));
                    c = lerp(c, float4(a, 1), pas(F, px));
                }
                return c;
            }

            float4 boule(float2 p, float3 e, float3 rd, float t, float T, float px)
            {
                float R = .43 * smoothstep(-.02, .07, T), k = saturate(-p.x / min(1.75, .45 + T * 9)), y = p.y + .10 * k * sin(p.x * 3.2 + t * 17);
                float tete = R - length(p), queue = p.x < .1 ? R * .94 * pow(max(1 - k, 0), .75) - abs(y) - step(1, k) : -9, s = uni(tete, queue, .16);
                float lueur = max(tete, queue * .8);
                float2 q = float2(p.x * 1.25 + t * 8.5, p.y * 2.3); q += .55 * float2(bruit(q * .9 + 7), bruit(q * .9 + 31));
                float n = bruit(q * 1.25) * .72 + bruit(q * 2.7 + 11) * .28, F = s + lerp(.075, .46, smoothstep(.05, 1, k)) * n - .05 * k;
                float2 w = q * float2(1.05, 1.5) + 40; float m = bruit(w) + .35 * bruit(w * 2.1), bas = -y / max(R * pow(max(1 - k, 0), .75), .04);
                float4 c = masse(F, max((m - .20) * .55, (bas - .42 + .5 * n) * .42), (F - .27) * .8 - .3 * k, px);
                c.a *= 1 - .35 * smoothstep(.55, 1, k);
                // the head: a true sphere, its heart inside, a crust of fire turning over it
                float b = dot(e, rd), pres = sqrt(max(dot(e, e) - b * b, 0)), Rs = max(R * .97, 1e-3), disc = Rs * Rs - pres * pres;
                if (disc > 0)
                {
                    float3 N = (e + rd * (-b - sqrt(disc))) / Rs, ax = normalize(float3(-.30, .62, 0) - rd * .75), ux = normalize(cross(ax, float3(0, 1, .2))), uz = cross(ax, ux);
                    float la = dot(N, ax), lo = atan2(dot(N, uz), dot(N, ux)), g = bruit3(N * 2.4 + float3(t * 2.5, 0, t)), sp = sin(lo * 2 + la * 6.5 + t * 21 + g * 1.5) + .35 * g;
                    float jour = dot(N, normalize(float3(.35, .85, 0) - rd * .55)), r = pres / Rs, croute = min(sp - .28, (r - .36) * 5), e2 = max(px * 7, .10);
                    float3 f = JAUNE; f = lerp(f, ORANGE, pas(.05 - jour + .25 * g, e2)); f = lerp(f, PALE, pas(.60 - r + .10 * g, e2)); f = lerp(f, BLANC, pas(.42 - r + .08 * g, e2));
                    f = lerp(f, ORANGE, pas(croute + .20, e2)); float3 cr = lerp(ORANGE, JAUNE, pas(jour - .80, e2)); cr = lerp(cr, ROUGE, pas(.55 - jour, e2)); cr = lerp(cr, BRUN, pas(.16 - jour, e2)); f = lerp(f, cr, pas(croute, e2));
                    c = lerp(c, float4(f, 1), pas(1 - r, e2 * .5) * (1 - smoothstep(0, .06, k - .12 + .08 * g)));
                }
                float h = .30 * exp(min(lueur, 0) / .15) * (1 - c.a) * smoothstep(0, .2, .95 - abs(p.y)) * smoothstep(0, .3, p.x + 2.1) * smoothstep(0, .2, .9 - p.x);
                return float4(c.rgb * c.a + float3(1, .20, .03) * h, c.a);
            }

            float4 rideau(float3 P, float3 eye, float t, float x, float px)
            {
                float v = P.y, rl = _B.x + _B.y * v, fond = _C.y; if (v < -.02 || rl < .01) return 0;
                float2 n = normalize(P.xz), ro = eye.xz - P.xz; if (dot(n, ro) * fond > 0) return 0;
                float th = atan2(P.z, P.x), devant = .5 + .5 * dot(n, normalize(eye.xz)), nb = _B.w, gr = _C.x, H = _B.z;
                float haut = H * (fond > 0 ? lerp(1, .40, smoothstep(.25, .85, devant)) : _C.z * smoothstep(.42, .72, devant) + .001);
                float u = (th / 6.28318 + .5) * nb, larg = 6.28318 * _B.x / nb, F = -9;
                float2 q = float2(u * 1.1, v * 2.6 - t * 6.5 + gr); float n1 = bruit(q), n2 = bruit(q * 2.1 + 9);
                for (int i = -2; i <= 2; i++)
                {
                    float id = Mod(floor(u) + i, nb), h = haut * (.55 + .65 * h1(id + gr)), c = floor(u) + i + .5 + .5 * (h1(id * 3 + gr) - .5), k = saturate(v / h), sens = h1(id + gr + 4) > .5 ? 1 : -1;
                    float du = (u - c) * larg - sens * h * (.30 * k * k - .13 * sin(k * 5 - t * 13 + id)) - .08 * n1 * (.3 + k);
                    float w = larg * .74 * pow(max(1 - k, 0), .85) * (1 - .30 * exp(-k * 9)) * smoothstep(.10, .22, h + _D.x); F = uni(F, (w - abs(du)) * .8 - step(1, k), .07);
                }
                float age = smoothstep(.16, .56, x), lev = -.06 + haut * 1.05 * pow(age, 1.5);
                F += .10 * n1 * (1 - .75 * age) + .05 * n2 * (1 - age) - .24 * age * age; F = min(F, (v - lev) * .7 + .10 * n1);
                float bas = v / haut, trou = min((n1 * .8 + n2 * .5 * (1 - age) + .55 * bas - .42 + .15 * age) * .42, F * 1.4 - .05), chaud = (F - .10 - .16 * bas - .30 * age) * .9;
                F -= .32 * pow(smoothstep(.30, .62, x), 1.6) + .22 * (1 - smoothstep(.12, .42, abs(dot(n, normalize(ro)))));
                float4 c = masse(F, trou, chaud, px); if (fond > 0) c.rgb *= float3(1, .86, .8);
                return float4(c.rgb * c.a, c.a);
            }

            // sheet of fire flat on the ground: it runs to the exact edge of the damage (RD) and empties from its centre
            float4 nappe(float2 p, float t, float x, float RD, float px)
            {
                float r = length(p), R = RD * (1 - exp(-x / .055)), nb = 13, a = atan2(p.y, p.x) / 6.28318 + .5, F = -9; float2 dir = p / max(r, .001) * smoothstep(0, .35, r);
                float n = bruit(dir * 2.6 + float2(2, r * 2.6 - t * 6)), n2 = bruit(dir * 5.5 + float2(8, r * 4 - t * 9)), u = a * nb + .5 * (r - .5) + .22 * n;
                for (int i = -1; i <= 1; i++)
                {
                    float id = Mod(floor(u) + i, nb), L = max(R, .01) * (.80 + .20 * h1(id + 70)), k = r / L, c = floor(u) + i + .5 + .4 * (h1(id + 80) - .5) + .35 * k * k * (h1(id + 90) - .3);
                    F = uni(F, (.80 * pow(max(1 - k, 0), .7) - abs(u - c)) * 6.28318 * max(r, .12) / nb * .9 - step(1, k), .05);
                }
                F = uni(F, .42 * R - r, .12); float part = smoothstep(.03, .30, x);
                F = min(F, (r - RD * 1.02 * part) * .8 + .16 * n + .04 * n2 + .05) - .15 * smoothstep(.12, .36, x);
                float4 c = masse(F, (n * .7 + n2 * .5 - .12 + .3 * part) * .35, .12 - r * .22 - x * 1.2, px); return float4(c.rgb * c.a, c.a);
            }
            // embers of a burning patch (a trail, a carpet): low tongues that come and go, up to the exact radius
            float4 tapis(float2 p, float t, float RD, float seed, float px)
            {
                float r = length(p) / RD; float2 q = p * 2.2 + seed; float n = bruit(q + float2(0, t * .9)) + .5 * bruit(q * 2.3 - t * 1.3), F = (n * .5 + .16 - .55 * smoothstep(.55, 1, r)) * .35 - step(1, r);
                float4 c = masse(F, .10 - F * 1.2, F - .10, px); float g = .30 * smoothstep(1, .3, r) * (1 - c.a); return float4(c.rgb * c.a + float3(1, .16, .02) * g, c.a);
            }

            float4 souffle(float2 p, float3 e, float3 rd, float x, float px)
            {
                float R = .28 + .34 * (1 - exp(-x / .04)), u = smoothstep(.035, .115, x), b = dot(e, rd), pres2 = dot(e, e) - b * b, d = R * R - pres2; if (d < 0) return 0;
                float3 N = (e + rd * (-b - sqrt(d))) / R; float g = bruit3(N * 2.2 + float3(0, -x * 9, 3)), g2 = bruit3(N * 4.6 + float3(0, -x * 12, 7)), r = sqrt(max(pres2, 0)) / R, F = (1 - r) * R + .30 * g + .12 * g2 - .02 - .95 * u * (1 - .55 * r);
                float4 c = masse(F, (g + .5 * g2 - .1 - N.y * .35) * .5, (.55 - r + .4 * g - 1.6 * u) * .5, px); return float4(c.rgb * c.a, c.a);
            }

            // powder: white at first, then the crust turns to soot, fire left in the folds; at last it tears
            float4 poudre(float2 p, float3 e, float3 rd, float x, float seed, float px)
            {
                float R = .24 + .50 * (1 - exp(-x / .042)), b = dot(e, rd), pres2 = dot(e, e) - b * b, d = R * R - pres2; if (d < 0) return 0;
                float3 N = (e + rd * (-b - sqrt(d))) / R, q = N * 2.1 + float3(seed, -x * 2.2, 3); float g = bruit3(q), g2 = bruit3(N * 4.8 + float3(seed, -x * 3, 7)), r = sqrt(max(pres2, 0)) / R;
                float tear = smoothstep(.17, .46, x), F = (1 - r) * R * 1.35 + .22 * g + .13 * g2 - .10 - 1.0 * tear * (1 - .45 * r), fold = g + .55 * g2;
                float4 c = masse(F, -.2, .62 - r + .3 * g - x * 7, px); // still all fire
                float black = smoothstep(-.12, .12, x * 7.5 - .55 + .45 * (r - .5) + .9 * fold), up = smoothstep(-.55, .95, N.y + .55 * fold);
                float3 soot = lerp(float3(.020, .014, .026), float3(.155, .125, .150), up); soot = lerp(soot, ROUGE * .9, smoothstep(-.12, -.34, fold) * (1 - smoothstep(.16, .34, x)));
                c.rgb = lerp(c.rgb, soot, black); c.a *= lerp(1, .93, black); return float4(c.rgb * c.a, c.a);
            }

            // the jet: narrow where it leaves the body, full at a third of its way, torn at its end. s = metres from its mouth
            float4 jet(float2 p, float t, float T, float L, float W, float px)
            {
                float s = p.x + L * .5, k = saturate(s / (L * smoothstep(-.02, .10, T) + .01)); float2 q = float2(s * 1.5 - t * 15, p.y * 2.6); float n = bruit(q) * .72 + bruit(q * 2.2 + 9) * .28;
                float w = W * lerp(.30, .92, smoothstep(0, .40, k)) * pow(max(1 - k, 0), .5), y = p.y + .07 * k * sin(s * 5 - t * 21), F = min(w - abs(y) + (.04 + .26 * k) * n, s * .8) - step(1, k);
                float g = bruit(q * float2(1.3, 1.9) + 40); float4 c = masse(F, (g - .10 - .35 * (1 - k)) * .5, (F - .16) * .9 + .10 - .42 * k, px); return float4(c.rgb * c.a, c.a);
            }

            float4 frag(MagicOut i) : SV_Target
            {
                float t = floor(_A.y * 18 + .001) / 18, x = _A.z; int mode = (int)(_A.x + .5);
                float3 O = UNITY_MATRIX_M._m03_m13_m23, X = normalize(_D.xyz + float3(1e-5, 0, 0)), Z = cross(X, float3(0, 1, 0)); float4 c = 0;
                if (mode == 2) { float s = ObjectSize().x; float3 eye = TransformWorldToObject(_WorldSpaceCameraPos); c = rideau(i.os, eye, t, x, Pixel(float2(atan2(i.os.z, abs(i.os.x)) * _B.x, i.os.y))); }
                else if (mode == 3) c = nappe(i.p, t, x, _B.x, Pixel(i.p));
                else if (mode == 7) c = jet(i.p, t, x, _B.y, _B.z, Pixel(i.p));
                else if (mode == 6) c = tapis(i.p, _A.y, _B.x, _C.x, Pixel(i.p));
                else
                {
                    float2 p = i.p / _B.x; float m = Pixel(p); float3 rd = normalize(i.ws - _WorldSpaceCameraPos), e = (_WorldSpaceCameraPos - O) / _B.x;
                    e = float3(dot(e, X), e.y, dot(e, Z)); rd = float3(dot(rd, X), rd.y, dot(rd, Z));
                    if (mode == 0) c = boule(p, e, rd, t, _A.z, m);
                    else if (mode == 1) { c = ruban(p, t, _A.z, max(m, .012), _C.x); c.rgb *= c.a; }
                    else if (mode == 4) c = souffle(p, e, rd, x, m);
                    else if (mode == 8) c = poudre(p, e, rd, x, _A.y, m);
                    else
                    {   // the star of the shock: one or two images
                        float a2 = atan2(p.y, p.x), d = length(p) - .22 - .70 * pow(abs(cos(a2 * 2.5 + _C.x)), 22) * (.6 + .4 * sin(a2 * 2 + 1)); float a = pas(-d, max(m, .02)) ;
                        c = float4(BLANC * a + float3(1, .5, .12) * .35 * exp(-max(d, 0) / .12) * (1 - a) * smoothstep(1.2, .8, length(p)), a);
                    }
                }
                return c * _A.w;
            }
            ENDHLSL
        }
    }
}
