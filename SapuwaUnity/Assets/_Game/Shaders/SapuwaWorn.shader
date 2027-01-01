Shader "Sapuwa/Worn"
{
    // Houses, vehicles, wires, pots, window glass: the same as URP/Lit, and with SAPUWA_RICH everything has lived in a village: dust lies on top, mud has
    // splashed up from the ground, colours are uneven, and there is fine grain when one stands close. It all comes from one ground picture that
    // is in memory anyway (_SapuwaGrit), so it adds nothing to the size. _SpecColor = colour of the dust, _ClearCoatMask = how much of it,
    // _ClearCoatSmoothness = how much mud near the ground. These three are free in URP/Lit, so the material block stays the same.
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _SmoothnessTextureChannel("Smoothness texture channel", Float) = 0
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _MetallicGlossMap("Metallic", 2D) = "white" {}
        _SpecColor("Dust", Color) = (0.50, 0.36, 0.23)
        [ToggleOff] _SpecularHighlights("Specular Highlights", Float) = 1.0
        [ToggleOff] _EnvironmentReflections("Environment Reflections", Float) = 1.0
        _BumpScale("Scale", Float) = 1.0
        _BumpMap("Normal Map", 2D) = "bump" {}
        _Parallax("Scale", Range(0.005, 0.08)) = 0.005
        _OcclusionStrength("Strength", Range(0.0, 1.0)) = 1.0
        _OcclusionMap("Occlusion", 2D) = "white" {}
        [HDR] _EmissionColor("Color", Color) = (0,0,0)
        _EmissionMap("Emission", 2D) = "white" {}
        _DetailAlbedoMapScale("Scale", Range(0.0, 2.0)) = 1.0
        _DetailAlbedoMap("Detail Albedo x2", 2D) = "linearGrey" {}
        _DetailNormalMapScale("Scale", Range(0.0, 2.0)) = 1.0
        _ClearCoatMask("How much dust", Range(0, 1)) = 0.5
        _ClearCoatSmoothness("Mud near the ground", Range(0, 1)) = 0.5
        [HideInInspector] _Surface("__surface", Float) = 0.0
        [HideInInspector] _Blend("__blend", Float) = 0.0
        _Cull("__cull", Float) = 2.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
        [HideInInspector] _SrcBlend("__src", Float) = 1.0
        [HideInInspector] _DstBlend("__dst", Float) = 0.0
        [HideInInspector] _SrcBlendAlpha("__srcA", Float) = 1.0
        [HideInInspector] _DstBlendAlpha("__dstA", Float) = 0.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull] ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend], [_SrcBlendAlpha] [_DstBlendAlpha]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment WornFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _SURFACE_TYPE_TRANSPARENT
            #pragma shader_feature_local_fragment _ALPHAPREMULTIPLY_ON
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma dynamic_branch_fragment _ SAPUWA_RICH
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            TEXTURE2D(_SapuwaGrit); SAMPLER(sampler_SapuwaGrit);

            void Wear(float3 positionWS, half3 normalWS, inout SurfaceData s)
            {
                // the pattern sits on the thing, so it drives along with the rickshaw
                float3 size = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
                float3 p = TransformWorldToObject(positionWS) * size;
                half3 n = abs(TransformWorldToObjectDir(normalWS));
                float2 u = n.y > max(n.x, n.z) ? p.xz : n.x > n.z ? p.zy : p.xy;
                half broad = SAMPLE_TEXTURE2D_LOD(_SapuwaGrit, sampler_SapuwaGrit, u * 0.21, 3).g;
                half fine = SAMPLE_TEXTURE2D_BIAS(_SapuwaGrit, sampler_SapuwaGrit, u * 1.3, 0.5).g;
                half rough = saturate(broad * 1.5 + (fine - 0.35) * 0.9);
                half top = saturate(normalWS.y * 1.4 - 0.25);                                       // dust settles on what looks up
                half low = saturate(1.0 - positionWS.y * 1.25);                                      // the ground lies near height 0 everywhere
                half dust = _ClearCoatMask * saturate(top * (0.25 + rough) + rough * 0.42);
                half mud = _ClearCoatSmoothness * low * low * saturate(rough * 1.7);
                half cover = saturate(max(dust, mud)) * 0.88;
                s.albedo *= 1.0 + (fine - 0.35) * 0.55 * _ClearCoatMask + (broad - 0.35) * 0.35 * _ClearCoatMask;
                s.albedo = lerp(s.albedo, _SpecColor.rgb * (0.65 + 0.7 * fine), cover);
                s.smoothness *= 1.0 - cover * 0.85;
                s.metallic *= 1.0 - cover;
            }

            half4 WornFragment(Varyings input) : SV_Target
            {
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);
                surface.specular = 0; surface.clearCoatMask = 0; surface.clearCoatSmoothness = 0;
                InputData data;
                InitializeInputData(input, surface.normalTS, data);
                InitializeBakedGIData(input, data);
                if (SAPUWA_RICH) Wear(data.positionWS, data.normalWS, surface);
                half4 c = UniversalFragmentPBR(data, surface, false, UseSpecularHighlights(), UseAlphaPremultiply(), false, ReceiveShadows(), IsSurfaceTypeTransparent(), UseEnvironmentReflections());
                return half4(BlendDistanceFog(c.rgb, input.positionCS), OutputAlpha(c.a, IsSurfaceTypeTransparent()));
            }
            ENDHLSL
        }
        // written out: a UsePass would pull the whole of URP/Lit, 4 MB, into the game
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex UniversalVertexMeta
            #pragma fragment UniversalFragmentMetaLit
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature EDITOR_VISUALIZATION
            #define _EMISSION 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitMetaPass.hlsl"
            ENDHLSL
        }
    }
}
