Shader "Sapuwa/Foliage"
{
    // Leaves, grass, hay, spokes: cut out, two-sided, light shines through, sways, fades right in front of the lens.
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Cutoff ("Cut", Range(0,1)) = 0.4
        [HideInInspector] _AlphaToMask ("Several samples", Float) = 0
        _Through ("Light through", Color) = (0.22,0.26,0.10,1)
        _Sway ("Sway (m)", Range(0,0.3)) = 0.05
        _SwayFrom ("Sway starts at height", Float) = 0
        _SwayFull ("Full sway at height", Float) = 4
        _FadeNear ("Fade near", Float) = 0.5
        _FadeFar ("Fade far", Float) = 1.8
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _Through;
            half _Cutoff; half _AlphaToMask; half _Sway; half _SwayFrom; half _SwayFull; half _FadeNear; half _FadeFar;
        CBUFFER_END
        float3 Swayed(float3 positionOS)
        {
            float3 p = TransformObjectToWorld(positionOS);
            float3 foot = TransformObjectToWorld(float3(0, 0, 0));
            float high = saturate((p.y - foot.y - _SwayFrom) / max(_SwayFull - _SwayFrom, 0.01));
            float t = _Time.y;
            float a = sin(t * 1.3 + p.x * 0.35 + p.z * 0.27) + 0.45 * sin(t * 3.1 + p.x * 1.9 + p.y * 1.3);
            p.xz += float2(a, 0.6 * a) * _Sway * high * high;
            return p;
        }
        ENDHLSL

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
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SapuwaLighting.hlsl"
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2;
                half4 shAndFade : TEXCOORD3;
            };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                o.positionWS = Swayed(i.positionOS.xyz);
                float away = distance(o.positionWS, GetCameraPositionWS());
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.shAndFade = half4(SampleSH(o.normalWS), saturate((away - _FadeNear) / (_FadeFar - _FadeNear)));
                return o;
            }
            half4 Frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half edge = SapuwaCut(t.a, _Cutoff, _AlphaToMask);
                clip(i.shAndFade.w - SapuwaDither(i.positionCS.xy) * 0.999);
                half3 n = normalize(i.normalWS) * IS_FRONT_VFACE(face, 1.0, -1.0);
                Light sun = SapuwaSun(i.positionWS, half4(1, 1, 1, 1));
                half d = dot(n, sun.direction);
                half3 lit = saturate(d) + _Through.rgb * saturate(-d) * 2.0;
                half3 c = t.rgb * (i.shAndFade.rgb + sun.color * (sun.distanceAttenuation * sun.shadowAttenuation) * lit);
                return half4(BlendDistanceFog(c, i.positionCS), edge);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                float3 p = Swayed(i.positionOS.xyz);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, _LightDirection, _LightDirection)));
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                o.positionCS = TransformWorldToHClip(Swayed(i.positionOS.xyz));
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            V Vert(A i)
            {
                V o;
                o.positionCS = UnityMetaVertexPosition(i.positionOS.xyz, i.uv1, i.uv2);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(t.a - _Cutoff);
                MetaInput m = (MetaInput)0;
                m.Albedo = t.rgb;
                return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
}
