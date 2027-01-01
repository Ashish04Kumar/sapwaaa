Shader "Sapuwa/Skin"
{
    // The characters. The same as URP/Lit, and with SAPUWA_RICH light also goes a little way into the skin: a soft warm edge where the
    // light ends, and thin parts that glow with the sun behind them. _SpecColor = colour inside, _ClearCoatMask = how much. Both are free in
    // URP/Lit, so the material block stays the same and all passes can be drawn in one go.
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _Cutoff("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _Smoothness("Smoothness", Range(0.0, 1.0)) = 0.5
        _SmoothnessTextureChannel("Smoothness texture channel", Float) = 0
        _Metallic("Metallic", Range(0.0, 1.0)) = 0.0
        _MetallicGlossMap("Metallic", 2D) = "white" {}
        _SpecColor("Colour inside", Color) = (0.9, 0.3, 0.15)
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
        _ClearCoatMask("How much goes in", Range(0, 1)) = 0.5
        [HideInInspector] _ClearCoatSmoothness("_ClearCoatSmoothness", Float) = 0.0
        [HideInInspector] _Surface("__surface", Float) = 0.0
        [HideInInspector] _Blend("__blend", Float) = 0.0
        _Cull("__cull", Float) = 2.0
        [HideInInspector] _ZWrite("__zw", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment SkinFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma dynamic_branch_fragment _ SAPUWA_RICH
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half4 SkinFragment(Varyings input) : SV_Target
            {
                SurfaceData surface;
                InitializeStandardLitSurfaceData(input.uv, surface);
                half much = _ClearCoatMask;
                surface.specular = 0; surface.clearCoatMask = 0; surface.clearCoatSmoothness = 0;
                InputData data;
                InitializeInputData(input, surface.normalTS, data);
                InitializeBakedGIData(input, data);
                half4 c = UniversalFragmentPBR(data, surface, false, UseSpecularHighlights(), false, false, ReceiveShadows(), false, UseEnvironmentReflections());
                if (SAPUWA_RICH)
                {
                Light sun = GetMainLight(data.shadowCoord, data.positionWS, data.shadowMask);
                half d = dot(data.normalWS, sun.direction);
                half soft = saturate((d + 0.45) / 1.45);
                half edge = soft * soft - saturate(d) * saturate(d);                                    // only the band where the light ends
                half thin = 1.0 - saturate(dot(data.normalWS, data.viewDirectionWS));
                half behind = saturate(dot(data.viewDirectionWS, -normalize(sun.direction + data.normalWS * 0.4)));
                behind = behind * behind * behind * thin;
                half open = lerp(0.35, 1.0, sun.shadowAttenuation);                                     // the far side always lies in its own shadow
                c.rgb += surface.albedo * _SpecColor.rgb * sun.color * (much * open * (max(edge, 0.0) * 0.55 + behind * 0.6));
                }
                c.rgb = BlendDistanceFog(c.rgb, input.positionCS);
                return half4(c.rgb, 1);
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
    }
}
