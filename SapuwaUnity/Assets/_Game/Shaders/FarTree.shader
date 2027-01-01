Shader "Sapuwa/FarTree"
{
    // A far tree is one upright card that turns to the camera; all of them are one mesh. The picture was taken from the
    // real model in the same evening light (tool: FarTreeBaker), so 1,000 triangles become 2.
    Properties
    {
        [MainTexture] _BaseMap ("Pictures", 2D) = "white" {}
        _Bright ("Brightness", Float) = 2
        _Cutoff ("Cut", Range(0,1)) = 0.45
        _Near ("The real tree stands here when nearer than (m)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+10" }
        Cull Off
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
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                half _Bright; half _Cutoff; float _Near;
            CBUFFER_END
            // foot of the tree; corner (-1..1, 0..1); half width and height in metres, row of the picture, 1 = has a real tree
            struct A { float3 foot : POSITION; float2 corner : TEXCOORD0; float4 size : TEXCOORD1; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i)
            {
                V o;
                float3 foot = TransformObjectToWorld(i.foot);
                float3 to = GetCameraPositionWS() - foot;
                to.y = 0;
                float far = length(to);
                to /= max(far, 0.01);
                float3 side = float3(-to.z, 0, to.x);
                float shown = (i.size.w > 0.5 && far < _Near) ? 0.0 : 1.0;
                float3 p = foot + (side * i.corner.x * i.size.x + float3(0, 1, 0) * i.corner.y * i.size.y) * shown;
                float n = fmod(floor(frac(atan2(to.x, to.z) / 6.2831853 + 1.0) * 8.0 + 0.5), 8.0);
                o.positionCS = TransformWorldToHClip(p);
                o.uv = float2((n + i.corner.x * 0.5 + 0.5) / 8.0, (i.size.z + i.corner.y) / 4.0);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(t.a - _Cutoff);
                return half4(BlendDistanceFog(t.rgb * _Bright, i.positionCS), 1);
            }
            ENDHLSL
        }
    }
}
