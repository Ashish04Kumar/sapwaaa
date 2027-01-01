Shader "Sapuwa/Ground"
{
    // Three grounds mixed by vertex colour: red = packed lane, green = grass, the rest = leafy earth.
    Properties
    {
        _LaneTex ("Lane", 2D) = "white" {}
        [Normal] _LaneNor ("Lane normal", 2D) = "bump" {}
        _EdgeTex ("Leafy earth", 2D) = "white" {}
        _GrassTex ("Grass", 2D) = "white" {}
        [Normal] _GrassNor ("Grass normal", 2D) = "bump" {}
        _LaneTint ("Lane tint", Color) = (1,1,1,1)
        _EdgeTint ("Earth tint", Color) = (1,1,1,1)
        _GrassTint ("Grass tint", Color) = (1,1,1,1)
        _Depth ("Normal depth", Range(0,2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+50" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_LaneTex);  SAMPLER(sampler_LaneTex);
        TEXTURE2D(_LaneNor);  SAMPLER(sampler_LaneNor);
        TEXTURE2D(_EdgeTex);  TEXTURE2D(_GrassTex); TEXTURE2D(_GrassNor);
        CBUFFER_START(UnityPerMaterial)
            half4 _LaneTint; half4 _EdgeTint; half4 _GrassTint; half _Depth;
        CBUFFER_END
        half Lum(half3 c) { return dot(c, half3(0.3, 0.6, 0.1)); }
        half3 GroundColour(float2 u, half3 mixing, out half laneWeight)
        {
            half slow = SAMPLE_TEXTURE2D(_EdgeTex, sampler_LaneTex, u * 0.037).g;   // a large pattern hides the repeats
            half3 a = SAMPLE_TEXTURE2D(_LaneTex, sampler_LaneTex, u * 0.36).rgb * _LaneTint.rgb * (0.80 + slow * 0.75);
            half3 b = SAMPLE_TEXTURE2D(_EdgeTex, sampler_LaneTex, u * 0.31).rgb * _EdgeTint.rgb * (0.85 + slow * 0.6);
            half3 g = SAMPLE_TEXTURE2D(_GrassTex, sampler_LaneTex, u * 0.29).rgb * _GrassTint.rgb * (0.75 + slow * 0.9);
            half wa = mixing.r + (Lum(a) - 0.35) * 0.35 * step(0.02, mixing.r) * step(mixing.r, 0.98);
            half wg = mixing.g + (Lum(b) - 0.15) * 0.9 * step(0.02, mixing.g) * step(mixing.g, 0.98);
            wa = smoothstep(0.35, 0.65, wa);
            wg = smoothstep(0.35, 0.65, wg) * (1.0 - wa);
            laneWeight = wa;
            return (a * wa + g * wg + b * (1.0 - wa - wg)) * mixing.b;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma dynamic_branch_fragment _ SAPUWA_RICH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "SapuwaLighting.hlsl"
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; half4 colour : COLOR; float2 lightmap : TEXCOORD1; };
            struct V
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2; half3 mixing : TEXCOORD3; float2 lightmap : TEXCOORD4; half3 sh : TEXCOORD5;
            };
            float _SapuwaRelief;                                 // metres, 0 = flat (Looks.cs)
            V Vert(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w);
                o.mixing = i.colour.rgb * half3(1, 1, 2);        // blue is stored halved, it goes above 1
                o.lightmap = i.lightmap * unity_LightmapST.xy + unity_LightmapST.zw;
                o.sh = SampleSH(o.normalWS);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half lane;
                float2 u = i.positionWS.xz;
                if (SAPUWA_RICH)
                {
                float3 eye = GetCameraPositionWS() - i.positionWS;
                float away = length(eye);
                if (_SapuwaRelief > 0.0 && away < 9.0)               // stones and ruts stand out: the picture moves with its own height
                {
                    float2 lean = eye.xz / (eye.y + 0.35 * away);
                    half high = lerp(Lum(SAMPLE_TEXTURE2D_LOD(_GrassTex, sampler_LaneTex, u * 0.29, 1).rgb) * 2.0, Lum(SAMPLE_TEXTURE2D_LOD(_LaneTex, sampler_LaneTex, u * 0.36, 1).rgb), i.mixing.r);
                    u += lean * ((saturate(high) - 0.5) * _SapuwaRelief * saturate((9.0 - away) / 4.0));
                }
                }
                half3 albedo = GroundColour(u, i.mixing, lane);
                if (SAPUWA_RICH)
                {
                half patches = SapuwaNoise(i.positionWS.xz * 0.55) * 0.6 + SapuwaNoise(i.positionWS.xz * 1.7 + 7.0) * 0.4;
                albedo *= 0.86 + 0.28 * patches;                     // drier and damper earth, without any picture that could repeat
                }
                half3 nl = UnpackNormalScale(SAMPLE_TEXTURE2D(_LaneNor, sampler_LaneNor, u * 0.36), _Depth);
                half3 ng = UnpackNormalScale(SAMPLE_TEXTURE2D(_GrassNor, sampler_LaneNor, u * 0.29), _Depth);
                half3 nt = lerp(ng, nl, lane);
                half3 n = normalize(i.normalWS);
                half3 bitangent = cross(n, i.tangentWS.xyz) * i.tangentWS.w;
                n = normalize(nt.x * i.tangentWS.xyz + nt.y * bitangent + nt.z * n);
                GIParams gi = (GIParams)0;
                gi.staticLightmapUV = i.lightmap;
                gi.vertexSH = i.sh;
                gi.normalWS = n;
                gi.positionWS = i.positionWS;
                gi.positionSS = i.positionCS.xy;
                URP_LIGHT_ACCUM3 baked; half4 shadowMask;
                InitializeBakedGI(gi, baked, shadowMask);
                Light sun = SapuwaSun(i.positionWS, shadowMask);
                half3 c = albedo * (baked + sun.color * (sun.distanceAttenuation * sun.shadowAttenuation * saturate(dot(n, sun.direction))));
                return half4(BlendDistanceFog(c, i.positionCS), 1);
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
            float4 Vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "Meta"
            Tags { "LightMode" = "Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 positionOS : POSITION; half4 colour : COLOR; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; };
            struct V { float4 positionCS : SV_POSITION; float2 u : TEXCOORD0; half3 mixing : TEXCOORD1; };
            V Vert(A i)
            {
                V o;
                o.positionCS = UnityMetaVertexPosition(i.positionOS.xyz, i.uv1, i.uv2);
                o.u = TransformObjectToWorld(i.positionOS.xyz).xz;
                o.mixing = i.colour.rgb * half3(1, 1, 2);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half lane;
                MetaInput m = (MetaInput)0;
                m.Albedo = GroundColour(i.u, i.mixing, lane);
                return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
}
