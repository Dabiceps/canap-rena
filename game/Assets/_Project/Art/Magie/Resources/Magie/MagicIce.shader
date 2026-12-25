// Ice: flat facets, cold and matte, a little of what is behind shows through. No highlight, no curve.
// uv = distance to the edges of the facet (x) and tone of the facet (y). _A: opacity, seed, whiteness (frost, about to break), strength of the edge
// _B.x > 0 = shell around a body: clear in the middle, thick at the rim
Shader "CanapRena/Magic/Ice"
{
    Properties { _ZWrite ("Depth", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-5" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite [_ZWrite] Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Magic.hlsl"
            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                MagicOut o; MAGIC_PASS(v, o); o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.normal = TransformObjectToWorldNormal(v.normal); o.uv = v.uv; o.os = v.pos.xyz; o.p = v.pos.xz; return o;
            }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float3 N = normalize(i.normal), V = normalize(_WorldSpaceCameraPos - i.ws); Light sun = GetMainLight(); float l = dot(N, normalize(sun.direction + float3(0, .6, 0))) * .5 + .5, rim = 1 - saturate(dot(N, V));
                float tone = saturate(l * .85 + (i.uv.y - .5) * .45); float3 deep = float3(.020, .13, .27), mid = float3(.10, .42, .66), pale = float3(.46, .82, .97);
                float3 c = lerp(lerp(deep, mid, smoothstep(.15, .50, tone)), pale, smoothstep(.55, .95, tone));
                float veil = bruit(i.os.xy * 5 + i.os.z * 3 + _A.y); c = lerp(c, mid * 1.25, .25 * smoothstep(.05, .35, veil)); // clouds inside the ice
                float low = saturate(i.os.y); c *= lerp(.72, 1.08, low); // darker at the foot
                float edge = 1 - smoothstep(.0, .035 + fwidth(i.uv.x), i.uv.x); c = lerp(c, float3(.80, .96, 1), edge * _A.w * .85); c = lerp(c, float3(.80, .94, 1), _A.z * (.45 + .4 * step(0, veil)));
                float a = _A.x; if (_B.x > 0) a *= lerp(.30, .95, smoothstep(.25, .85, rim)) + edge * .45; else a *= lerp(.80, .97, rim);
                a = saturate(a); return float4(c * a, a);
            }
            ENDHLSL
        }
    }
}
