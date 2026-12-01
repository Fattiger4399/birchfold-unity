Shader "Sin/BattleVFX/WaterDragonFlow"
{
    Properties
    {
        _BaseColor("Deep current / opacity", Color) = (.035,.43,.67,.75)
        [HDR] _FoamColor("Foam and eyes", Color) = (.57,1.25,1.42,1)
        _FlowSpeed("Forward flow (m/s)", Float) = 3.4
        [NoScaleOffset] _FbmTex("Water displacement (R)", 2D) = "gray" {}
        [NoScaleOffset] _VoronoiTex("Bright foam ridges (R)", 2D) = "black" {}
        [HideInInspector] _VisibleLength("Revealed metres", Float) = 12
        [HideInInspector] _Fade("Aftermath opacity", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _FORWARD_PLUS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_FbmTex); SAMPLER(sampler_FbmTex);
            TEXTURE2D(_VoronoiTex); SAMPLER(sampler_VoronoiTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _FoamColor;
                float _FlowSpeed, _VisibleLength, _Fade;
            CBUFFER_END
            struct Input { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 flowUV : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings {
                float4 positionCS : SV_POSITION; float2 flowUV : TEXCOORD0; float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2; float3 detail : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Input i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = i.positionOS.xyz;
                float body = smoothstep(1.2, 2.9, -p.z) * smoothstep(0, 2, p.z + 12);
                float phase=p.z*1.58 - _Time.y*5.6;
                p.x += .14 * body * sin(phase);
                p.y += .09 * body * cos(phase*1.19);
                float2 uv = i.flowUV*float2(.39,1.47) - float2(_Time.y*_FlowSpeed*.33,0);
                float noise = SAMPLE_TEXTURE2D_LOD(_FbmTex,sampler_FbmTex,uv,1).r;
                p += i.normalOS * ((noise-.5)*.22) * body;
                VertexPositionInputs v = GetVertexPositionInputs(p);
                o.positionCS = v.positionCS; o.positionWS = v.positionWS; o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.flowUV = uv; o.detail = float3(i.positionOS.z,i.color.r,-v.positionVS.z);
                return o;
            }
            float EyeZ(float2 uv)
            {
                float raw=SampleSceneDepth(uv);
                return IsPerspectiveProjection() ? LinearEyeDepth(raw,_ZBufferParams) : LinearDepthToEyeDepth(raw);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float edge=i.detail.x+_VisibleLength; clip(edge);
                float2 uv=i.flowUV;
                float a=SAMPLE_TEXTURE2D(_FbmTex,sampler_FbmTex,uv*.89).r;
                float b=SAMPLE_TEXTURE2D(_FbmTex,sampler_FbmTex,uv*2.13+float2(a*.41,_Time.y*.23)).r;
                float2 warp=float2(a,b)-.5;
                float ridges=SAMPLE_TEXTURE2D(_VoronoiTex,sampler_VoronoiTex,uv*float2(.83,1.12)+warp*.38).r;
                float veins=SAMPLE_TEXTURE2D(_VoronoiTex,sampler_VoronoiTex,uv*2.4-warp*.22).r;
                float foam=smoothstep(.21,.77,ridges*lerp(.5,1.35,a) + veins*.24);
                half3 n=normalize(i.normalWS), v=GetWorldSpaceNormalizeViewDir(i.positionWS);
                n=normalize(n+half3(warp.x*.24,0,warp.y*.29));
                half rim=pow(1-saturate(dot(n,v)),2.65);
                Light sun=GetMainLight();
                half spec=pow(saturate(dot(n,SafeNormalize(v+sun.direction))),66)*saturate(n.y*.65+.52);
                float2 screenUV=GetNormalizedScreenSpaceUV(i.positionCS);
                float gap=_CameraDepthTexture_TexelSize.z>1 ? EyeZ(screenUV)-i.detail.z : 1;
                float2 nVS=mul((float3x3)UNITY_MATRIX_V,n).xy;
                float2 offset=(nVS*.011 + warp*.012)*saturate(gap*2)*(1-foam*.88);
                offset.x*=_ScaledScreenParams.y/_ScaledScreenParams.x;
                float2 refractUV=clamp(screenUV+offset,.001,.999);
                if (_CameraDepthTexture_TexelSize.z>1 && EyeZ(refractUV)<i.detail.z) refractUV=screenUV;
                half3 backdrop=_CameraOpaqueTexture_TexelSize.z>1 ? SampleSceneColor(refractUV) : _BaseColor.rgb;
                half3 deep=_BaseColor.rgb * half3(.26,.46,.49);
                half3 body=deep*(.42+.45*a) + backdrop*half3(.13,.38,.42);
                half3 rimTint=lerp(_FoamColor.rgb,half3(.63,1,1),.62);
                half3 foamTint=min(half3(5,5,5),max(half3(.81,.85,.88),_FoamColor.rgb)*3.55);
                half3 col=lerp(body+rimTint*rim*.64,foamTint,saturate(foam*.96 + i.detail.y*i.detail.y*.85));
                col+=sun.color*spec*2.9;
                float opacity=lerp(_BaseColor.a*.62,saturate(_FoamColor.a),saturate(foam*.85 + rim*.65 + i.detail.y*.75));
                float retreat=1-saturate(_Fade), threshold=lerp(-.18,1.01,retreat);
                float breakup=smoothstep(threshold,threshold+.16,saturate(.61*b+.25*a+.14*ridges));
                return half4(col,opacity*breakup*smoothstep(0,.15,edge)*smoothstep(0,.16,gap));
            }
            ENDHLSL
        }
    }
}
