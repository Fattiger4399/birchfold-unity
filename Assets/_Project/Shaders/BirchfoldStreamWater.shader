Shader "Birchfold/StreamWater"
{
    Properties
    {
        _ClearColor("Clear spring (RGB), cover (A)", Color) = (0.10196, 0.23922, 0.27059, 0.66)
        _PlumColor("Deep plum (RGB), cover (A)", Color) = (0.16863, 0.06275, 0.2, 0.92)
        _Smoothness("Smoothness", Range(0, 1)) = 0.94
        _RippleStrength("Ripple strength", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "StreamForward"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ClearColor, _PlumColor;
                half _Smoothness, _RippleStrength;
            CBUFFER_END

            struct Input
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 flow : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 flow : TEXCOORD2;
                half dye : TEXCOORD3;
                half fog : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Input i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.flow = i.flow;
                o.dye = i.color.r;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // Flow.v is metres along the winding channel. Both bands travel downstream at distinct speeds.
                float2 uv = i.flow;
                float t = _Time.y;
                float2 broad = float2(uv.x * 3.7, uv.y * 1.4 - t * 1.0);
                float2 fine = float2(uv.x * 9.3 + t * 0.42 + 0.5 * sin(broad.y), uv.y * 4.2 - t * 2.5);
                float ripple = (sin(broad.y + 1.5 * sin(broad.x)) * 0.055 +
                                sin(fine.y + 1.8 * sin(fine.x)) * 0.022) * _RippleStrength;
                // Screen differentials turn the ripple height into a surface-space normal without FBX tangents.
                float3 n = normalize(i.normalWS);
                float3 a = cross(ddy(i.positionWS), n), b = cross(n, ddx(i.positionWS));
                float det = dot(ddx(i.positionWS), a);
                n = normalize(max(abs(det), 1e-7) * n - sign(det) * (ddx(ripple) * a + ddy(ripple) * b));
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate(dot(n, sun.direction));
                half3 direct = sun.color * sun.distanceAttenuation * sun.shadowAttenuation;
                half fresnel = 0.045h + 0.955h * pow(1 - saturate(dot(view, n)), 3.5h);
                half spec = pow(saturate(dot(n, SafeNormalize(view + sun.direction))), exp2(3 + 5 * _Smoothness));
                half4 body = lerp(_ClearColor, _PlumColor, saturate(i.dye));
                half3 diffuse = body.rgb * (max(SampleSH(n), 0.12h) + ndl * direct);
                half3 reflected = reflect(-view, n);
                half3 sky = GlossyEnvironmentReflection(reflected, 1.0h - _Smoothness, 1.0h);
                // The handoff has no baked reflection probe; the broad cool sky must still reflect at grazing angles.
                sky = max(sky, lerp(half3(.29h,.38h,.46h), half3(.57h,.67h,.76h), saturate(reflected.y)));
                half3 color = lerp(diffuse, sky, fresnel) + direct * (spec * ndl * (0.16h + fresnel));
                return half4(MixFog(color, i.fog), lerp(body.a, 1.0h, fresnel));
            }
            ENDHLSL
        }
    }
}
