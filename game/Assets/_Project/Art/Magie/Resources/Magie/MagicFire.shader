// Fire in layered masses (style validated on docs/art/magie/sorts/boule-animee.png, same formulas): a ball with its tail, curtains of flames
// standing on a real cone (the back wall passes behind the body, the front one is low), a sheet running on the ground, a burst.
// _A: mode (0 ball, 1 ribbon round the tail, 2 curtain, 3 ground, 4 burst, 5 star), time of the drawing, age, strength
//     7 jet (_B.y length, _B.z half width), 8 ball of powder: it swells, then blackens from its crust in (_A.y = seed, size in _B.x)
//     9 crescent spinning flat (_B.x size, _B.y angle, _C.x dark crust), 10 tongue (_B.y length, _B.z half width, _C.x 0 = pointed at its end, 1 = tied to a ball, _C.y seed, _C.z worn 0-1, _D.w burnt: red under the soot)
//     11 hearth: flames standing on what burns (_B.y height, _B.z half width, _C.y seed, _C.z worn 0-1)
// Marks of the cards on a ball (mode 0), all zero = the plain ball: _B.y dark crust, _B.z five embers, _B.w beat | _C.x tail cut short, _C.y firm, _C.z heavy, _C.w pale (also 9 and 10)
//     | _E.xyz where it aims (world), w = white-hot point 0-1
// _A.x + 0.25 = thinned over the characters (_MagicBodies: feet, w = what one layer may show over them)
//     | _D.y flattened (> 0 against a wall, < 0 against the ground), _D.w turn of the embers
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
            #pragma multi_compile_instancing
            #pragma target 4.5
            #include "Magic.hlsl"

            float4 _MagicBodies[4];
            // 1 = clear of everyone, down to the share left over a character. Distance on the screen, in metres, to the line from the feet to the head
            float voile(float3 ws)
            {
                float3 rd = normalize(ws - _WorldSpaceCameraPos); float k = 1;
                for (int i = 0; i < 4; i++)
                {
                    if (_MagicBodies[i].w > .999) continue;
                    float3 a = _MagicBodies[i].xyz + float3(0, .2, 0) - _WorldSpaceCameraPos, b = float3(0, 1.3, 0); a -= rd * dot(a, rd); b -= rd * dot(b, rd);
                    float d = length(a + b * saturate(-dot(a, b) / max(dot(b, b), 1e-4))); k = min(k, lerp(_MagicBodies[i].w, 1, smoothstep(.30, .72, d)));
                }
                return k;
            }

            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                if (_A.x < 1.5 || _A.x > 3.5 && abs(_A.x - 6) > .5) return QuadVert(v);
                if (_A.x > 2.5) return GroundVert(v);
                // curtain: the mesh is a tube of radius 1 and height 1
                float up = v.pos.y * _B.z * 1.45 - 0.02; float3 q = float3(v.pos.x * (_B.x + _B.y * up), up, v.pos.z * (_B.x + _B.y * up));
                MagicOut o; MAGIC_PASS(v, o); o.os = q; o.ws = TransformObjectToWorld(q); o.pos = Closer(o.ws, 0.03); o.normal = TransformObjectToWorldNormal(float3(v.pos.x, 0, v.pos.z)); o.p = 0; o.uv = v.uv; return o;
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

            // skin of one round ball of the head: crust of fire turning over a white heart. hollow = burnt black, light in its cracks; firm = smooth, one glint
            float4 peau(float3 e, float3 rd, float Rs, float3 N, float r, float t, float e2, float hollow, float beat, float firm, float seed, float ember, float4 look)
            {
                float3 ax = normalize(float3(-.30, .62, 0) - rd * .75), ux = normalize(cross(ax, float3(0, 1, .2))), uz = cross(ax, ux);
                float la = dot(N, ax), lo = atan2(dot(N, uz), dot(N, ux)) + seed, g = bruit3(N * 2.4 + float3(t * 2.5 + seed * 3, 0, t)), sp = sin(lo * 2 + la * 6.5 + t * 21 + g * 1.5) + .35 * g;
                float jour = dot(N, normalize(float3(.35, .85, 0) - rd * .55)), croute = min(sp - .28, (r - .36) * 5) - 9 * ember;
                float3 f = JAUNE; f = lerp(f, ORANGE, pas(.05 - jour + .25 * g, e2)); f = lerp(f, PALE, pas(.60 - .10 * ember - r + .10 * g, e2)); f = lerp(f, BLANC, pas(.42 - .16 * ember - r + .08 * g, e2));
                f = lerp(f, ORANGE, pas(croute + .20, e2)); float3 cr = lerp(ORANGE, JAUNE, pas(jour - .80, e2)); cr = lerp(cr, ROUGE, pas(.55 - jour, e2)); cr = lerp(cr, BRUN, pas(.16 - jour, e2)); f = lerp(f, cr, pas(croute, e2)); f = lerp(f, lerp(ORANGE, ROUGE, smoothstep(.80, .98, r)), ember * smoothstep(.48, .78, r + .16 * g)); // an ember: no crust, red at its edge
                if (firm > 0) { float3 l = lerp(BRUN * .7, ROUGE, smoothstep(-.20, .45, jour)); l = lerp(l, ORANGE, .8 * smoothstep(.62, .95, jour)); l = lerp(l, JAUNE, pas(.20 - abs(la + .25 * sin(lo * 2)), e2)); f = lerp(f, l, firm * (1 - .55 * ember)); /* a hard skin, one hot seam winding over it */ }
                if (hollow > 0)
                {
                    float w = .040 + .060 * beat, ridge = abs(bruit3(N * 2.1 + float3(seed * 5 + 3, 1.7, 5))); ridge = min(ridge, .05 + abs(bruit3(N * 3.7 + float3(9, seed * 3, 2))) * 1.3);
                    float3 noir = lerp(float3(.014, .009, .016), float3(.13, .085, .10), smoothstep(.05, .95, jour)) + ROUGE * .45 * smoothstep(.72, 1, r);
                    float3 feu = lerp(ORANGE, PALE, smoothstep(.02, .10, w - ridge) * (.35 + .65 * beat)) * (1 + .5 * beat); f = lerp(f, lerp(noir, feu, 1 - smoothstep(w, w + .035 + e2 * .5, ridge)), hollow);
                }
                if (firm > 0) f = lerp(f, lerp(JAUNE, PALE, hollow), firm * (1 - ember) * .8 * smoothstep(.93, .985, jour)); // the hot side of a hard round thing
                if (look.w > 0)
                {   // the heart of the fire stretched into a white-hot point that aims: the skin reddens around it, so it reads on any ball
                    float3 av = look.xyz - rd * dot(look.xyz, rd); av = av / max(length(av), .05); float u = dot(N, av), v = dot(N, cross(rd, av)) + .05 * sin(u * 7 - t * 19), k = saturate((u + .62) / 1.60);
                    float F = .60 * sqrt(k) * pow(1 - k, .9) - abs(v) + .07 * g * (.4 + k); float pr = 1 - hollow;
                    f = lerp(f, lerp(ROUGE, ORANGE, smoothstep(-.45, -.05, F + .12 * g)), look.w * .88 * pr); f = lerp(f, ORANGE, look.w * pas(F + .09, e2)); f = lerp(f, JAUNE, look.w * pas(F + .02, e2)); f = lerp(f, BLANC * 1.15, look.w * pas(F - .06, e2));
                }
                return float4(f, g);
            }

            float4 boule(float2 p, float3 e, float3 rd, float t, float T, float px)
            {
                float hollow = _B.y, five = _B.z, firm = _C.y, heavy = _C.z; float4 regard = float4(dot(_E.xyz, normalize(float3(_D.x + 1e-5, 0, _D.z))), _E.y, dot(_E.xyz, normalize(float3(-_D.z, 0, _D.x + 1e-5))), _E.w);
                float R = .43 * smoothstep(-.02, .07, T), k0 = saturate(-p.x / min(1.75, .45 + T * 9)), k = saturate(k0 / (1 - .68 * _C.x)), y = p.y + .10 * k * sin(p.x * 3.2 + t * 17) - heavy * .16 * k * k;
                float tete = R - length(p); float2 at[5]; float big[5];
                if (five > 0)
                {   // five embers held together, always seen as five: they turn, drift apart and pull back
                    tete = R * .62 - length(p);
                    for (int i = 0; i < 5; i++) { float a = _D.w + i * 1.5708 + .5 * h1(i + 9), far = i == 4 ? R * .16 : R * (.74 + .15 * sin(t * 10 + i * 2.1)); big[i] = R * (i == 4 ? .56 : .44 + .16 * h1(i + 3)); at[i] = far * float2(cos(a), sin(a)); tete = max(tete, big[i] - length(p - at[i])); }
                }
                float queue = p.x < .1 ? R * .94 * pow(max(1 - k, 0), .75) - abs(y) - step(1, k) : -9, s = uni(tete, queue, .16);
                float lueur = max(tete, queue * .8);
                float2 q = float2(p.x * 1.25 + t * 8.5, p.y * 2.3) * (1 - .36 * heavy); q += .55 * float2(bruit(q * .9 + 7), bruit(q * .9 + 31));
                float n = bruit(q * 1.25) * .72 + bruit(q * 2.7 + 11) * .28, F = s + lerp(.075 * (1 - .7 * firm) + .13 * heavy * saturate(p.y / R + .3), .46, smoothstep(.05, 1, k)) * n - .05 * k;
                float2 w = q * float2(1.05, 1.5) + 40; float m = bruit(w) + .35 * bruit(w * 2.1), bas = -y / max(R * pow(max(1 - k, 0), .75), .04);
                float4 c = masse(F, max((m - .20) * .55, (bas - .42 + .5 * n) * .42) + .07 * five * smoothstep(.25, .05, k), (F - .27) * .8 - .3 * k, px);
                c.a *= 1 - .35 * smoothstep(.55, 1, k); c.rgb *= lerp(1, float3(.85, .32, .20), hollow * smoothstep(.02, .30, k)); c.rgb = lerp(c.rgb, float3(.085, .018, .014), hollow * .85 * smoothstep(.10, .60, k + .35 * n)); // a burnt ball drags soot
                // the head: a true sphere, its heart inside, a crust of fire turning over it
                float b = dot(e, rd), pres = sqrt(max(dot(e, e) - b * b, 0)), Rs = max(R * .97, 1e-3), disc = Rs * Rs - pres * pres;
                if (five > 0)
                {
                    float3 U = normalize(cross(rd, float3(1, 0, 0))); U *= U.y < 0 ? -1 : 1; float near = 1e6;
                    for (int j = 0; j < 5; j++)
                    {
                        float3 ej = e - float3(at[j].x, 0, 0) - U * at[j].y - (j == 4 ? rd * (-.35 * R) : 0); float bj = dot(ej, rd), rj = sqrt(max(dot(ej, ej) - bj * bj, 0)), Rj = max(big[j], 1e-3), dj = Rj * Rj - rj * rj;
                        if (dj <= 0) continue; float z = -bj - sqrt(dj); if (z > near) continue; near = z;
                        float3 N = (ej + rd * z) / Rj; float r = rj / Rj, e2 = max(px * 7, .12); float4 f = peau(ej, rd, Rj, N, r, t, e2, hollow, _B.w, firm, j * 1.7, 1, j == 4 ? regard : 0);
                        f.rgb = lerp(f.rgb, BRUN * .7, smoothstep(.80, 1, r) * .55 * smoothstep(.2, -.5, dot(normalize(p - at[j] + 1e-4), normalize(at[j] + 1e-4)))); // dark where they touch
                        float leche = (1 - .7 * hollow) * (1 - .75 * firm) * (j == 4 ? .35 : 1) * smoothstep(.10, .34, bruit(q * 1.5 + 60 + j * 5) + .22 * r); // the flame runs between them and licks over them
                        c = lerp(c, float4(f.rgb, 1), pas(1 - r - .20 * saturate(f.a) * (1 - hollow), e2 * .5) * (1 - leche));
                    }
                }
                else if (disc > 0)
                {
                    float3 N = (e + rd * (-b - sqrt(disc))) / Rs; float r = pres / Rs, e2 = max(px * 7, .10); float4 f = peau(e, rd, Rs, N, r, t, e2, hollow, _B.w, firm, 0, 0, regard);
                    c = lerp(c, float4(f.rgb, 1), pas(1 - r, e2 * .5) * (1 - smoothstep(0, .06, k0 - .12 + .08 * f.a - .5 * max(hollow, firm))));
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

            // a crescent spinning flat: its belly at the angle a, two horns, the fire they leave behind them on the round
            float4 croissant(float2 p, float t, float T, float a, float hollow, float px)
            {
                float R = .86 * smoothstep(-.02, .10, T), r = length(p); float2 d = float2(cos(a), sin(a)), q = float2(dot(p, d), dot(p, float2(-d.y, d.x)));
                float n = bruit(q * 2.6 + t * 3) * .7 + bruit(q * 5.5 - t * 4) * .3, F = min(R - r, length(q + float2(.50 * R, 0)) - .80 * R) + .06 * n;
                float lag = Mod(-atan2(q.y, q.x), 6.28318), u = saturate((lag - 1.5) / 1.5), w = .13 * R * pow(1 - u, .8) * smoothstep(1.2, 1.7, lag); // it turns toward +y: what trails is behind
                F = max(F, (w - abs(r - R * (.86 - .10 * u)) + .10 * n * (.4 + u) - step(1, u)) * .9);
                float4 c = masse(F, (n - .22) * .4 + .10 * u, (F - .13) * .9, px); c.rgb = lerp(c.rgb, lerp(float3(.03, .018, .028), ORANGE, smoothstep(.10, .02, abs(n)) * .9), hollow * smoothstep(.04, .10, F)); return float4(c.rgb * c.a, c.a);
            }

            // a tongue of fire along x, s = metres from its root
            float4 langue(float2 p, float t, float T, float L, float W, float tied, float seed, float worn, float hollow, float px)
            {
                float s = p.x + L * .5, k = saturate(s / L); float2 q = float2(s * 1.9 - t * (tied > .5 ? -5 : 9) + seed * 7, p.y * 3.2 + seed * 3); float n = bruit(q) * .7 + bruit(q * 2.3 + 9) * .3;
                float w = tied > .5 ? lerp(.62, 1, k) * smoothstep(0, .16, k - worn + .10 * n) * sqrt(saturate((1 - k) * 9)) : pow(max(1 - k, 0), .75) * smoothstep(-.1, .1, k);
                float y = p.y + W * (tied > .5 ? .55 * sin(k * 9 + t * 13 + seed) * (1 - k) : 1.0 * k * k * sin(t * 15 + seed) + .35 * k * sin(k * 8 - t * 22)), F = W * w - abs(y) + W * (.45 + .4 * k) * n - step(1, k) - step(s, 0) - .5 * W * worn;
                float4 c = masse(F, (bruit(q * 1.4 + 40) - .22) * .5, F - .11 - .06 * tied, px); c.rgb *= lerp(1, float3(.80, .26, .16), hollow); return float4(c.rgb * c.a, c.a);
            }

            // a hearth: flames standing on what burns, seen from the front. H = height, W = half width (m), worn 0-1 = dying
            float4 foyer(float2 p, float t, float H, float W, float seed, float worn, float px)
            {
                float s = p.y + H * .5, F = -9; float2 q = float2(p.x * 2.1 + seed * 3.7, s * 1.9 - t * 4.6); float n = bruit(q) * .7 + bruit(q * 2.2 + 9) * .3;
                for (int i = 0; i < 5; i++)
                {
                    float id = i + seed * 5.3, h = H * (.48 + .48 * h1(id + 2)) * (.76 + .24 * sin(t * (7 + 3 * h1(id)) + id * 2.4)) * (1 - .6 * worn), k = saturate(s / h);
                    float x = p.x - W * ((i - 2) * .37 + .16 * (h1(id + 5) - .5)) - W * .30 * k * k * sin(t * 9 + id * 1.7) - W * .12 * k * sin(k * 7 - t * 15 + id);
                    F = uni(F, W * .34 * pow(max(1 - k, 0), .8) - abs(x) - step(1, k), .09);
                }
                F += (.05 + .10 * saturate(s / H)) * n * 1.2 - .20 * worn; F = min(F, s * .9 + .05 + .06 * n);
                float4 c = masse(F, (bruit(q * 1.5 + 40) - .20) * .45, F - .115 - .10 * saturate(s / H), px); return float4(c.rgb * c.a, c.a);
            }

            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float t = floor(_A.y * 18 + .001) / 18, x = _A.z; int mode = (int)(_A.x + .5);
                float3 O = UNITY_MATRIX_M._m03_m13_m23, X = normalize(float3(_D.x + 1e-5, 0, _D.z)), Z = cross(X, float3(0, 1, 0)); float4 c = 0;
                if (mode == 2) { float s = ObjectSize().x; float3 eye = TransformWorldToObject(_WorldSpaceCameraPos); c = rideau(i.os, eye, t, x, Pixel(float2(atan2(i.os.z, abs(i.os.x)) * _B.x, i.os.y))); }
                else if (mode == 3) c = nappe(i.p, t, x, _B.x, Pixel(i.p));
                else if (mode == 7) c = jet(i.p, t, x, _B.y, _B.z, Pixel(i.p));
                else if (mode == 9) c = croissant(i.p / _B.x, t, x, _B.y, _C.x, Pixel(i.p / _B.x));
                else if (mode == 10) c = langue(i.p / _B.x, t, x, _B.y / _B.x, _B.z / _B.x, _C.x, _C.y, _C.z, _D.w, Pixel(i.p / _B.x));
                else if (mode == 11) c = foyer(i.p, t, _B.y, _B.z, _C.y, _C.z, Pixel(i.p));
                else if (mode == 6) c = tapis(i.p, _A.y, _B.x, _C.x, Pixel(i.p));
                else
                {
                    float2 p = i.p / _B.x; float m = Pixel(p); float3 rd = normalize(i.ws - _WorldSpaceCameraPos), e = (_WorldSpaceCameraPos - O) / _B.x;
                    e = float3(dot(e, X), e.y, dot(e, Z)); rd = float3(dot(rd, X), rd.y, dot(rd, Z));
                    if (mode == 0 && abs(_D.y) > .001) { float2 f = float2(1 - .45 * _D.y, 1 + .45 * _D.y); p /= f; e.xy /= f; rd.xy /= f; rd = normalize(rd); }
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
                if ((mode == 0 || mode > 8) && _C.w > 0) { c.rgb = lerp(c.rgb, dot(c.rgb, float3(.45, .45, .1)) * float3(1.15, .70, .50) + .12 * c.a, .72 * _C.w); c *= 1 - .36 * _C.w; } // the ghost of a fire: ash rose, seen through
                if (frac(_A.x) > .1) c *= voile(i.ws);
                return c * _A.w;
            }
            ENDHLSL
        }
    }
}
