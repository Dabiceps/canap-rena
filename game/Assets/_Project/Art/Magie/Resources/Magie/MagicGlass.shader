// The block of ice around a frozen body, and its pieces. A few large flat faces, clear: the body is read through them. Fine straight edges, no texture.
// The mesh holds its far faces first, then the near ones: the edges behind are seen through, fainter.
// uv.x = distance to the edge of the face (m), uv.y = tone of the face, + 2 for a far face. _A: opacity, cracks 0-1 (they show the cuts along which it will break), thickness of the veil, 0. _Cuts: planes of the five cuts.
Shader "CanapRena/Magic/Glass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Magic.hlsl"
            float4 _Cuts[5];
            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                MagicOut o; MAGIC_PASS(v, o); o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.normal = TransformObjectToWorldNormal(v.normal); o.uv = v.uv; o.os = v.pos.xyz; o.p = 0; return o;
            }
            float Fissure(float4 plane, float3 p, float m) { float d = abs(dot(plane.xyz, p) - plane.w); return 1 - smoothstep(.006, .006 + max(m, .008), d); }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float3 N = normalize(i.normal); bool far_ = i.uv.y > 1.5; float tone = frac(i.uv.y), up = saturate(N.y), m = max(fwidth(i.uv.x), 1e-4);
                float light = saturate(dot(N, normalize(GetMainLight().direction + float3(0, .5, 0))) * .5 + .5); float4 s = 0;
                float3 face = lerp(float3(.05, .42, .70), float3(.50, .92, 1.08), saturate(light * .60 + tone * .45 + up * .30 - .08));
                Over(s, face, far_ ? .05 : lerp(.13, .36, saturate(up * 1.1 + tone * .18)) + _A.z);
                Over(s, float3(.10, .40, .60), (1 - smoothstep(.012, .075, i.uv.x)) * (far_ ? .08 : .24)); // the thickness of the ice, seen along its edges
                Over(s, float3(.86, .98, 1.05), (1 - smoothstep(.007, .007 + max(m * 1.1, .006), i.uv.x)) * (far_ ? .30 : .92));
                if (_A.y > .001)
                {
                    float3 p = i.os; float q = fwidth(p.x) + fwidth(p.y) + fwidth(p.z); bool top = dot(_Cuts[0].xyz, p) > _Cuts[0].w;
                    float c = Fissure(_Cuts[0], p, q);
                    if (!top) { c = max(c, Fissure(_Cuts[1], p, q)); if (dot(_Cuts[1].xyz, p) < _Cuts[1].w) c = max(c, Fissure(_Cuts[2], p, q)); }
                    else { c = max(c, Fissure(_Cuts[3], p, q)); if (dot(_Cuts[3].xyz, p) > _Cuts[3].w) c = max(c, Fissure(_Cuts[4], p, q)); }
                    c *= smoothstep(0, .12, _A.y * 1.9 - length(p - float3(0, 1.05, 0)) - .05); // they run outward from the middle
                    Over(s, float3(.92, 1, 1.05), c * (far_ ? .25 : .9));
                }
                return s * _A.x;
            }
            ENDHLSL
        }
    }
}
