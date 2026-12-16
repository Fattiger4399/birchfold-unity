Shader "Sin/VFX/Chapter2/Foundry Decal"
{
    Properties
    {
        [Enum(ThinIce,0,LampOil,1,MoltenSlag,2,CinderAsh,3,ShockFront,4)] _SurfaceKind("Surface Kind", Float) = 0
        [MainColor] _BaseColor("Palette Tint", Color) = (1,1,1,1)
        _Opacity("Opacity", Range(0,1)) = 1
        _Speed("Animation Speed", Float) = 1
        [NoScaleOffset] _FbmTex("FBM / erosion (R)", 2D) = "gray" {}
        [NoScaleOffset] _VoronoiTex("Voronoi / white cracks (R)", 2D) = "black" {}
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
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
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


        float Noise(float2 uv) { return SAMPLE_TEXTURE2D(_FbmTex, sampler_FbmTex, uv).r; }

        void GetSurfaceData(Varyings input, float4 positionCS, float angleFade, out DecalSurfaceData d)
        {
            half4x4 projector = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
            float2 uv = input.texCoord0.xy;
            float2 q = uv * 2 - 1;
            float t = _Time.y * _Speed;
            float field = Noise(uv * 1.3 + .21);
            float2 warp = float2(field, Noise(uv.yx + .67)) - .5;
            float r = length(q) + (.075 + .025 * _SurfaceKind) * warp.x + .024 * (Noise(uv*8)-.5);
            float alpha = 1-smoothstep(.84,.975,r);
            clip(alpha - .001);
            float grain = Noise(uv*5.1 + warp*.09);
            float2 faults = uv * .92 + .029 * warp;
            float ridge = SAMPLE_TEXTURE2D(_VoronoiTex,sampler_VoronoiTex,faults).r;
            float core = smoothstep(.36,.88,ridge);
            float rim = smoothstep(.72,.91,r);
            half3 pigment, emission = 0;
            half smoothness, coverage = 1;
            float2 slope = warp*.075;
            if (_SurfaceKind < .5) // Frost accumulates on the outside of translucent plates.
            {
                float frost = saturate(.68*rim + core*(.45+.45*field));
                pigment = lerp(half3(.028,.18,.32),half3(.76,.94,1),frost);
                coverage = .55 + .4*frost;
                smoothness = lerp(.89,.42,frost);
                emission = half3(.05,.15,.23)*frost;
            }
            else if (_SurfaceKind < 1.5)
            {
                float phase = 13*field + r*14 + 2*grain + .3*sin(.65*t);
                half3 film = .5+.5*cos(phase+float3(0,2.1,4.2));
                float sheen = smoothstep(.28,.95,field) * (.30+.70*rim);
                pigment = half3(.006,.007,.009) + film * (.022+.095*sheen);
                smoothness = .985;
                slope += .05*float2(cos(phase),sin(phase));
            }
            else if (_SurfaceKind < 2.5)
            {
                float pulse = .71 + .29*sin(t*2.8+field*4.3);
                float seam = smoothstep(.08,.70,ridge)*pulse;
                pigment = lerp(half3(.017,.012,.015)*(.55+grain),half3(.48,.041,.008),seam);
                emission = seam*half3(1.5,.075,.008) + core*pulse*half3(2.6,.77,.055);
                smoothness = .15 + .28*core;
            }
            else if (_SurfaceKind < 3.5)
            {
                float dust = saturate(.62*grain+.38*field);
                pigment = lerp(half3(.027,.022,.025),half3(.31,.26,.21),dust*dust);
                emission = half3(.75,.095,.012)*smoothstep(.83,.99,grain)*field;
                smoothness = .055;
                coverage = .68+.25*grain;
            }
            else
            {
                float ring = 1-smoothstep(.012,.105,abs(r-.81));
                coverage = ring;
                pigment = half3(.90,.105,.02);
                emission = half3(3.25,.09,.012)*ring;
                smoothness = .25;
            }
            alpha *= _Opacity * projector[0][3] * angleFade * _BaseColor.a;
            d = (DecalSurfaceData)0;
            d.baseColor = half4(pigment*_BaseColor.rgb, alpha*coverage);
            d.normalWS = half4(normalize(mul((half3x3)projector, half3(slope,1))),alpha*coverage*.45);
            #if defined(_GBUFFER_NORMALS_OCT)
                d.normalWS.w = 0;
            #endif
            d.smoothness = smoothness;
            d.occlusion = 1;
            d.MAOSAlpha = alpha*coverage;
            d.emissive = emission * _BaseColor.rgb;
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
