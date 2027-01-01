Shader "Sapuwa/Puddle"
{
    // Water standing on the ground. Its outline, its damp rim and its ripples are all worked out here, there is no picture.
    // It mirrors the sky from the picture the game holds anyway; a second camera would cost too much on a phone.
    Properties
    {
        _Seed ("Seed", Float) = 0
        _Mud ("Colour of the water", Color) = (0.10, 0.075, 0.05, 1)
        _Damp ("Darkness of the damp rim", Range(0,1)) = 0.42
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-100" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back ZWrite Off Blend One OneMinusSrcAlpha Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SapuwaLighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Mud; float _Seed; half _Damp;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            V Vert(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                return o;
            }
            float2 Slope(float2 p, float t)        // two slow crossing ripples, as a slope
            {
                return float2(cos(p.x * 9.0 + t * 1.7 + sin(p.y * 5.0 + t)), cos(p.y * 11.0 - t * 1.3 + sin(p.x * 4.0 - t * 0.8)));
            }
            half4 Frag(V i) : SV_Target
            {
                float2 c = i.uv * 2.0 - 1.0;
                float shape = 1.0 - length(c) + (SapuwaNoise(i.uv * 3.1 + _Seed) - 0.5) * 0.75 + (SapuwaNoise(i.uv * 8.3 - _Seed) - 0.5) * 0.22;
                half water = smoothstep(0.38, 0.50, shape), damp = smoothstep(0.06, 0.36, shape);
                clip(damp - 0.01);
                float3 v = normalize(GetCameraPositionWS() - i.positionWS);
                float2 s = Slope(i.positionWS.xz, _Time.y) * 0.012;
                half3 n = normalize(half3(s.x, 1.0, s.y));
                half f = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
                half3 r = reflect(-v, n); r.y = abs(r.y);
                half3 mirror = GlossyEnvironmentReflection(r, half(0.05), half(1.0));
                Light sun = SapuwaSun(i.positionWS, half4(1, 1, 1, 1));
                half3 under = _Mud.rgb * (SampleSH(half3(0, 1, 0)) + sun.color * sun.shadowAttenuation * 0.4);
                half shine = pow(saturate(dot(n, normalize(v + sun.direction))), 400.0) * sun.shadowAttenuation;
                half3 w = lerp(under, min(mirror, 1.2) * half3(0.62, 0.55, 0.46), f * 0.6) + sun.color * shine * 3.0;
                half cover = lerp(damp * _Damp, 0.94, water);
                half3 colour = BlendDistanceFog(w, i.positionCS) * water * 0.94;
                return half4(colour, cover);
            }
            ENDHLSL
        }
    }
}
