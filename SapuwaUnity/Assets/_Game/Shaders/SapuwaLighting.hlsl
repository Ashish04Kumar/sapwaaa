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
#endif
