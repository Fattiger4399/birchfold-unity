Shader "Sin/VFX/SurfaceDecal"
{
    Properties
    {
        [Enum(Water,0,Fire,1,ElectrifiedWater,2,PurpleOoze,3,DryWheat,4,SteamCloud,5)] _SurfaceKind("Surface Kind", Float) = 0
        [MainColor] _BaseColor("Palette Tint", Color) = (1,1,1,1)
        _Opacity("Opacity", Range(0,1)) = 1
        _Speed("Animation Speed", Float) = 1
        [NoScaleOffset] _FbmTex("FBM / erosion (R)", 2D) = "gray" {}
        [NoScaleOffset] _VoronoiTex("Voronoi / white cracks (R)", 2D) = "black" {}
        [NoScaleOffset] _SmokeTex("Smoke density (R)", 2D) = "gray" {}
        [NoScaleOffset] _SplatTex("Splash coverage (R)", 2D) = "black" {}
        [NoScaleOffset] _StreakTex("Directional streaks (R)", 2D) = "gray" {}
        [IntRange] _DrawOrder("Projector Draw Order", Range(-50,50)) = 0
        [HideInInspector] _DecalAngleFadeSupported("Angle Fade", Float) = 1
    }
    SubShader
    {
        // URP's screen-space renderer list filters for opaque queues, even when blending decals.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull Front ZWrite Off ZTest Greater

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DecalInput.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderVariablesDecal.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPass.hlsl"

        TEXTURE2D(_FbmTex);     SAMPLER(sampler_FbmTex);
        TEXTURE2D(_VoronoiTex);  SAMPLER(sampler_VoronoiTex);
        TEXTURE2D(_SmokeTex);    SAMPLER(sampler_SmokeTex);
        TEXTURE2D(_SplatTex);    SAMPLER(sampler_SplatTex);
        TEXTURE2D(_StreakTex);   SAMPLER(sampler_StreakTex);
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _SplatTex_TexelSize;
            float _SurfaceKind, _Opacity, _Speed, _DrawOrder, _DecalAngleFadeSupported;
        CBUFFER_END

        // Supply the small varying contract expected by URP 17's own projector passes.
        #define VARYINGS_NEED_TEXCOORD0
        #define VARYINGS_NEED_SH
        #define VARYINGS_NEED_STATIC_LIGHTMAP_UV
        #define VARYINGS_NEED_FOG_AND_VERTEX_LIGHT
        #define _MATERIAL_AFFECTS_ALBEDO
        #define _MATERIAL_AFFECTS_NORMAL
        #define _MATERIAL_AFFECTS_NORMAL_BLEND
        #define DECAL_ANGLE_FADE
        #define _DecalMeshDepthBias 0.0

        struct Attributes
        {
            float3 positionOS : POSITION;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 texCoord0 : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half3 sh : TEXCOORD2;
            half4 fogFactorAndVertexLight : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };
        #define PackedVaryings Varyings
        #define PackVaryings(v) (v)
        #define UnpackVaryings(v) (v)

        Varyings BuildVaryings(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_TRANSFER_INSTANCE_ID(v, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionCS = TransformObjectToHClip(v.positionOS);
            o.normalWS = TransformObjectToWorldDir(float3(0,1,0));
            o.fogFactorAndVertexLight.x = ComputeFogFactor(o.positionCS.z);
            return o;
        }

        float Hash(float2 p)
        {
            float3 q = frac(p.xyx * float3(0.1031,0.1030,0.0973));
            q += dot(q, q.yzx + 33.33);
            return frac((q.x + q.y) * q.z);
        }
        float Fbm(float2 uv) { return SAMPLE_TEXTURE2D(_FbmTex, sampler_FbmTex, uv).r; }
        float Cracks(float2 uv) { return SAMPLE_TEXTURE2D(_VoronoiTex, sampler_VoronoiTex, uv).r; }
        float Splat(float2 uv)
        {
            // Sample one stamp from a Repeat texture; distortion must never pull in the opposite edge.
            float2 safeUV = clamp(uv, .5*_SplatTex_TexelSize.xy, 1-.5*_SplatTex_TexelSize.xy);
            return smoothstep(.12,.74,SAMPLE_TEXTURE2D(_SplatTex, sampler_SplatTex, safeUV).r);
        }

        void GetSurfaceData(Varyings input, float4 positionCS, float angleFade, out DecalSurfaceData d)
        {
            half4x4 projector = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
            float2 uv = input.texCoord0.xy * projector[3].xy + projector[3].zw;
            float2 shapeUV = input.texCoord0.xy;
            float t = _Time.y * _Speed;
            float2 warp = float2(Fbm(uv*1.15), Fbm(uv*1.41+float2(.37,.61))) - .5;
            float2 splatUV = shapeUV + .10*warp;
            float footprint = Splat(splatUV);
            float2 border = min(shapeUV,1-shapeUV);
            float alpha = footprint * smoothstep(0,.035,min(border.x,border.y));
            clip(alpha-.001);
            float grain = Fbm(uv*3.1 + warp*.18);
            float2 flow = uv + warp*.085;
            half3 color, emission = 0;
            half smoothness = .1, normalWeight = 0, maosWeight = 1, pigment = 1;
            float2 slope = 0;
            int kind = (int)round(_SurfaceKind);
            if (kind == 0 || kind == 2)
            {
                // Near-black with low albedo alpha darkens the receiver instead of painting blue over it.
                color = half3(.002,.003,.003); pigment = .10+.12*grain;
                smoothness = .95; normalWeight = .52;
                slope = float2(.073*cos(dot(flow,float2(82,35))-2.1*t+grain*4),
                               .052*sin(dot(flow,float2(-37,101))+1.3*t+warp.y*7));
                if (kind == 2)
                {
                    float tick = floor(t*6), seed = Hash(float2(tick, .41));
                    float vein = Cracks(flow*1.48 + seed + grain*.08);
                    float charge = smoothstep(.29,.65,Fbm(flow*1.7+float2(seed,.23))) * (.32+.68*exp2(-4*frac(t*6)));
                    float arc = smoothstep(.23,.83,vein)*charge;
                    pigment = lerp(pigment,.98,arc);
                    color = lerp(color,half3(.68,.96,1),arc);
                    emission = arc*lerp(half3(.05,.77,1.1),half3(1.4,2.2,2.4),arc);
                }
            }
            else if (kind == 1)
            {
                float rim = saturate(footprint-Splat((splatUV-.5)*1.12+.5));
                float fracture = smoothstep(.2,.83,Cracks(flow*1.43+grain*.036));
                float breath = .64+.36*sin(1.7*t+grain*4.7);
                float heat = fracture * breath * saturate(.18+.72*grain+.5*rim);
                color = half3(.012,.009,.008)*(.62+.76*grain);
                emission = heat*lerp(half3(.43,.023,.002),half3(1.68,.37,.023),smoothstep(.22,.78,heat));
                smoothness = .05;
            }
            else if (kind == 3)
            {
                float folds = SAMPLE_TEXTURE2D(_SmokeTex,sampler_SmokeTex,flow*.83+float2(.013*t,-.009*t)).r;
                float rim = saturate(footprint-Splat((splatUV-.5)*1.085+.5));
                color = lerp(half3(.009,.003,.014),half3(.062,.012,.086),saturate(.55*grain+.45*folds));
                smoothness = .92; normalWeight = .48;
                slope = .10*float2(sin(flow.y*24+folds*6+.34*t),cos(flow.x*19+grain*6-.28*t));
                emission = half3(.092,.009,.125)*rim*(.72+.28*sin(1.5*t+folds*5));
            }
            else if (kind == 4)
            {
                float2 strawUV = float2(flow.x*14+flow.y*3.8,flow.y*4.5+grain*.42);
                float fibre = max(SAMPLE_TEXTURE2D(_StreakTex,sampler_StreakTex,strawUV).r,
                                  .68*SAMPLE_TEXTURE2D(_StreakTex,sampler_StreakTex,strawUV*1.31+float2(-flow.y*6,.27)).r);
                float stalk = smoothstep(.31,.82,.72*fibre+.28*grain);
                color = lerp(half3(.09,.044,.015),half3(.48,.32,.13),stalk);
                pigment = lerp(.22,.85,stalk); smoothness = .13; maosWeight = .68*stalk;
            }
            else
            {
                float a = SAMPLE_TEXTURE2D(_SmokeTex,sampler_SmokeTex,flow*.84+float2(-.045*t,.02*t)).r;
                float b = SAMPLE_TEXTURE2D(_SmokeTex,sampler_SmokeTex,flow.yx*1.9+float2(.02*t,-.032*t)+warp*.18).r;
                float vapor = smoothstep(.27,.75,.48*a+.34*b+.18*grain);
                color = lerp(half3(.23,.26,.26),half3(.65,.70,.68),vapor);
                pigment = .34*vapor; maosWeight = 0;
            }
            alpha = saturate(alpha * _Opacity * _BaseColor.a * projector[0][3] * angleFade);
            clip(alpha-0.001);
            d = (DecalSurfaceData)0;
            // Water stays translucent in color while reaching full wet smoothness in the DBuffer.
            d.baseColor = half4(color*_BaseColor.rgb,alpha*pigment);
            d.emissive = emission*_BaseColor.rgb;
            d.normalWS = half4(normalize(mul((half3x3)projector,half3(slope,1))), alpha*normalWeight);
            // Alpha blending oct-packed normals corrupts them; keep the receiver normal in this deferred variant.
            #if defined(_GBUFFER_NORMALS_OCT)
                d.normalWS.w = 0;
            #endif
            d.smoothness = smoothness; d.occlusion = 1; d.MAOSAlpha = alpha*maosWeight;
        }
        ENDHLSL

        Pass
        {
            Name "DBufferProjector" Tags { "LightMode"="DBufferProjector" }
            Blend 0 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            Blend 1 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            Blend 2 SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _DECAL_LAYERS
            #define SHADERPASS SHADERPASS_DBUFFER_PROJECTOR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPassDecal.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DecalProjectorForwardEmissive" Tags { "LightMode"="DecalProjectorForwardEmissive" }
            Blend SrcAlpha One
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _DECAL_LAYERS
            #define SHADERPASS SHADERPASS_FORWARD_EMISSIVE_PROJECTOR
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPassDecal.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DecalScreenSpaceProjector" Tags { "LightMode"="DecalScreenSpaceProjector" }
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _DECAL_NORMAL_BLEND_LOW _DECAL_NORMAL_BLEND_MEDIUM _DECAL_NORMAL_BLEND_HIGH
            #pragma multi_compile_fragment _ _DECAL_LAYERS
            #define SHADERPASS SHADERPASS_DECAL_SCREEN_SPACE_PROJECTOR
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPassDecal.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DecalGBufferProjector" Tags { "LightMode"="DecalGBufferProjector" }
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB 0
            ColorMask 0 1
            ColorMask RGB 2
            ColorMask RGB 3
            HLSLPROGRAM
            #pragma target 4.5
            #pragma exclude_renderers gles3 glcore
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _RENDER_PASS_ENABLED
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_fragment _ _DECAL_LAYERS
            #pragma multi_compile_fragment _ _DECAL_NORMAL_BLEND_LOW _DECAL_NORMAL_BLEND_MEDIUM _DECAL_NORMAL_BLEND_HIGH
            #if _RENDER_PASS_ENABLED
                #define GBUFFER3 0
                FRAMEBUFFER_INPUT_X_FLOAT(GBUFFER3);
                #if defined(_DECAL_LAYERS)
                    #define GBUFFER4 1
                    FRAMEBUFFER_INPUT_X_HALF(GBUFFER4);
                #endif
            #endif
            #define SHADERPASS SHADERPASS_DECAL_GBUFFER_PROJECTOR
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Editor/ShaderGraph/Includes/ShaderPassDecal.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
