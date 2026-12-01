Shader "Birchfold/Vista Haze"
{
    Properties
    {
        [MainTexture] _BaseMap("Surveyed albedo", 2D) = "white" {}
        _ZenithColor("Zenith", Color) = (.23529412,.30196078,.38823529,1)
        _HorizonColor("Horizon (shared with linear fog)", Color) = (.59215686,.56078431,.51764706,1)
        _NadirColor("Nadir", Color) = (.36862745,.34901961,.32549020,1)
        _HorizonExponent("Horizon exponent", Range(.1,4)) = .85
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "BirchfoldSkyGradient.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _ZenithColor, _HorizonColor, _NadirColor;
            float _HorizonExponent;
        CBUFFER_END
        float3 BirchfoldVistaColor(float3 matte, float3 fog, float3 sky, float depth, float2 fogParamsZW, float2 uv)
        {
            // FBX UV covers 2800 m square, centered on the 500 x 325 m survey. Match URP exactly at its edge.
            float2 metres = abs(uv - .5) * 2800;
            float outside = length(max(metres - float2(250,162.5), 0));
            float3 local = lerp(fog, matte, saturate(depth * fogParamsZW.x + fogParamsZW.y));
            float visibility = rcp(1 + max(0, depth - 75) / 390);
            float3 ridges = lerp(sky, matte, visibility);
            // Feather only the outer flat rim back to the sky at this elevation, not every distant peak to grey.
            ridges = lerp(ridges, sky, smoothstep(1230, 1400, max(metres.x, metres.y)));
            return lerp(local, ridges, smoothstep(0, 300, outside));
        }
        ENDHLSL
        Pass
        {
            Name "MatteVista"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            struct Attributes { float3 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o = (Varyings)0; UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS); o.uv = v.uv;
                return o;
            }
            float4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float3 matte = albedo * (.84 + .16 * saturate(dot(normalize(i.normalWS), float3(-.72,.38,-.58))));
                float y = -GetWorldSpaceNormalizeViewDir(i.positionWS).y;
                float3 horizon = BirchfoldHorizon(_HorizonColor.rgb);
                float3 sky = BirchfoldSky(y, _ZenithColor.rgb, horizon, _NadirColor.rgb, _HorizonExponent);
                float depth = max(0, -TransformWorldToView(i.positionWS).z - _ProjectionParams.y);
                float2 localFog = float2(0,1);
                #if defined(FOG_LINEAR)
                    if (IsFogEnabled()) localFog = unity_FogParams.zw;
                #endif
                return float4(BirchfoldVistaColor(matte, horizon, sky, depth, localFog, i.uv), 1);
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
