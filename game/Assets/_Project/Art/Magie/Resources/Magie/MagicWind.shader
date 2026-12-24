// Ribbons of air winding up a funnel: thin, open at both ends, a shade under each so that they read on pale ground. Never a full shape.
// Mesh: uv.x along the ribbon 0-1, uv.y across -1..1, normal.x = number of the ribbon. _A: time, radius of the core, height, strength. _B: turns, width. _C.rgb dust
Shader "CanapRena/Magic/Wind"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Magic.hlsl"
            MagicOut vert(MagicIn v)
            {
                MagicOut o; float s = v.uv.x, id = v.normal.x, slide = frac(_A.x * .38 + id * .3819), h = saturate(s * .55 + slide * .62), up = h * _A.z; // each ribbon climbs, fades at the top, starts again at the foot
                float a = id * 2.3 + s * 6.28318 * _B.x + _A.x * 8 - 1.2 * h, r = _A.y * (.42 + .20 * sin(h * 9 - _A.x * 5 + id) * h + .85 * pow(h, 1.25));
                float2 bend = float2(sin(_A.x * 2.3 + h * 2.4), cos(_A.x * 1.9 + h * 2.1)) * .16 * h; float w = _B.y * (.55 + .9 * h) * sin(3.14159 * saturate(s));
                float3 q = float3(cos(a) * r + bend.x, up + .03 + v.uv.y * w, sin(a) * r + bend.y); o.ws = TransformObjectToWorld(q); o.pos = TransformWorldToHClip(o.ws);
                o.normal = float3(cos(a), 0, sin(a)); o.uv = float2(s, v.uv.y); o.os = q; o.p = float2(h, slide); return o;
            }
            float4 frag(MagicOut i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.ws); float back = smoothstep(.15, -.35, dot(i.normal, V)), y = i.uv.y, ends = smoothstep(0, .22, i.uv.x) * smoothstep(1, .70, i.uv.x) * smoothstep(1, .84, i.p.x) * smoothstep(0, .10, i.p.y) * smoothstep(1, .86, i.p.y);
                float hair = bruit(float2(i.uv.x * 7 - _A.x * 6 + i.p.x * 3, y * 2.5)), body = smoothstep(1, .35, abs(y - .12) + .35 * hair); float4 s = 0;
                Over(s, _C.rgb * .13, smoothstep(1, .3, abs(y + .42) / .58) * .72); Over(s, lerp(_C.rgb, float3(.86, .97, .93), .72), body * .92);
                return s * ends * lerp(1, .55, back) * _A.w;
            }
            ENDHLSL
        }
    }
}
