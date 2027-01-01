Shader "Sapuwa/Grass"
{
    // Whole patches of grass in one mesh. Position w = height over the ground, colour = baked light, alpha = baked sun shadow.
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Cut", Range(0,1)) = 0.4
        [HideInInspector] _AlphaToMask ("Several samples", Float) = 0
        _Through ("Light through", Color) = (0.22,0.26,0.10,1)
        _Sway ("Sway (m)", Range(0,0.3)) = 0.05
        _SwayFull ("Full sway at height", Float) = 0.5
        _Range ("Shrinks from, gone at (m)", Vector) = (28,37,0,0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SapuwaLighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _BaseColor; half4 _Through; float4 _Range; half _Cutoff; half _AlphaToMask; half _Sway; half _SwayFull;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 colour : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half4 baked : TEXCOORD2; half2 lit : TEXCOORD3; };
            V Vert(A i)
            {
                V o;
                float3 p = TransformObjectToWorld(i.positionOS.xyz);
                float high = i.positionOS.w;
                float away = distance(p, GetCameraPositionWS());
                p.y -= high * saturate((away - _Range.x) / (_Range.y - _Range.x));      // it sinks into the ground far away, nothing pops
                float bend = saturate(high / _SwayFull);
                float t = _Time.y;
                p.xz += float2(1, 0.6) * (sin(t * 1.3 + p.x * 0.35 + p.z * 0.27) + 0.45 * sin(t * 3.1 + p.x * 1.9 + p.z * 1.3)) * _Sway * bend * bend;
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.uv = i.uv;
                o.baked = half4(i.colour.rgb * i.colour.rgb * 2.0, i.colour.a);
                half d = dot(normalize(i.normalOS), _MainLightPosition.xyz);
                o.lit = half2(saturate(d), saturate(-d));
                return o;
            }
            half4 Frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half edge = SapuwaCut(t.a, _Cutoff, _AlphaToMask);
                half2 l = IS_FRONT_VFACE(face, i.lit.xy, i.lit.yx);
                Light sun = SapuwaSun(i.positionWS, i.baked.aaaa);
                half3 c = t.rgb * (i.baked.rgb + sun.color * (sun.distanceAttenuation * sun.shadowAttenuation) * (l.x + _Through.rgb * l.y * 2.0));
                return half4(BlendDistanceFog(c, i.positionCS), edge);
            }
            ENDHLSL
        }
    }
}
