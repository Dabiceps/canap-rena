// Everything that lies on the ground (rings, marks of the spells, dust): the drawn ground has stones, moss and treads that rise above its flat height.
#ifndef ON_GROUND_INCLUDED
#define ON_GROUND_INCLUDED

// Same place on the screen, but the depth of a point a little nearer to the eye (metres): the relief no longer cuts it.
float4 OverRelief(float3 ws, float by = 0.16)
{
    float4 at = TransformWorldToHClip(ws), near = TransformWorldToHClip(ws + normalize(_WorldSpaceCameraPos - ws) * by);
    at.z = near.z / near.w * at.w;
    return at;
}
#endif
