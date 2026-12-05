Shader "Sin/Lookdev/Valley Mist"
{
    Properties { _ValleyY ("Mist shelf (world m)", Float) = 20 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/_Project/Shaders/BirchfoldEastStreamClouds.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _ValleyY;
            CBUFFER_END
            float _EastStreamCloudVisibility;
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float d = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    bool sky = d < .000001;
                #else
                    bool sky = d > .999999;
                    d = lerp(UNITY_NEAR_CLIP_VALUE, 1, d);
                #endif
                float3 p = ComputeWorldSpacePosition(uv, d, UNITY_MATRIX_I_VP);
                float3 eye = GetCameraPositionWS();
                if (sky) {
                    if (_EastStreamCloudVisibility>.5) {
                        float3 ray=normalize(ComputeWorldSpacePosition(uv,.5,UNITY_MATRIX_I_VP)-eye);
                        return half4(EastStreamCloudSky(ray,unity_FogColor.rgb),1);
                    }
                    float elevation = saturate((IsPerspectiveProjection() ? normalize(p-eye) : GetViewForwardDir()).y);
                    return half4(unity_FogColor.rgb * lerp(half3(1.13,1.10,1.06),half3(.49,.64,.82),sqrt(elevation)),1);
                }
                float distanceFog = 1 - exp2(-max(0, distance(eye, p) - 18) * .011);
                float lowAir = exp2(-max(0, (p.y + eye.y)*.5 - _ValleyY) * .085);
                return half4(unity_FogColor.rgb, .19 * distanceFog * lowAir);
            }
            ENDHLSL
        }
    }
}
