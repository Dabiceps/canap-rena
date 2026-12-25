// What a spell does to the ground without light: a shadow, a burn, cracks, wet stone. It multiplies the paint of the ground, never covers it.
// _A.rgb = what the ground is multiplied by at full strength, w = strength
// _B.x = mode (0 round and soft, 1 shadow of a slab: x from the foot, 2 cracks, 3 burn, 4 wet trail, 5 cracks running out from a blow, 6 star of soot up to the edge), y = growth 0-1, z = seed, w = width of the soft edge
Shader "CanapRena/Magic/Shade"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-30" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend DstColor Zero Stencil { Ref 64 ReadMask 64 Comp NotEqual } // under the characters
            HLSLPROGRAM
            #pragma vertex GroundVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Magic.hlsl"
            half4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float3 s = ObjectSize(); float2 h = float2(s.z, s.x) * .5, p = i.p; int mode = (int)(_B.x + .5); float a = 0, r = length(p / h), e = max(_B.w, .02), m = Pixel(p);
                if (mode == 0) a = smoothstep(1, 1 - e, r);
                else if (mode == 1)
                {   // from the foot of the wall (-x) to where its top is now
                    float n = .05 * bruit(p * 4 + _B.z), end = lerp(-h.x, h.x, _B.y); float2 d = float2(min(p.x + h.x, end - p.x), h.y - abs(p.y));
                    a = smoothstep(-.02, e, min(d.x, d.y) + n - .03) * lerp(.55, 1, saturate((p.x + h.x) / (h.x * 2)));
                }
                else if (mode == 2)
                {
                    float2 q = p * 1.35 + _B.z; q += .22 * float2(bruit(q * 1.7), bruit(q * 1.7 + 9)); float4 c = Cells(q); float reach = smoothstep(_B.y, _B.y - .45, r + .16 * bruit(p * 1.6 + _B.z));
                    a = (1 - smoothstep(0, .055 * reach + m * .8, c.x)) * reach + .22 * reach * step(.55, c.y);
                }
                else if (mode == 3) a = smoothstep(1, 1 - e, r + .22 * bruit(p * 2.6 / max(h.x, .5) + _B.z) + .10 * bruit(p * 6 + _B.z)) * (.75 + .25 * bruit(p * 5));
                else if (mode == 5) { float k = Radial(p, h.x, _B.y, _B.z, m); a = saturate(k + .22 * smoothstep(.55 * _B.y, 0, r)); }
                else if (mode == 6)
                {   // rays of soot thrown from the middle, and a rim that stops dead at the edge
                    float2 dir = p / max(length(p), 1e-3); float n = bruit(dir * 3.1 + _B.z) + .55 * bruit(dir * 9 + _B.z), g = bruit(p * 5 + _B.z), at = r / max(_B.y, .05);
                    a = smoothstep(.16, -.30, at - .66 - .42 * n) * (.62 + .38 * smoothstep(.75, .1, at)) + .10 * g; a = max(a, .42 * smoothstep(.45, .95, at + .25 * n) * (.70 + .7 * g)) * smoothstep(1, .93, at + .05 * n);
                }
                else
                {   // wet: soft at the tail (-x), round at the front
                    float2 q = float2(max(p.x - (h.x - h.y * .6), 0) / .6, p.y); float edge = 1 - length(q) / h.y + .10 * bruit(p * 2.2 + _B.z); a = smoothstep(0, .16, edge) * smoothstep(-h.x, -h.x + min(1.2, h.x), p.x);
                }
                return half4(lerp(1, _A.rgb, saturate(a) * _A.w), 1);
            }
            ENDHLSL
        }
    }
}
