Shader "Sin/Lookdev/Scanned Ground"
{
    Properties
    {
        _Color0("Color 0",2D)="white" {}
        [Normal] _NormalGL0("NormalGL 0",2D)="bump" {}
        _Roughness0("Roughness 0",2D)="white" {}
        _AO0("AO 0",2D)="white" {}
        _Scale0("Tiles / metre 0",Float)=.5
        _Color1("Color 1",2D)="white" {}
        [Normal] _NormalGL1("NormalGL 1",2D)="bump" {}
        _Roughness1("Roughness 1",2D)="white" {}
        _AO1("AO 1",2D)="white" {}
        _Scale1("Tiles / metre 1",Float)=.5
        _Color2("Color 2",2D)="white" {}
        [Normal] _NormalGL2("NormalGL 2",2D)="bump" {}
        _Roughness2("Roughness 2",2D)="white" {}
        _AO2("AO 2",2D)="white" {}
        _Scale2("Tiles / metre 2",Float)=.5
        _Color3("Color 3",2D)="white" {}
        [Normal] _NormalGL3("NormalGL 3",2D)="bump" {}
        _Roughness3("Roughness 3",2D)="white" {}
        _AO3("AO 3",2D)="white" {}
        _Scale3("Tiles / metre 3",Float)=.5
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" "RenderType"="Opaque"}
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        SAMPLER(sampler_Color0);
        TEXTURE2D(_Color0); TEXTURE2D(_NormalGL0); TEXTURE2D(_Roughness0); TEXTURE2D(_AO0);
        TEXTURE2D(_Color1); TEXTURE2D(_NormalGL1); TEXTURE2D(_Roughness1); TEXTURE2D(_AO1);
        TEXTURE2D(_Color2); TEXTURE2D(_NormalGL2); TEXTURE2D(_Roughness2); TEXTURE2D(_AO2);
        TEXTURE2D(_Color3); TEXTURE2D(_NormalGL3); TEXTURE2D(_Roughness3); TEXTURE2D(_AO3);
        CBUFFER_START(UnityPerMaterial)
            float _Scale0,_Scale1,_Scale2,_Scale3;
        CBUFFER_END
        struct A {float3 pos:POSITION; float3 normal:NORMAL; half4 layers:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct V {float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half4 layers:TEXCOORD2; float fog:TEXCOORD3; };
        V Vert(A a) { UNITY_SETUP_INSTANCE_ID(a); V o; o.world=TransformObjectToWorld(a.pos);o.pos=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normal);o.layers=a.layers;o.fog=ComputeFogFactor(o.pos.z);return o; }
        void Edge(V i) {
            float2 border=20-abs(i.world.xz-float2(330,37));
            clip(saturate(min(border.x,border.y)) - InterleavedGradientNoise(i.pos.xy,0));
        }
        half3 ToWorld(half3 ts, half3 normal) {
            half3 t=normalize(half3(1,0,0)-normal*normal.x);
            return normalize(t*ts.x+cross(t,normal)*ts.y+normal*ts.z);
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags {"LightMode"="UniversalForwardOnly"}
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(V i):SV_Target {
                Edge(i); half3 color=0,ts=0; half roughness=0,ao=0;
                float2 uv0=i.world.xz*_Scale0;
                color+=i.layers.r*SAMPLE_TEXTURE2D(_Color0,sampler_Color0,uv0).rgb;
                ts+=i.layers.r*UnpackNormal(SAMPLE_TEXTURE2D(_NormalGL0,sampler_Color0,uv0));
                roughness+=i.layers.r*SAMPLE_TEXTURE2D(_Roughness0,sampler_Color0,uv0).r;
                ao+=i.layers.r*SAMPLE_TEXTURE2D(_AO0,sampler_Color0,uv0).r;
                float2 uv1=i.world.xz*_Scale1;
                color+=i.layers.g*SAMPLE_TEXTURE2D(_Color1,sampler_Color0,uv1).rgb;
                ts+=i.layers.g*UnpackNormal(SAMPLE_TEXTURE2D(_NormalGL1,sampler_Color0,uv1));
                roughness+=i.layers.g*SAMPLE_TEXTURE2D(_Roughness1,sampler_Color0,uv1).r;
                ao+=i.layers.g*SAMPLE_TEXTURE2D(_AO1,sampler_Color0,uv1).r;
                float2 uv2=i.world.xz*_Scale2;
                color+=i.layers.b*SAMPLE_TEXTURE2D(_Color2,sampler_Color0,uv2).rgb;
                ts+=i.layers.b*UnpackNormal(SAMPLE_TEXTURE2D(_NormalGL2,sampler_Color0,uv2));
                roughness+=i.layers.b*SAMPLE_TEXTURE2D(_Roughness2,sampler_Color0,uv2).r;
                ao+=i.layers.b*SAMPLE_TEXTURE2D(_AO2,sampler_Color0,uv2).r;
                float2 uv3=i.world.xz*_Scale3;
                color+=i.layers.a*SAMPLE_TEXTURE2D(_Color3,sampler_Color0,uv3).rgb;
                ts+=i.layers.a*UnpackNormal(SAMPLE_TEXTURE2D(_NormalGL3,sampler_Color0,uv3));
                roughness+=i.layers.a*SAMPLE_TEXTURE2D(_Roughness3,sampler_Color0,uv3).r;
                ao+=i.layers.a*SAMPLE_TEXTURE2D(_AO3,sampler_Color0,uv3).r;
                SurfaceData s=(SurfaceData)0; s.albedo=color;s.smoothness=(1-roughness)*lerp(.39h,.78h,i.layers.b);s.occlusion=lerp(.55h,1.h,ao);s.alpha=1;
                InputData d=(InputData)0;d.positionWS=i.world;d.normalWS=ToWorld(ts,normalize(i.normal));d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.world);
                d.bakedGI=SampleSH(d.normalWS);d.shadowCoord=TransformWorldToShadowCoord(i.world);d.shadowMask=1;d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.pos);
                return half4(MixFog(UniversalFragmentPBR(d,s).rgb,i.fog),1);
            }
            ENDHLSL
        }
        Pass {
            Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            float Depth(V i):SV_Target {Edge(i);return i.pos.z;}
            ENDHLSL
        }
        Pass {
            Name "DepthNormals" Tags {"LightMode"="DepthNormalsOnly"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Norm
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            half4 Norm(V i):SV_Target {Edge(i);half3 n=normalize(i.normal);
            #if defined(_GBUFFER_NORMALS_OCT)
                return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
            #else
                return half4(n,0);
            #endif
            }
            ENDHLSL
        }
    }
}
