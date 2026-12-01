Shader "Birchfold/Autumn Groundcover"
{
    Properties
    {
        [MainTexture] _BaseMap("Baked blade atlas", 2D) = "white" {}
        [Normal] _BumpMap("Baked blade normal", 2D) = "bump" {}
        [HideInInspector] _BaseColor("Color", Color) = (1,1,1,1)
        [HideInInspector] _HeightPlane("Mesh position to normalized root height", Vector) = (0,1,0,0)
        [HideInInspector] _BumpScale("Normal strength", Float) = 0.75
        [HideInInspector] _Smoothness("Fixed foliage smoothness", Float) = 0.02
        [HideInInspector] _Cutoff("Cutout", Float) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        ZWrite On
        HLSLINCLUDE
        #define _ALPHATEST_ON 1
        #define _NORMALMAP 1
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/SurfaceInput.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _HeightPlane;
            half4 _BaseColor;
            half _BumpScale, _Cutoff, _Smoothness;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1;
                half4 tangentWS : TEXCOORD2; float4 uvHeightHue : TEXCOORD3; half4 fogLight : TEXCOORD4;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord : TEXCOORD5;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS; o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                // The instanced pivot is stable across draw batches, LODs, cameras and reloads.
                float3 seed = frac(TransformObjectToWorld(float3(0,0,0)).xzz * float3(.1031,.11369,.13787));
                seed += dot(seed, seed.yzx + 19.19);
                o.uvHeightHue = float4(TRANSFORM_TEX(v.uv, _BaseMap), saturate(dot(v.positionOS, _HeightPlane)), frac((seed.x + seed.y)*seed.z));
                o.fogLight = half4(ComputeFogFactor(p.positionCS.z), VertexLighting(p.positionWS, n.normalWS));
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    o.shadowCoord = GetShadowCoord(p);
                #endif
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 atlas = SampleAlbedoAlpha(i.uvHeightHue.xy, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap));
                Alpha(atlas.a, _BaseColor, _Cutoff);
                half h = smoothstep(.03h,.86h,i.uvHeightHue.z), hue = i.uvHeightHue.w;
                half3 olive = lerp(half3(.138h,.160h,.045h), half3(.296h,.237h,.073h), hue);
                half grain = clamp(dot(atlas.rgb, half3(.21h,.72h,.07h)) * 4.1h + .41h, .44h, 1.38h);
                SurfaceData s = (SurfaceData)0;
                s.albedo = olive * grain * lerp(half3(.48h,.50h,.42h), half3(1.12h,1.04h,.93h), h);
                s.smoothness = .02h; // No gloss-map or atlas alpha can raise the highlight.
                s.occlusion = lerp(.55h,1.0h,h); s.alpha = 1;
                half3 normalTS = SampleNormal(i.uvHeightHue.xy, TEXTURE2D_ARGS(_BumpMap,sampler_BumpMap), _BumpScale);
                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, half3x3(i.tangentWS.xyz, i.tangentWS.w * cross(i.normalWS,i.tangentWS.xyz), i.normalWS)));
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    d.shadowCoord = i.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(d.normalWS); d.shadowMask = half4(1,1,1,1); d.vertexLighting = i.fogLight.yzw;
                half4 c = UniversalFragmentPBR(d,s);
                c.rgb = MixFog(c.rgb, InitializeInputDataFog(float4(i.positionWS,1),i.fogLight.x));
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
