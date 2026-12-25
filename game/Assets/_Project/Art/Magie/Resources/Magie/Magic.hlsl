// Shared by the spell shaders. Everything is drawn from formulas: no texture. Colours are linear, distances in metres.
// Parameters come from MagicPool through a property block: _A, _B, _C, _D.
#ifndef MAGIC_INCLUDED
#define MAGIC_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "../../../Vfx/Combat/Resources/OnGround.hlsl"

// The same shape many times goes to the graphics card at once (instancing), each with its own _A to _E.
// Every vertex program begins with MAGIC_BEGIN(v) and says MAGIC_PASS(v, o) once o exists; every fragment program begins with UNITY_SETUP_INSTANCE_ID(i).
UNITY_INSTANCING_BUFFER_START(Magic)
    UNITY_DEFINE_INSTANCED_PROP(float4, _A)
    UNITY_DEFINE_INSTANCED_PROP(float4, _B)
    UNITY_DEFINE_INSTANCED_PROP(float4, _C)
    UNITY_DEFINE_INSTANCED_PROP(float4, _D)
    UNITY_DEFINE_INSTANCED_PROP(float4, _E)
UNITY_INSTANCING_BUFFER_END(Magic)
#if defined(UNITY_INSTANCING_ENABLED)
#define _A UNITY_ACCESS_INSTANCED_PROP(Magic, _A)
#define _B UNITY_ACCESS_INSTANCED_PROP(Magic, _B)
#define _C UNITY_ACCESS_INSTANCED_PROP(Magic, _C)
#define _D UNITY_ACCESS_INSTANCED_PROP(Magic, _D)
#define _E UNITY_ACCESS_INSTANCED_PROP(Magic, _E)
#endif
#define MAGIC_BEGIN(v) UNITY_SETUP_INSTANCE_ID(v)
#define MAGIC_PASS(v, o) UNITY_TRANSFER_INSTANCE_ID(v, o)

struct MagicIn { float4 pos : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct MagicOut { float4 pos : SV_POSITION; float2 p : TEXCOORD0; float3 ws : TEXCOORD1; float3 normal : TEXCOORD2; float2 uv : TEXCOORD3; float3 os : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

float3 ObjectSize() { return float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22)); }
// Pulled a little toward the eye: a mark on the ground does not sink into a ramp or fight with the player's ring.
float4 Closer(float3 ws, float by) { return TransformWorldToHClip(ws + normalize(_WorldSpaceCameraPos - ws) * by); }

// A quad lying on the ground (mesh in XZ): p = metres from the centre, x along the direction, y to its side.
MagicOut GroundVert(MagicIn v)
{
    MAGIC_BEGIN(v); MagicOut o; MAGIC_PASS(v, o); float3 s = ObjectSize();
    o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = OverRelief(o.ws); o.normal = float3(0, 1, 0); // the ring of the players is drawn after it
    o.p = float2(v.pos.z * s.z, v.pos.x * s.x); o.uv = v.uv; o.os = v.pos.xyz; return o;
}
// A quad standing in XY: p = metres from the centre.
MagicOut QuadVert(MagicIn v)
{
    MAGIC_BEGIN(v); MagicOut o; MAGIC_PASS(v, o); float3 s = ObjectSize();
    o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.normal = TransformObjectToWorldNormal(v.normal);
    o.p = v.pos.xy * s.xy; o.uv = v.uv; o.os = v.pos.xyz; return o;
}

