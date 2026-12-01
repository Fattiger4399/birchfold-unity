Shader "Birchfold/Tree Foliage"
{
    Properties
    {
        [MainTexture] _BaseMap("Shoot base color and cutout", 2D) = "white" {}
        _WaxStrength("Sunlit wax strength", Range(0,1)) = 0.20
        _Cutoff("Cutout", Range(0,1)) = 0.45
        _TintA("First tree tint", Color) = (0.74,0.68,0.29,1)
        _TintMiddle("Middle birch tint", Color) = (0.90,0.70,0.29,1)
        _TintB("Last tree tint", Color) = (0.83,0.50,0.19,1)
        [ToggleUI] _ThreeTints("Use middle birch tint", Float) = 1
        _TranslucencyColor("Backlit leaf color", Color) = (1,0.75,0.44,1)
        _TranslucencyPower("Backlight angular falloff", Range(1,8)) = 3
        [ToggleUI] _NeedleErosion("Notch solid spruce card edges", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True" }
        Cull Off
        ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #if defined(LOD_FADE_CROSSFADE)
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
        #endif
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _TintA, _TintMiddle, _TintB, _TranslucencyColor;
            half _Cutoff, _ThreeTints, _TranslucencyPower, _NeedleErosion, _WaxStrength;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION; float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0; half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1; float4 uvCanopySeed : TEXCOORD2;
            #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                half3 vertexLight : TEXCOORD3;
            #endif
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Varyings TreeVertex(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 origin = GetAbsolutePositionWS(TransformObjectToWorld(float3(0,0,0)));
            float3 h = frac(origin.xzz * float3(.1031,.11369,.13787));
            h += dot(h, h.yzx + 19.19);
            float seed = frac((h.x + h.y) * h.z);
            float canopy = saturate(v.color.r);
            o.positionWS = TransformObjectToWorld(v.positionOS);
            float phase = _Time.y * 1.2 + seed * TWO_PI + dot(GetAbsolutePositionWS(o.positionWS) - origin, float3(.43,.76,.21));
            o.positionWS.xz += float2(.010,.004) * (canopy * canopy * sin(phase));
            o.positionCS = TransformWorldToHClip(o.positionWS);
            // Transferred crown-volume normals describe the tree, not the two sides of the card.
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uvCanopySeed = float4(v.uv, canopy, seed);
            #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                o.vertexLight = VertexLighting(o.positionWS, o.normalWS);
            #endif
            return o;
        }
        half CutoutRim(float margin, float footprint)
        {
            // Only the inside pixel footprint that straddles the cutout; a flat alpha plateau has no rim.
            return saturate((footprint - margin) / max(footprint, 1e-5));
        }
        half4 SampleClippedShoot(Varyings i)
        {
            float2 uv = i.uvCanopySeed.xy;
            half4 atlas = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(uv, _BaseMap));
            half rim = CutoutRim(atlas.a - _Cutoff, fwidth(atlas.a));
            if (_NeedleErosion > .5h)
            {
                // UV0 repeats one shoot: pointed ends, broad shoulders at v=.29 and .67, not a unit square.
                float side = abs(uv.x - .5);
                float shoulder = lerp(.480,.475,saturate((uv.y - .29) / .38));
                float width = min(shoulder,min(uv.y * (.480/.29), (1 - uv.y) * (.475/.33)));
                float phase = uv.y * 43 - side * 9 + .18 * sin(uv.y * 67);
                float resolved = 1 - smoothstep(.18,.5,fwidth(phase));
                float notch = .15 + .13 * resolved * cos(TWO_PI * phase);
                float margin = width * (1 - notch) - side;
                // Measure the undistorted shoot to avoid differentiating the notch's own mip filter.
                rim = max(rim, CutoutRim(margin, fwidth(width - side)));
                clip(margin);
            }
            clip(atlas.a - _Cutoff);
            #if defined(LOD_FADE_CROSSFADE)
                LODFadeCrossFade(i.positionCS);
            #endif
            return half4(atlas.rgb, rim);
        }
        float DepthFragment(Varyings i) : SV_Target
        {
            UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            SampleClippedShoot(i);
            return i.positionCS.z;
        }
        ENDHLSL

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TreeVertex
            #pragma fragment TreeFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION

            half3 WrappedLight(Light light, half3 normalWS)
            {
                half wrap = saturate((dot(normalWS, light.direction) + .18h) / 1.18h);
                return light.color * (wrap * light.distanceAttenuation * light.shadowAttenuation);
            }
            half3 LeafSunResponse(Light sun, half3 n, half3 view, half3 albedo, half rim, half directAO)
            {
                half3 sunlight = sun.color * (sun.distanceAttenuation * sun.shadowAttenuation * directAO);
                half NdotL = dot(n, sun.direction);
                // URP Simple Lit's perceptual smoothness conversion, with a lower peak for wax than polished plastic.
                half3 wax = LightingSpecular(sunlight, sun.direction, n, view, .025h, exp2(10 * .26h + 1));
                half towardsSun = saturate(-dot(view, sun.direction));
                half transmit = .25h * rim * saturate(-NdotL) * pow(towardsSun, max(1.0h, _TranslucencyPower));
                return wax * (_WaxStrength * saturate(NdotL)) + _TranslucencyColor.rgb * sunlight * (Luminance(albedo) * transmit);
            }
            half4 TreeFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 shoot = SampleClippedShoot(i);
                half seed = i.uvCanopySeed.w;
                half3 tint = lerp(_TintA.rgb, _TintB.rgb, seed);
                if (_ThreeTints > .5h)
                    tint = lerp(lerp(_TintA.rgb, _TintMiddle.rgb, saturate(seed*2)), _TintB.rgb, saturate(seed*2-1));
                // The 1x1 mip is this atlas's own baseline; retain twig/needle contrast without multiplying two dark greens.
                half mean = Luminance(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, float2(.5,.5), 16).rgb);
                half3 albedo = tint * clamp(1 + (Luminance(shoot.rgb) - mean) / max(mean,.035h), .58h, 1.48h);
                InputData inputData = (InputData)0;
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                half3 n = NormalizeNormalPerPixel(i.normalWS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1,1,1,1));
                half3 direct = WrappedLight(sun,n);
                #if defined(_ADDITIONAL_LIGHTS)
                    #if USE_FORWARD_PLUS
                        [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++lightIndex)
                            direct += WrappedLight(GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1)),n);
                    #endif
                    LIGHT_LOOP_BEGIN(GetAdditionalLightsCount())
                        direct += WrappedLight(GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1)),n);
                    LIGHT_LOOP_END
                #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
                    direct += i.vertexLight;
                #endif
                half3 color = albedo * (SampleSH(n) * ao.indirectAmbientOcclusion + direct * ao.directAmbientOcclusion);
                color += LeafSunResponse(sun, n, GetWorldSpaceNormalizeViewDir(i.positionWS), albedo, shoot.a, ao.directAmbientOcclusion);
                color *= lerp(.70h, 1.0h, i.uvCanopySeed.z);
                return half4(MixFog(color, InitializeInputDataFog(float4(i.positionWS,1),0)), 1);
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
            #pragma vertex TreeShadowVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            Varyings TreeShadowVertex(Attributes v)
            {
                Varyings o = TreeVertex(v);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = SafeNormalize(_LightPosition - o.positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                // Use URP's bias direction, but don't pull thin, double-sided sprays apart at cascade boundaries.
                float3 bias = ApplyShadowBias(o.positionWS, o.normalWS, lightDir) - o.positionWS;
                bias *= min(1.0, .012 * rsqrt(max(dot(bias,bias),1e-10)));
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(o.positionWS + bias));
                return o;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TreeVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormalsOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TreeVertex
            #pragma fragment NormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile _ LOD_FADE_CROSSFADE
            #pragma instancing_options renderinglayer
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            void NormalsFragment(Varyings i, out half4 normal : SV_Target0
            #if defined(_WRITE_RENDERING_LAYERS)
                , out float4 layers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                SampleClippedShoot(i);
                float3 n = normalize(float3(i.normalWS));
                #if defined(_GBUFFER_NORMALS_OCT)
                    normal = half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n) * .5 + .5)),0);
                #else
                    normal = half4(n,0);
                #endif
                #if defined(_WRITE_RENDERING_LAYERS)
                    layers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()),0,0,0);
                #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
