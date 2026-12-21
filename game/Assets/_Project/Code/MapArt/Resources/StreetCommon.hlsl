// Shared by StreetPaint (ground, houses) and StreetObject (crates, bells, lanterns).
#ifndef STREET_COMMON_INCLUDED
#define STREET_COMMON_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

CBUFFER_START(UnityPerMaterial)
    float _Window;
    float _Alarm;
    float _Far;
CBUFFER_END

float4 _StreetHeads[4];
float4 _StreetNight, _StreetAlarmColor;
float4 _StreetSink; // 1/depth and strength on the walls, start and 1/range of a fall (world height)
TEXTURE3D(_StreetNoise); SAMPLER(sampler_StreetNoise);

float n3(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return SAMPLE_TEXTURE3D_LOD(_StreetNoise, sampler_StreetNoise, (i + f + 0.5) / 32, 0).r;
}
float h1(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 h2(float2 p) { return float2(h1(p + 3.7), h1(p + 71.3)); }

// Dithered hole around the line camera -> hidden player (radius 1.9 m), only in front of the player.
// _Window = 2 (ground): the floor at the feet of the player stays.
void OpenWindow(float3 positionWS, float2 pixel)
{
    if (_Window < 0.5) return;
    float open = 0;
    for (int i = 0; i < 4; i++)
    {
        float w = _StreetHeads[i].w;
        if (w <= 0.001 || (_Window > 1.5 && positionWS.y < _StreetHeads[i].y - 0.6)) continue;
        float3 to = _StreetHeads[i].xyz - _WorldSpaceCameraPos;
        float len = length(to);
        float3 dir = to / len, p = positionWS - _WorldSpaceCameraPos;
        float along = dot(p, dir);
        float away = length(p - dir * along);
        open = max(open, w * smoothstep(1.95, 1.35, away) * step(along, len - 0.35));
    }
    if (open <= 0) return;
    float ign = frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
    clip(1 - open * 0.93 - ign);
}

// How deep in the night: the foot of the walls (grid height), and a fallen zone that dives into it (world height).
float Sunk(float gridY, float worldY) { return max(saturate(-gridY * _StreetSink.x) * _StreetSink.y, saturate((-_StreetSink.z - worldY) * _StreetSink.w)); }

// The zone is about to fall: pulsing red, with bands running on the tops.
float3 AlarmGlow(float3 color, float3 gridPos, bool up)
{
    if (_Alarm <= 0.001) return color;
    float pulse = 0.6 + 0.4 * sin(_Time.y * 14);
    float bands = smoothstep(0.35, 0.5, abs(frac((gridPos.x + gridPos.z) * 0.45 - _Time.y * 0.7) - 0.5) * 2 - 0.1);
    return lerp(color, color * 0.55 + _StreetAlarmColor.rgb * (0.28 + 0.5 * bands * (up ? 1 : 0.4)), _Alarm * pulse);
}
#endif
