Shader "Sin/BattleVFX/SpellFX"
{
    Properties
    {
        [NoScaleOffset] _FbmTex("Turbulent FBM (R)", 2D) = "gray" {}
        [NoScaleOffset] _VoronoiTex("Bright cell ridges (R)", 2D) = "black" {}
        [NoScaleOffset] _SmokeTex("Smoke cloud (R)", 2D) = "white" {}
        [NoScaleOffset] _SplatTex("Splatter (R)", 2D) = "white" {}
        [NoScaleOffset] _StreakTex("Vertical spark (R)", 2D) = "white" {}
        [HideInInspector] _FxMode("Renderer mode", Float) = 0
        [HideInInspector][HDR] _FxTint("Linear HDR tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_FbmTex); SAMPLER(sampler_FbmTex);
            TEXTURE2D(_VoronoiTex); SAMPLER(sampler_VoronoiTex);
            TEXTURE2D(_SmokeTex); SAMPLER(sampler_SmokeTex);
            TEXTURE2D(_SplatTex); SAMPLER(sampler_SplatTex);
            TEXTURE2D(_StreakTex); SAMPLER(sampler_StreakTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _FxTint;
                float _FxMode;
            CBUFFER_END
            struct Input {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR;
                float4 uv : TEXCOORD0; float4 detail : TEXCOORD1; float3 velocity : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings {
                float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0;
                float4 detail : TEXCOORD1; float3 p : TEXCOORD2; float3 n : TEXCOORD3; float3 viewWS : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            float Fbm(float2 uv) { return SAMPLE_TEXTURE2D(_FbmTex,sampler_FbmTex,uv).r; }
            float Ridges(float2 uv) { return SAMPLE_TEXTURE2D(_VoronoiTex,sampler_VoronoiTex,uv).r; }
            float Contact(float4 cs, float eyeZ, float metres)
            {
                if (_CameraDepthTexture_TexelSize.z <= 1) return 1;
                float d = SampleSceneDepth(GetNormalizedScreenSpaceUV(cs));
                float sceneZ = IsPerspectiveProjection() ? LinearEyeDepth(d,_ZBufferParams) : LinearDepthToEyeDepth(d);
                return smoothstep(0,metres,sceneZ-eyeZ);
            }
            Varyings Vert(Input i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o = (Varyings)0;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = i.positionOS.xyz;
                bool mote = i.uv.z > 0;
                int kind = mote ? (int)i.detail.x : (int)_FxMode;
                if (kind == 1 || kind == 13)
                {
                    float2 flow = float2(_Time.y*.32,-_Time.y*.73);
                    float a = SAMPLE_TEXTURE2D_LOD(_FbmTex,sampler_FbmTex,p.xy*1.4+flow,0).r;
                    float b = SAMPLE_TEXTURE2D_LOD(_FbmTex,sampler_FbmTex,p.zy*2.3-flow.yx,0).r;
                    p += i.normalOS * ((a+b-1)*.18 + .018*sin(p.y*14+flow.x*16)) * (kind == 1 ? 1 : .35);
                }
                float3 ws = TransformObjectToWorld(p);
                float3 vs = TransformWorldToView(ws);
                if (mote)
                {
                    float2 offset = (i.uv.xy*2-1)*i.uv.zw;
                    float angle = 6.28318*i.detail.z + i.detail.y*(i.detail.z-.5)*1.6;
                    float s,c; sincos(angle,s,c);
                    if (kind == 9) { ws.xz += float2(c*offset.x - s*offset.y,s*offset.x+c*offset.y); vs=TransformWorldToView(ws); }
                    else if (kind == 5 || kind == 7)
                    {
                        float2 v = mul((float3x3)UNITY_MATRIX_V,i.velocity).xy;
                        float2 dir = dot(v,v) > .0001 ? normalize(v) : float2(0,1);
                        vs.xy += float2(dir.y,-dir.x)*offset.x + dir*offset.y;
                    }
                    else if (kind == 4 || kind == 6 || kind == 12) vs.xy += offset;
                    else vs.xy += float2(c*offset.x-s*offset.y,s*offset.x+c*offset.y);
                }
                o.positionCS = mul(UNITY_MATRIX_P,float4(vs,1));
                o.detail = float4(kind,i.detail.yz,-vs.z);
                o.p = p; o.n = TransformObjectToWorldNormal(i.normalOS); o.viewWS = GetWorldSpaceViewDir(ws);
                o.uv = i.uv.xy;
                o.color = kind == 1 || kind == 13 ? _FxTint : i.color * _FxTint;
                return o;
            }
            half4 Frag(Varyings i, FRONT_FACE_TYPE front : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                int kind = (int)round(i.detail.x);
                float2 uv=i.uv, q=uv*2-1;
                float age=i.detail.y, seed=i.detail.z, time=_Time.y, r=length(q);
                half3 rgb=i.color.rgb; float alpha=i.color.a, soft=.11;
                if (kind==1 || kind==13)
                {
                    if (!IS_FRONT_VFACE(front,true,false)) discard;
                    float2 flow=float2(i.p.x+i.p.z*.61,i.p.y)*2 - float2(time*.27,time*1.9);
                    float a=Fbm(flow), b=Fbm(flow*2.6+a*.65);
                    float veins=Ridges(flow*.7+float2(b,a)*.24);
                    float rim=pow(1-saturate(dot(normalize(i.n),normalize(i.viewWS))),2.2);
                    if (kind==1)
                    {
                        float molten=smoothstep(.28,.79,a*.63+b*.37+veins*.27);
                        rgb=lerp(half3(.105,.013,.003),i.color.rgb,molten);
                        rgb=lerp(rgb,half3(5.5,4.4,1.65),saturate(veins*molten + rim*.38));
                    }
                    else rgb=lerp(half3(.003,.0015,.012),i.color.rgb,saturate(veins*(rim*1.4+.08)+rim*rim*.36));
                }
                else if (kind==0 || kind==2 || kind==14)
                {
                    if (kind==14) clip(.64-frac(uv.x*2)); // tiled world-metre movement dashes
                    float band=1-abs(q.y);
                    if(kind==2)
                    {
                        float n=Fbm(float2(uv.x*2.4-time*2.6,uv.y*1.2));
                        band -= .55*n;
                        rgb=lerp(rgb*.18,rgb,smoothstep(.05,.7,band));
                    }
                    alpha*=smoothstep(0,.42,band); soft=.023;
                }
                else
                {
                    float2 seedUV=float2(seed,frac(seed*19.63));
                    float noise=Fbm(uv*1.8+seedUV+float2(time*.08,-age*.46));
                    // Alpha is a lifetime input, not just a final multiplier: old motes break into holes.
                    float death=saturate(age*age + (1-saturate(alpha))*.13);
                    if(kind==3 || kind==12 || kind==6)
                    {
                        float2 warp=float2(noise-.5,Fbm(uv.yx*2-seedUV+age*.23)-.5);
                        float cloud=SAMPLE_TEXTURE2D(_SmokeTex,sampler_SmokeTex,saturate(uv+warp*.16)).r;
                        float density=cloud*(1-smoothstep(.65,1.02,r))*(.62+noise*.55);
                        alpha*=smoothstep(death*.71,death*.71+.13,density)*saturate(density*1.8);
                        rgb*=.58+.72*noise;
                        if(kind==3) rgb+=half3(.135,.033,.005)*(1-uv.y)*smoothstep(.28,.82,cloud)*(1-age);
                        soft=kind==6 ? .48 : .33;
                    }
                    else if(kind==4)
                    {
                        float2 stream=float2(uv.x*.82+seed,uv.y-time*2.8+seed);
                        float n=Fbm(stream*1.7), tongue=1-abs(q.x+(n-.5)*.98)-uv.y*.62;
                        float field=tongue+(Fbm(stream*3+n)-.5)*.73;
                        alpha*=smoothstep(.05+death*.6,.34+death*.6,field)*(1-smoothstep(.67,1,r));
                        rgb=lerp(rgb*.17,rgb,saturate(field));
                    }
                    else if(kind==5 || kind==7)
                    {
                        float blade=SAMPLE_TEXTURE2D(_StreakTex,sampler_StreakTex,saturate(float2(.5+q.x*.081,uv.y))).r;
                        if(kind==5) alpha*=blade*(1-smoothstep(.26,1,abs(q.x)))*(1-smoothstep(.76,1,abs(q.y)));
                        else
                        {
                            float drop=1-smoothstep(.52,.99,length(float2(q.x*(1.1+.45*uv.y),q.y)));
                            rgb*=.22 + .78*max(blade*.3,exp2(-22*dot(q-float2(-.29,.31),q-float2(-.29,.31))));
                            alpha*=drop*(.55+.45*blade);
                        }
                        soft=.055;
                    }
                    else if(kind==8)
                    {
                        float live=1-r+.31*(noise-.5)-death*.69;
                        alpha*=smoothstep(0,.27,live); rgb=lerp(rgb*half3(.49,.13,.035),rgb,smoothstep(.16,.65,live));
                    }
                    else if(kind==9 || kind==11)
                    {
                        float splat=SAMPLE_TEXTURE2D(_SplatTex,sampler_SplatTex,saturate(uv)).r;
                        float ridge=Ridges(uv*(kind==9 ? 2.4 : 1.7)+seedUV+noise*.11);
                        if(kind==9)
                        {
                            float radial=1-smoothstep(.44,1,r+.15*(noise-.5));
                            alpha*=smoothstep(.17,.58,ridge)*radial*saturate(splat*2+.16)*(1-death); soft=.035;
                        }
                        else
                        {
                            float dist=r+.16*(noise-.5), rim=smoothstep(.48,.86,dist);
                            rgb=lerp(half3(.002,.0008,.008),i.color.rgb,saturate(rim*(ridge*1.45+.18*splat)));
                            alpha*=1-smoothstep(.82-death*.25,1-death*.25,dist);
                        }
                    }
                    else alpha*=smoothstep(death*.55,death*.55+.12,1-abs(q.x)-abs(q.y)+.38*(noise-.5));
                }
                // Plain LineRenderers include ground-aim graphics a few cm above the receiver.
                if(kind!=0) alpha*=Contact(i.positionCS,i.detail.w,soft);
                return half4(rgb,saturate(alpha));
            }
            ENDHLSL
        }
    }
}
