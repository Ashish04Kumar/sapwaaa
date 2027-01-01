Shader "Sapuwa/Water"
{
    // The stream of the hand pump, and with Still = 1 the flat water in the bucket.
    Properties { _Still ("Still", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SapuwaLighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Still;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = i.uv;
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half n = sin(i.uv.x * 25.0 + i.uv.y * 9.0 - _Time.y * 22.0) * 0.5 + sin(i.uv.x * 44.0 - i.uv.y * 17.0 - _Time.y * 31.0) * 0.5;
                half3 c = lerp(half3(0.40, 0.52, 0.56) + n * 0.10, half3(0.16, 0.24, 0.25), _Still);
                half3 nn = normalize(i.normalWS);
                Light sun = GetMainLight();
                half3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half shine = pow(saturate(dot(nn, normalize(v + sun.direction))), 60.0);
                half3 lit = c * (SampleSH(nn) + sun.color * 0.35) + sun.color * shine * 0.5 + _Still * 0.15 * SampleSH(reflect(-v, nn));
                return half4(BlendDistanceFog(lit, i.positionCS), lerp(0.45 + n * 0.12, 0.92, _Still));
            }
            ENDHLSL
        }
    }
}
