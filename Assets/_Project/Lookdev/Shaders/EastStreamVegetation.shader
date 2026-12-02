Shader "Birchfold/Lookdev/East Stream Vegetation"
{
    Properties
    {
        [MainTexture] _BaseMap("Leaf/blade albedo & coverage",2D)="white" {}
        [Normal] _BumpMap("Surface normal",2D)="bump" {}
        _Tint("Cool growth",Color)=(.62,.67,.34,1)
        _DryTint("Warm tips",Color)=(.85,.75,.43,1)
        _Cutoff("Cutout",Range(0,1))=.45
        _Wind("Tip displacement (m)",Range(0,.065))=.035
        _AtlasLift("Compensate Birchfold dark baked blade atlases",Range(0,1))=0
        [HideInInspector] _HeightPlane("Mesh to root height",Vector)=(0,1,0,0)
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True"}
        Cull Off ZWrite On
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _HeightPlane;
            half4 _Tint, _DryTint;
            half _Cutoff, _Wind, _AtlasLift;
        CBUFFER_END
        struct A {float4 vertex:POSITION; float3 normal:NORMAL; float4 tangent:TANGENT; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct V {
            float4 clipPos:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half4 tangent:TEXCOORD2; float4 uvHeightHue:TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };
        V Vert(A a)
        {
            V o=(V)0; UNITY_SETUP_INSTANCE_ID(a); UNITY_TRANSFER_INSTANCE_ID(a,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.world=TransformObjectToWorld(a.vertex.xyz);
            float2 xz=GetAbsolutePositionWS(o.world).xz;
            float height=saturate(dot(a.vertex,_HeightPlane));
            float phase=dot(xz,float2(.68,.32));
            float flex=height*height * _Wind * (.7*sin(_Time.y*1.15+phase)+.3*sin(_Time.y*2.13+phase*2.4));
            o.world.xz+=float2(1,.4)*flex;
            o.clipPos=TransformWorldToHClip(o.world);
            VertexNormalInputs n=GetVertexNormalInputs(a.normal,a.tangent);
            o.normal=n.normalWS; o.tangent=half4(n.tangentWS,a.tangent.w*GetOddNegativeScale());
            o.uvHeightHue=float4(TRANSFORM_TEX(a.uv,_BaseMap),height,.5+.25*sin(dot(xz,float2(.19,.13)))+.25*sin(dot(xz,float2(-.34,.27))));
            return o;
        }
        half4 Surface(V i) { half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uvHeightHue.xy); clip(tex.a-_Cutoff); return tex; }
        half3 ShadingNormal(V i) {
            half3 tangentNormal=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uvHeightHue.xy),.45h);
            return NormalizeNormalPerPixel(TransformTangentToWorld(tangentNormal,half3x3(i.tangent.xyz,cross(i.normal,i.tangent.xyz)*i.tangent.w,i.normal)));
        }
        half4 Depth(V i):SV_Target { Surface(i); return 0; }
        ENDHLSL
        Pass
        {
            Name "ForwardLit" Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex=Surface(i); half h=smoothstep(.02h,.8h,i.uvHeightHue.z);
                half3 tint=lerp(_Tint.rgb,_DryTint.rgb,saturate(i.uvHeightHue.w*.75h+h*.25h));
                SurfaceData s=(SurfaceData)0;
                half3 scanned=tex.rgb*lerp(1.h,tint*1.5h,.24h);
                half3 adjusted=tint*clamp(.42h+Luminance(tex.rgb)*3.0h,.45h,1.45h);
                s.albedo=lerp(scanned,adjusted,_AtlasLift)*lerp(.57h,1.h,h);
                s.occlusion=lerp(.52h,1.h,h); s.smoothness=.02h; s.alpha=1;
                InputData d=(InputData)0;
                d.positionWS=i.world; d.normalWS=ShadingNormal(i); d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
                d.shadowCoord=TransformWorldToShadowCoord(i.world); d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.clipPos);
                d.bakedGI=SampleSH(d.normalWS); d.shadowMask=1;
                half3 col=UniversalFragmentPBR(d,s).rgb;
                Light sun=GetMainLight(d.shadowCoord,i.world,d.shadowMask);
                half passLight=.22h*h*pow(saturate(-dot(sun.direction,d.viewDirectionWS)),2.h)*(.35h+.65h*saturate(-dot(sun.direction,d.normalWS)));
                col+=s.albedo*half3(1.2h,1.07h,.71h)*sun.color*(passLight*sun.distanceAttenuation*sun.shadowAttenuation);
                return half4(MixFog(col,InitializeInputDataFog(float4(i.world,1),ComputeFogFactor(i.clipPos.z))),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Shadow
            #pragma fragment Depth
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            float3 _LightDirection, _LightPosition;
            V Shadow(A a) {
                V o=Vert(a);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 dir=SafeNormalize(_LightPosition-o.world);
                #else
                    float3 dir=_LightDirection;
                #endif
                o.clipPos=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.world,o.normal,dir))); return o;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment DepthZ
            #pragma multi_compile_instancing
            float DepthZ(V i):SV_Target { Surface(i); return i.clipPos.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags {"LightMode"="DepthNormalsOnly"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Norm
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Norm(V i):SV_Target { Surface(i); half3 n=ShadingNormal(i);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
