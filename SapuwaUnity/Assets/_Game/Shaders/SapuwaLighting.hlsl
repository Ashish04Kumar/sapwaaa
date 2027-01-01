#ifndef SAPUWA_LIGHTING_INCLUDED
#define SAPUWA_LIGHTING_INCLUDED
// One sun, baked bounce light, fog. No highlights: earth and leaves do not need them, and phones thank us.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

Light SapuwaSun(float3 positionWS, half4 shadowMask)
{
    float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
    return GetMainLight(shadowCoord, positionWS, shadowMask, true, false);
}

// small even noise, to let leaves fade out in front of the camera without blending
half SapuwaDither(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

// soft clouds of 0 to 1, worked out instead of read from a picture
float SapuwaHash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float SapuwaNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(SapuwaHash(i), SapuwaHash(i + float2(1, 0)), f.x), lerp(SapuwaHash(i + float2(0, 1)), SapuwaHash(i + float2(1, 1)), f.x), f.y);
}

// The edge of a leaf. With several samples per pixel the picture's edge becomes a share of them (alpha to coverage), otherwise it is a clean cut.
half SapuwaCut(half a, half cutoff, half several)
{
    if (several < 0.5) { clip(a - cutoff); return 1; }
    half share = saturate((a - cutoff) / max(fwidth(a), 0.0001) + 0.5);
    clip(share - 0.05);
    return share;
}
#endif
