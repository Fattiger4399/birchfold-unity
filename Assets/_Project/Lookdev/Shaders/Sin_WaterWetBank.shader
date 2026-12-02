Shader "Sin/Lookdev/Stream Wet Bank"
{
    Properties { _Smoothness ("Wet smoothness", Range(.75,.9)) = .86 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Name "ThinWaterFilm"
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off ZTest Always
            // Keep the terrain albedo and detail; add specular radiance while darkening the dry substrate.
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Smoothness;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 patch:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; float2 patch:TEXCOORD3; half fog:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o; UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(i.pos.xyz); o.pos=p.positionCS; o.ws=p.positionWS;
                o.n=TransformObjectToWorldNormal(i.normal); o.uv=i.uv; o.patch=i.patch; o.fog=ComputeFogFactor(o.pos.z); return o;
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float r=max(abs(i.patch.x),abs(i.patch.y));
                half wet=(1-smoothstep(.03,1,i.uv.x))*(1-smoothstep(18,20,r));
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                    wet*=ComputeFogIntensity(i.fog);
                #endif
                half3 n=normalize(i.n), view=GetWorldSpaceNormalizeViewDir(i.ws);
                float2 screen=GetNormalizedScreenSpaceUV(i.pos); float raw=SampleSceneDepth(screen);
                float sceneEye=IsPerspectiveProjection() ? LinearEyeDepth(raw,_ZBufferParams) : LinearDepthToEyeDepth(raw);
                // Project the film onto the visible ground: terrain LOD and collider triangles are not identical.
                float rayGap=abs(sceneEye+TransformWorldToView(i.ws).z)/max(.01,dot(view,-GetViewForwardDir()));
                wet*=(1-smoothstep(.025,.095,rayGap*abs(dot(view,n))))*(1-smoothstep(.16,.42,rayGap));
                half smoothness=lerp(.75h,_Smoothness,wet);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
                half spec=pow(saturate(dot(n,SafeNormalize(view+sun.direction))),exp2(2+6*smoothness));
                half f=.016+.10*pow(1-saturate(dot(view,n)),5);
                half3 env=GlossyEnvironmentReflection(reflect(-view,n),i.ws,1-smoothness,1,screen);
                half3 glint=sun.color*sun.shadowAttenuation*sun.distanceAttenuation*spec*.10;
                return half4(wet*(env*f+glint),1-wet*.31);
            }
            ENDHLSL
        }
    }
}
