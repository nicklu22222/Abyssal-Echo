#ifndef ABYSSAL_ECHO_VISION_CONE_MASK_INCLUDED
#define ABYSSAL_ECHO_VISION_CONE_MASK_INCLUDED

#define CONE_ANGLE 140.0
#define FADE_WIDTH 5.00
#define EDGE_START -0.08
#define EDGE_END -0.02

uniform float3 _PlayerPos;
uniform float3 _PlayerDir;
uniform sampler2D _OcclusionMap;
uniform float4x4 _OcclusionVP;
uniform float3 _OcclusionPos;
uniform float _OcclusionMaxDist;

float ConeMask(float3 worldPos)
{
    float3 toFrag = worldPos - _PlayerPos;
    float dist = length(toFrag);
    if (dist < 0.0001)
        return 1.0;
    float axisLengthSq = dot(_PlayerDir, _PlayerDir);
    if (axisLengthSq < 0.000001) return 1.0;
    float cosA = clamp(dot(toFrag / dist, _PlayerDir * rsqrt(axisLengthSq)), -1.0, 1.0);
    float halfAngle = CONE_ANGLE * 0.5;
    // Cosine decreases as the angle grows: keep smoothstep's edges ascending.
    return smoothstep(cos(radians(halfAngle + FADE_WIDTH * .5)),
                      cos(radians(halfAngle - FADE_WIDTH * .5)), cosA);
}

float OccMask(float3 worldPos, float4 occClip)
{
    float dist = length(worldPos - _OcclusionPos);
    float farFade = 1.0 - smoothstep(_OcclusionMaxDist + 0.02,
                                    _OcclusionMaxDist + 0.08, dist);
    if (occClip.w <= 0.0001)
        return farFade;
    float2 ndc = occClip.xy / occClip.w;
    if (abs(ndc.x) > 1.0 || abs(ndc.y) > 1.0)
        return farFade;
    float2 uv = ndc * 0.5 + 0.5;

    float hitDist = tex2Dlod(_OcclusionMap,
                             float4(uv, 0, 0)).r;
    if (hitDist >= _OcclusionMaxDist + 0.5)
        return farFade;
    return smoothstep(EDGE_START, EDGE_END,
                      hitDist - dist) * farFade;
}

#endif
