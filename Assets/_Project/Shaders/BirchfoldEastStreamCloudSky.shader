Shader "Sin/Lookdev/East Stream Cloud Sky"
{
    Properties
    {
        _ZenithColor("Zenith", Color) = (.23529412,.30196078,.38823529,1)
        _HorizonColor("Horizon (shared with linear fog)", Color) = (.59215686,.56078431,.51764706,1)
        _NadirColor("Nadir", Color) = (.36862745,.34901961,.32549020,1)
        _HorizonExponent("Horizon exponent", Range(.1,4)) = .85
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "BirchfoldSkyGradient.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _ZenithColor, _HorizonColor, _NadirColor;
            float _HorizonExponent;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Name "Sky"
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            struct Attributes { float3 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o = (Varyings)0; UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.direction = TransformObjectToWorldDir(v.positionOS, false);
                return o;
            }
            #include "BirchfoldEastStreamClouds.hlsl"
            float4 Frag(Varyings i) : SV_Target
            {
                return float4(EastStreamCloudSky(normalize(i.direction),BirchfoldHorizon(_HorizonColor.rgb)),1);
            }
            ENDHLSL
        }
    }
}
