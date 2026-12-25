// Blocks cut out of the ground of the map: same colours (rows of the map theme), same moon and lanterns, chiselled edges. No light of its own.
// uv.x = distance to the edge of the face, uv.y = tone of the block. _A: seed, row of the ground (1 to 5), dissolve 0-1, raw 0-1 (torn out of the street: earth on its sides, paving left as a crust on top)
// _B: matter taken from another spell (1 fire: coal with embers in its cracks, 2 ice: rimed, 3 lightning: split, light in the breaks), how much 0-1, time
Shader "CanapRena/Magic/Stone"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Magic.hlsl"
            float4 _StreetSide[16], _StreetTop[16], _StreetSky, _StreetBounce;
            MagicOut vert(MagicIn v)
            { MAGIC_BEGIN(v);
                MagicOut o; MAGIC_PASS(v, o); o.ws = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(o.ws); o.normal = TransformObjectToWorldNormal(v.normal); o.uv = v.uv; o.os = v.pos.xyz * ObjectSize(); o.p = v.normal.xz; return o;
            }
            float4 frag(MagicOut i) : SV_Target
            { UNITY_SETUP_INSTANCE_ID(i);
                float ign = frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(.06711056, .00583715)))); clip(1.001 - _A.z - ign);
                int id = (int)(_A.y + .5); float3 N = normalize(i.normal), top = _StreetTop[id].rgb, side = _StreetSide[id].rgb; if (dot(top, 1) < .01) { top = float3(.36, .32, .35); side = float3(.20, .17, .24); }
                float3 q = i.os + _A.x * 3.7; float n = bruit3(q * 3.1), n2 = bruit3(q * 8), up = smoothstep(.3, .8, N.y);
                float3 c = lerp(lerp(side, top, .45), top, up) * (.94 + .20 * (i.uv.y - .5) + .13 * n + .07 * n2);
                float chip = 1 - smoothstep(.015, .06 + .03 * n, i.uv.x); c = lerp(c, top * 1.35 + .03, chip * .75);                // worn, paler edges
                float vein = abs(bruit3(q * 1.6 + 5)); c *= lerp(.70, 1, smoothstep(.0, .055, vein));                               // tool marks and cracks
                if (_A.w > 0)
                {   // the earth under the paving: warm and dark, in layers, with stones caught in it
                    float high = ObjectSize().y, bed = bruit(float2(dot(q.xz, float2(2.1, 1.8)), q.y * 3.1)) + .6 * bruit3(q * 5.5); float2 st = Cells(float2(q.x + q.z, q.y * 1.3) * 5.5).xy; float stone = smoothstep(.05, .13, st.x) * step(.70, st.y);
                    float3 earth = lerp(float3(.085, .036, .034), float3(.40, .195, .105), saturate(.45 + .75 * bed + .25 * n2)); earth = lerp(earth, side * 1.5 + .04, stone * .8);
                    float raw = _A.w * smoothstep(.35, .7, length(i.p)) * smoothstep(0, .035, high - .13 - .06 * n - i.os.y); c = lerp(c, earth, raw);
                }
                float3 own = 0; float much = saturate(_B.y); int kind = much > .01 ? (int)(_B.x + .5) : 0;
                if (kind == 1)
                {   // burnt from inside: the crust is coal, the cracks breathe
                    float ridge = min(abs(bruit3(q * 1.7 + 9)), .045 + 1.25 * abs(bruit3(q * 3.3 + 21))), high = i.os.y / max(ObjectSize().y, .05), wide = .040 + .020 * sin(_B.z * 2.6 + _A.x * 2 + q.x * 2) - .018 * high, hot = (1 - smoothstep(wide, wide + .055, ridge)) * smoothstep(-.30, .28, bruit3(q * 1.3 + 40) + .35 * (1 - high));
                    c = lerp(c, c * .20 + float3(.020, .010, .012) + .05 * chip * (1 - high * .3), much * .92); own = much * (lerp(ORANGE, JAUNE, smoothstep(.035, 0, ridge)) * hot * (1.05 - .35 * high) + ROUGE * .55 * smoothstep(.24, .03, ridge) * (1 - .5 * high));
                }
                else if (kind == 2) { float cold = saturate(.30 + .55 * up + .5 * chip + .45 * n2 + .3 * n); c = lerp(c, lerp(ICE_MID * .8, float3(.62, .82, .92), cold), much * .86); }
                else if (kind == 3)
                {   // split: the light sits in the breaks and jumps
                    float jump = .55 + .45 * h1(floor(_B.z * 13) + _A.x * 3), ridge = abs(bruit3(q * 1.9 + 13)), crack = 1 - smoothstep(.010, .040, ridge), halo = smoothstep(.16, .0, ridge);
                    c *= lerp(1, .62, much); own = much * jump * (VOLT * (.55 * halo + .7 * crack) + VOLT_HEART * .75 * (1 - smoothstep(.0, .014, ridge)) + VOLT * .8 * (1 - smoothstep(.0, .035, i.uv.x)));
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws)); float3 light = lerp(_StreetBounce.rgb, _StreetSky.rgb, N.y * .5 + .5); if (dot(light, 1) < .01) light = .5;
                light += sun.color * (saturate(dot(N, sun.direction)) * sun.shadowAttenuation); float3 warm = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount(); for (uint l = 0; l < count; l++) { Light a = GetAdditionalLight(l, i.ws); warm += a.color * (a.distanceAttenuation * saturate(dot(N, a.direction) * .8 + .2)); }
                #endif
                light += warm / (1 + dot(warm, .22)); return float4(c * light + own, 1);
            }
            ENDHLSL
        }
        UsePass "CanapRena/Street Paint/SHADOWCASTER"
        UsePass "CanapRena/Street Paint/DEPTHONLY"
    }
}
