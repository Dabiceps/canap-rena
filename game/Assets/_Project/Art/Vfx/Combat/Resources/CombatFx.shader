// Every combat effect in one draw call: each quad carries the number of its shape, and the shape is painted here from noise.
// No outline, no flat tint: soft gradients and torn edges that let the ground through. Matter (blood, dust, chips) takes the light of the
// scene; energy (sparks, blades, embers) adds its own. Premultiplied output: alpha 0 = pure light, alpha 1 = pure matter.
// The numbers of the shapes are those of FxShape.cs.
Shader "CanapRena/Vfx/Combat"
{
    Properties
    {
        [HideInInspector] _Bias ("Depth offset", Float) = 0
        _Under ("Under the characters: 6, no matter: 8", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "CombatFx"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off ZTest LEqual
            Offset [_Bias], [_Bias]
            Stencil { Ref 64 ReadMask 64 Comp [_Under] }
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "OnGround.hlsl"

            float4 _StreetSky, _StreetBounce;
            CBUFFER_START(UnityPerMaterial)
                float _Bias, _Under;
            CBUFFER_END

            struct Attributes
            {
                float3 pos : POSITION;
                float4 a : TEXCOORD0;  // uv, shape, seed
                float4 b : TEXCOORD1;  // age 0-1, alpha, own light 0-1, length / width
                float4 c : TEXCOORD2;  // main colour (linear), share of the light of the scene
                float4 d : TEXCOORD3;  // second colour (linear), free number of the shape
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float2 id : TEXCOORD1;
                float4 b : TEXCOORD2;
                float3 c : TEXCOORD3;
                float4 d : TEXCOORD4;
            };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 ws = i.pos; // the mesh is in world space
                o.pos = _Bias < 0 ? OverRelief(ws) : TransformWorldToHClip(ws);
                o.uv = i.a.xy; o.id = i.a.zw; o.b = i.b;
                float3 light = 1;
                if (i.c.w > 0.001)
                {
                    float3 around = _StreetSky.rgb * 0.8 + _StreetBounce.rgb * 0.2;
                    if (dot(around, 1) < 0.001) around = SampleSH(float3(0, 1, 0));
                    Light sun = GetMainLight(TransformWorldToShadowCoord(ws));
                    float3 lit = around + sun.color * (sun.shadowAttenuation * 0.62);
                    #if defined(_ADDITIONAL_LIGHTS)
                    uint n = GetAdditionalLightsCount();
                    float3 lamps = 0;
                    for (uint l = 0; l < n; l++) { Light p = GetAdditionalLight(l, ws); lamps += p.color * p.distanceAttenuation; }
                    lit += 0.45 * lamps / (1 + dot(lamps, 0.22));
                    #endif
                    light = lerp(1, lit, i.c.w);
                }
                o.c = i.c.rgb * light;
                o.d = float4(i.d.rgb * light, i.d.w);
                return o;
            }

            float H1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            float H2(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13 + p.y); }
            float N2(float2 p)
            {
                float2 i = floor(p), f = p - i; f = f * f * (3 - 2 * f);
                i += 97.0;
                return lerp(lerp(H2(i), H2(i + float2(1, 0)), f.x), lerp(H2(i + float2(0, 1)), H2(i + 1), f.x), f.y);
            }
            float F2(float2 p) { return N2(p) * 0.55 + N2(p * 2.07 + 11.3) * 0.29 + N2(p * 4.3 + 5.7) * 0.16; }

            // The light on a thick liquid: dark under, clear on the upper side, one small wet point.
            float3 Wet(float3 c, float3 deep, float n, float tip) { return lerp(deep, c, saturate(n * 0.6 + 0.5)) + tip * 0.45; }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.uv;
                int shape = (int)(i.id.x + 0.5);
                float seed = i.id.y * 57.0, age = i.b.x, fade = i.b.y, own = i.b.z, len = max(i.b.w, 0.01), k = i.d.w;
                float3 c = i.c, e = i.d.rgb, col = c;
                float a = 0;

                [branch] if (shape == 0) // glow
                {
                    float r = saturate(1 - length(p)); a = r * r * (0.6 + 0.4 * r);
                    col = lerp(c, e, r * r);
                }
                else if (shape == 1) // spark: a hair of light, its head in front
                {
                    float x = p.x * 0.5 + 0.5, w = 0.12 + 0.8 * x * x;
                    w *= smoothstep(1, 0.86, x);
                    float d = abs(p.y) / max(w, 0.02);
                    a = smoothstep(1, 0.15, d) * smoothstep(0, 0.35, x);
                    col = lerp(c, e, smoothstep(0.75, 0.1, d) * x);
                }
                else if (shape == 2) // cut: a lens drawn from one end to the other, that opens then thins out
                {
                    float n = N2(float2(p.x * 5 + seed, seed)) - 0.5;
                    float body = pow(saturate(1 - p.x * p.x), 1.35);
                    float open = lerp(1, 0.12, smoothstep(0.1, 1, age));
                    float bow = p.y + k * (p.x * p.x - 0.35);
                    float w = max(body * open * (0.72 + n * 0.5), 0.001), d = abs(bow) / w;
                    float drawn = smoothstep(-0.25, 0.1, lerp(-1.1, 1.4, saturate(age * 4.5 + 0.35)) - p.x);
                    float gone = smoothstep(-0.2, 0.35, p.x - lerp(-1.6, 0.9, saturate(age * 1.25 - 0.25)));
                    float inner = saturate(1 - d);
                    a = (inner * inner * (3 - 2 * inner) + exp(-d * 1.1) * 0.20 * body) * drawn * gone;
                    col = lerp(c, e, smoothstep(0.5, 0.0, d));
                }
                else if (shape == 3) // star: a few uneven strokes thrown from the contact, hollow as it ages
                {
                    float r = length(p), t = atan2(p.y, p.x);
                    float s = t * k / 6.28318, cell = floor(s), f = frac(s) - 0.5;
                    cell = fmod(cell + k * 2, k);
                    float reach = 0.32 + 0.68 * H1(cell + seed), lean = (H1(cell + seed + 9) - 0.5) * 0.5;
                    float wide = (0.42 - 0.40 * saturate(r / reach)) * (0.6 + 0.4 * H1(cell + seed + 4));
                    float d = abs(f + lean * 0.5) / max(wide, 0.01);
                    float ray = smoothstep(1, 0.3, d) * smoothstep(reach, reach * 0.55, r);
                    float heart = smoothstep(0.30, 0.04, r);
                    float hollow = smoothstep(age * 1.05 - 0.22, age * 1.05 + 0.06, r);
                    a = saturate(ray + heart) * hollow;
                    col = lerp(c, e, saturate(heart + ray * smoothstep(0.7, 0.1, r)));
                }
                else if (shape == 4) // drop: a bead with a tail
                {
                    float x = p.x * 0.5 + 0.5, w = lerp(0.06, 0.92, smoothstep(0, 0.72, x)) * sqrt(saturate(1 - pow(saturate((x - 0.62) / 0.38), 2)));
                    float n = p.y / max(w, 0.02);
                    a = smoothstep(1, 0.72, abs(n)) * smoothstep(0, 0.2, x);
                    col = Wet(c, e, n * 0.8 + 0.25, smoothstep(0.30, 0.05, length(float2((x - 0.74) * 2.2, n - 0.38))));
                }
                else if (shape == 5) // stain on the ground: a pool with fingers in the direction of the blow, small drops around, that dries
                {
                    float r = length(p), t = atan2(p.y, p.x);
                    float2 dir = float2(cos(t), sin(t));
                    float push = 0.5 + 0.5 * dir.x;
                    float fingers = N2(dir * 3.1 + seed) * 0.65 + N2(dir * 7.0 + seed + 3.1) * 0.35;
                    float edge = 0.32 + 0.17 * push * k + (fingers - 0.42) * (0.55 + 0.45 * push * k);
                    float pool = smoothstep(edge + 0.05, edge - 0.09, r);
                    float2 g = p * 5.5 + seed, gi = floor(g);
                    float2 at = float2(H2(gi + 3.7), H2(gi + 19.1)) * 0.5 + 0.25;
                    float size = 0.30 * H2(gi + 41.3) * smoothstep(1.0, 0.45, r) * step(0.45, H2(gi + 71.9) + push * 0.18 * k);
                    float dots = smoothstep(size, size * 0.55, length(frac(g) - at));
                    a = saturate(max(pool, dots * step(0.02, size)));
                    float dry = smoothstep(0.05, 0.6, age);
                    float gone = smoothstep(0.62, 1, age), tex = F2(p * 5 + seed);
                    a *= smoothstep(gone * 1.25 - 0.25, gone * 1.25 + 0.05, tex) * lerp(0.96, 0.72, dry);
                    float rim = smoothstep(edge - 0.02, edge - 0.22, r);
                    col = lerp(lerp(e, c, 0.35 + 0.65 * rim), e, dry * 0.75) * (0.85 + 0.3 * tex);
                    float wet = smoothstep(0.62, 0.74, N2(p * 4 + seed + 7)) * rim * (1 - dry);
                    col += wet * 0.10;
                }
                else if (shape == 6) // dust: a lump of soft cloud, light on top, eaten by holes
                {
                    float2 q = p * 1.35 + seed;
                    float n = F2(q + float2(0, -age * 0.35)), d = length(p) + (n - 0.5) * 0.85;
                    a = smoothstep(0.90, 0.38, d);
                    float hole = F2(q * 1.7 + 31);
                    a *= smoothstep(age * 1.15 - 0.42, age * 1.15 + 0.12, hole + 0.12);
                    col = lerp(e, c, saturate(p.y * 0.75 + 0.68 + (n - 0.5) * 1.1));
                }
                else if (shape == 7) // ring on the ground: a torn wave, soft inside, clean outside
                {
                    float r = length(p), t = atan2(p.y, p.x);
                    float2 dir = float2(cos(t), sin(t));
                    float n = N2(dir * 2.6 + seed) * 0.6 + N2(dir * 6.5 + seed) * 0.4;
                    float R = 0.86 + (n - 0.5) * 0.10, w = lerp(0.20, 0.05, age);
                    float band = smoothstep(R + 0.025, R - 0.015, r) * smoothstep(R - w, R - w * 0.25, r);
                    float inside = smoothstep(R, R - 0.02, r) * pow(saturate(r / R), 5) * 0.28 * (1 - age);
                    float torn = smoothstep(age * 1.1 - 0.35, age * 1.1 + 0.1, n);
                    a = (band * torn + inside);
                    col = lerp(c, e, band * (1 - age) * 0.8);
                }
                else if (shape == 8) // crown: tongues of energy standing on a circle (x turns around, y goes up)
                {
                    float t = p.x * 6.28318, y = p.y;
                    float2 dir = float2(cos(t), sin(t));
                    float n = N2(dir * 2.4 + seed + float2(0, -age * 1.6)) * 0.55 + N2(dir * 6.2 + seed + float2(0, y * 1.1 - age * 3)) * 0.45;
                    float h = 0.12 + 1.5 * n * n, d = y / max(h, 0.05);
                    float torn = smoothstep(age * 1.15 - 0.30, age * 1.15 + 0.12, n + 0.15);
                    a = smoothstep(1, 0.45, d) * lerp(1, 0.55, saturate(d)) * smoothstep(0, 0.10, y + 0.02) * torn;
                    col = lerp(e, c, smoothstep(0.05, 0.7, d));
                }
                else if (shape == 9) // trail of a blade: x = 0 old, 1 new; y = 0 hilt, 1 tip
                {
                    float x = saturate(p.x), y = saturate(p.y);
                    float hair = 0.72 + 0.55 * (N2(float2(y * 15 + seed, x * 1.3)) - 0.35);
                    float w = pow(y, 2.1) * smoothstep(1, 0.95, y);
                    a = (w * 0.62 * hair + smoothstep(0.80, 0.96, y) * smoothstep(1, 0.975, y) * 0.5) * x * x;
                    a *= smoothstep((1 - x) * 0.9 - 0.25, (1 - x) * 0.9 + 0.2, hair);
                    col = lerp(c, e, smoothstep(0.72, 0.97, y) * x);
                }
                else if (shape == 10) // thread of blood: a string that thins and breaks into beads
                {
                    float mid = (N2(float2(p.x * 2.2 + seed, seed)) - 0.5) * 0.9 * (1 - abs(p.x) * 0.4);
                    float bead = N2(float2(p.x * 4.5 + seed + 5, seed));
                    float w = (0.20 + 0.50 * bead * bead) * sqrt(saturate(1 - p.x * p.x)) * (0.55 + 0.45 * p.x * 0.8 + 0.2);
                    w *= smoothstep(age * 1.0 - 0.30, age * 1.0 + 0.08, bead + 0.05);
                    float n = (p.y - mid) / max(w, 0.01);
                    a = smoothstep(1, 0.66, abs(n)) * step(0.02, w);
                    col = Wet(c, e, n * 0.8 + 0.2, smoothstep(0.45, 0.1, abs(n - 0.45)) * smoothstep(0.55, 0.85, bead));
                }
                else if (shape == 11) // chip: a small broken stone, two faces
                {
                    float d = 0;
                    for (int s = 0; s < 5; s++) { float t = (s + 0.75 * H1(s + seed)) * 1.25664; d = max(d, dot(p, float2(cos(t), sin(t))) / (0.55 + 0.35 * H1(s + seed + 7))); }
                    a = smoothstep(1, 0.9, d);
                    col = lerp(e, c, step(0, p.y + p.x * 0.6 + (H1(seed) - 0.5) * 0.5));
                }
                else if (shape == 12) // wave of a parry: a thin moon facing the blow
                {
                    float r = length(p), front = p.x / max(r, 0.01);
                    float open = smoothstep(-0.15, 0.95, front);
                    float R = 0.88, w = (0.20 * open + 0.01) * lerp(1, 0.25, age);
                    float d = (R - r) / max(w, 0.004);
                    float line_ = smoothstep(-0.12, 0.10, d) * smoothstep(1, 0.1, d);
                    float veil = smoothstep(0, 0.1, d) * exp(-max(d, 0) * 0.55) * 0.20;
                    a = (line_ + veil) * open * (0.7 + 0.6 * N2(float2(atan2(p.y, p.x) * 4 + seed, seed)));
                    col = lerp(c, e, line_);
                }
                else if (shape == 13) // breath of air: a long soft hair
                {
                    float w = 0.75 * (1 - p.x * p.x) + 0.02;
                    float d = abs(p.y + 0.35 * (p.x * p.x - 0.4) * k) / w;
                    a = smoothstep(1, 0, d) * smoothstep(-1, -0.1, p.x) * smoothstep(1, 0.6, p.x);
                    a *= smoothstep(age * 1.5 - 1, age * 1.5, p.x * 0.5 + 0.5);
                    col = c;
                }
                else if (shape == 14) // scrape on an edge: x along it, y from inside (-1) to the void (1)
                {
                    float n = N2(float2(p.x * 9 * len + seed, p.y * 0.8 + seed));
                    float reach = (1 - p.x * p.x) * (0.45 + 0.75 * N2(float2(p.x * 5 * len + seed, 3)));
                    float y = (p.y + 1) * 0.5;                    // 1 = on the edge
                    float brush = smoothstep(1 - reach, 1 - reach * 0.35, y);
                    a = brush * lerp(0.35, 1, smoothstep(0.3, 0.7, n));
                    float line_ = smoothstep(0.80, 0.97, y) * (1 - p.x * p.x);
                    a = saturate(a + line_ * 0.9) * smoothstep(age * 1.3 - 0.75, age * 1.3 - 0.3, n);
                    col = lerp(c, e, line_);
                }
                else // 15, wake of a shot: x = 0 old, 1 new; y = -1..1
                {
                    float x = saturate(p.x), d = abs(p.y);
                    float n = 0.75 + 0.5 * (N2(float2(p.y * 4 + seed, x * 5)) - 0.5);
                    a = x * x * (exp(-d * d * 5) * 0.55 + smoothstep(0.32 * x, 0, d) * 0.55) * n * smoothstep(1, 0.7, d);
                    col = lerp(c, e, smoothstep(0.4, 0, d) * x);
                }

                a = saturate(a) * fade;
                clip(a - 0.003);
                return half4(col * a, a * (1 - own));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
