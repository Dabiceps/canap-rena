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

// Dithered hole around the line camera -> hidden player (radius 1.9 m), only in front of the player.
void OpenWindow(float3 positionWS, float2 pixel)
{
    if (_Window < 0.5) return;
    float open = 0;
    for (int i = 0; i < 4; i++)
    {
        float w = _StreetHeads[i].w;
        if (w <= 0.001) continue;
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
float Sunk(float gridY, float worldY) { return max(saturate(-gridY / 8) * 0.85, saturate((-6 - worldY) / 10)); }

// The zone is about to fall: pulsing red, with bands running on the tops.
float3 AlarmGlow(float3 color, float3 gridPos, bool up)
{
    if (_Alarm <= 0.001) return color;
    float pulse = 0.6 + 0.4 * sin(_Time.y * 14);
    float bands = smoothstep(0.35, 0.5, abs(frac((gridPos.x + gridPos.z) * 0.45 - _Time.y * 0.7) - 0.5) * 2 - 0.1);
    return lerp(color, color * 0.55 + _StreetAlarmColor.rgb * (0.28 + 0.5 * bands * (up ? 1 : 0.4)), _Alarm * pulse);
}
#endif