float Mod(float a, float b) { return a - b * floor(a / b); }
float h1(float n) { return frac(sin(n * 127.1 + 3.3) * 43758.547); }
float2 h2(float2 p) { p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3))); return frac(sin(p) * 43758.547) * 2 - 1; }
float bruit(float2 p)
{
    float2 i = floor(p), f = p - i, u = f * f * f * (f * (f * 6 - 15) + 10);
    return 1.5 * lerp(lerp(dot(h2(i), f), dot(h2(i + float2(1, 0)), f - float2(1, 0)), u.x), lerp(dot(h2(i + float2(0, 1)), f - float2(0, 1)), dot(h2(i + 1), f - 1), u.x), u.y);
}
float bruit3(float3 p) { float z = floor(p.z), f = p.z - z; f = f * f * (3 - 2 * f); return lerp(bruit(p.xy + z * 17.3), bruit(p.xy + (z + 1) * 17.3), f); }
float uni(float a, float b, float k) { float h = max(k - abs(a - b), 0) / k; return max(a, b) + h * h * k * 0.25; }
float pas(float f, float px) { return smoothstep(-px, px, f); }
float Pixel(float2 p) { return max(length(ddx(p)), length(ddy(p))) * 0.8; }
void Over(inout float4 s, float3 c, float a) { s = float4(c * a, a) + s * (1 - a); } // premultiplied
// Cells with straight edges: x = distance to the nearest edge, y = a number per cell, zw = its centre
float4 Cells(float2 p)
{
    float2 g = floor(p), f = p - g; float a = 9, b = 9, id = 0; float2 c = 0;
    [unroll] for (int j = -1; j < 2; j++)
        [unroll] for (int i = -1; i < 2; i++)
        {
            float2 o = float2(i, j), q = o + 0.5 + 0.40 * h2(g + o) - f; float l = dot(q, q);
            if (l < a) { b = a; a = l; id = h1(dot(g + o, float2(1.7, 9.1))); c = q + p; } else if (l < b) b = l;
        }
    return float4((sqrt(b) - sqrt(a)) * 0.5, id, c);
}
// Cracks running out from a blow: 1 on a crack. R = reach (m), grow 0-1. Uneven lengths, broken lines, a second thinner set that starts further out.
float Spokes(float2 p, float R, float grow, float seed, float N, float from, float wide, float m)
{
    float r = length(p), u = atan2(p.y, p.x) / 6.28318 * N + seed, id = floor(u); u -= id; id -= N * floor(id / N);
    float st = r / R * 4.5 + h1(id + seed + 3), i = floor(st), s2 = r / R * 11, j = floor(s2); // straight pieces, sharp turns: stone and ice break, they do not wave
    float bend = lerp(h1(i + id * 7.3 + seed), h1(i + 1 + id * 7.3 + seed), st - i) - .5, fine = lerp(h1(j + id * 3.7 + seed + 50), h1(j + 1 + id * 3.7 + seed + 50), s2 - j) - .5;
    float d = abs(u - .5 - .62 * bend - .20 * fine) * r * 6.28318 / N, len = R * grow * (.42 + .58 * h1(id * 3.1 + seed + 7)), w = wide * saturate(1 - r / max(len, .01));
    return (1 - smoothstep(w * .5, w * .5 + max(m, .012), d)) * step(r, len) * step(from * R, r) * step(.002, w);
}
float Radial(float2 p, float R, float grow, float seed, float m)
{
    float c = max(Spokes(p, R, grow, seed, 7, 0, .080, m), Spokes(p, R * .85, grow, seed + 31, 10, .34, .040, m)), r = length(p);
    float net = Cells(p * 4.2 / max(sqrt(R), .5) + seed).x; return max(c, (1 - smoothstep(.02, .05 + m, net)) * smoothstep(.34 * R * grow, .20 * R * grow, r)); // crushed in the middle
}
// ---- fire, the same for all that burns ----
static const float3 BRUN = float3(.35, .035, .02), ROUGE = float3(.80, .075, .012), ORANGE = float3(1, .235, .012), JAUNE = float3(1, .66, .055), PALE = float3(1, .90, .42), BLANC = float3(1.15, 1.1, .92);
// a mass of fire: F = thickness (0 at the edge), trou = hollows inside, chaud = heart. The edge lets the ground through.
float4 masse(float F, float trou, float chaud, float px)
{
    float s = max(px, .014);
    float3 c = ROUGE; c = lerp(c, ORANGE, pas(F - .024, s)); c = lerp(c, JAUNE, pas(F - .066, s * 1.3));
    c = lerp(c, ORANGE, pas(trou, s * 1.8)); c = lerp(c, ROUGE, pas(trou - .10, s * 1.8)); c = lerp(c, BRUN, pas(trou - .20, s * 1.8));
    c = lerp(c, PALE, pas(chaud, s * 2)); c = lerp(c, BLANC, pas(chaud - .11, s * 2));
    return float4(c, pas(F, s) * lerp(.62, 1, smoothstep(0, .07, F)));
}
// ---- what a spell is made of once it took the element of another: 1 fire, 2 ice, 3 lightning ----
// Cells that close on themselves after N of them along x: for what goes round
float4 CellsRound(float2 p, float N)
{
    float2 g = floor(p), f = p - g; float a = 9, b = 9, id = 0; float2 c = 0;
    [unroll] for (int j = -1; j < 2; j++)
        [unroll] for (int i = -1; i < 2; i++)
        {
            float2 o = float2(i, j), w = g + o; w.x = Mod(w.x, N); float2 q = o + 0.5 + 0.40 * h2(w) - f; float l = dot(q, q);
            if (l < a) { b = a; a = l; id = h1(dot(w, float2(1.7, 9.1))); c = q + p; } else if (l < b) b = l;
        }
    return float4((sqrt(b) - sqrt(a)) * 0.5, id, c);
}
static const float3 ICE_DEEP = float3(.010, .095, .230), ICE_MID = float3(.045, .290, .510), ICE_PALE = float3(.250, .610, .800), ICE_EDGE = float3(.80, .95, 1), VOLT = float3(.46, .17, 1), VOLT_HEART = float3(1.30, 1.18, 1.5);
float3 IceTone(float t) { return lerp(lerp(ICE_DEEP, ICE_MID, smoothstep(.12, .55, t)), ICE_PALE, smoothstep(.55, 1, t)); }
#endif
