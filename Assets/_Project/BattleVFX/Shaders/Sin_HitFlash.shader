Shader "Sin/BattleVFX/HitFlash"
{
    Properties
    {
        _BaseColor ("Target", Color) = (.30,.23,.16,1)
        [HDR] _FlashColor ("Element / white", Color) = (1,1,1,1)
        _HitFlash ("Hit flash", Range(0,1)) = 0
        [HideInInspector] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _FORWARD_PLUS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _FlashColor;
                float _HitFlash;
            CBUFFER_END
            struct A { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            V Vert(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 Frag(V i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 base = _BaseColor.rgb * (SampleSH(n) + sun.color * (saturate(dot(n,sun.direction))*sun.shadowAttenuation));
                half rim = pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.positionWS))), 2.2);
                return half4(lerp(base, _FlashColor.rgb * (.85 + 2.4*rim), saturate(_HitFlash)), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
