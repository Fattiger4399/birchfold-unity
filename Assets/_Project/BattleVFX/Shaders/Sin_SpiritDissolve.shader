Shader "Sin/BattleVFX/SpiritDissolve"
{
    Properties
    {
        _CoreColor ("Spirit body", Color) = (.105,.035,.21,.72)
        [HDR] _RimColor ("Spectral rim", Color) = (.18,.60,1.2,1)
        _DissolveAmount ("Dissolve", Range(0,1)) = 0
        [HDR] _FlashColor ("Hit tint", Color) = (1,1,1,1)
        _HitFlash ("Hit flash", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor, _RimColor, _FlashColor;
                float _DissolveAmount, _HitFlash;
            CBUFFER_END
            struct A { float3 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct V { float4 positionCS : SV_POSITION; float3 positionOS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };
            V Vert(A i)
            {
                V o;
                o.positionOS = i.positionOS;
                o.positionWS = TransformObjectToWorld(i.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            float Hash(float3 p) { p = frac(p * .1031); p += dot(p, p.yzx + 33.33); return frac((p.x+p.y)*p.z); }
            float Noise(float3 p)
            {
                float3 k = floor(p), f = frac(p); f = f*f*(3-2*f);
                float4 a = float4(Hash(k), Hash(k+float3(0,1,0)), Hash(k+float3(0,0,1)), Hash(k+float3(0,1,1)));
                k.x += 1;
                float4 b = float4(Hash(k), Hash(k+float3(0,1,0)), Hash(k+float3(0,0,1)), Hash(k+float3(0,1,1)));
                float4 c = lerp(a,b,f.x); return lerp(lerp(c.x,c.y,f.y),lerp(c.z,c.w,f.y),f.z);
            }
            half4 Frag(V i) : SV_Target
            {
                float grain = Noise(i.positionOS*6) * .65 + Noise(i.positionOS*17) * .20 + .15*saturate(i.positionOS.y+.5);
                float cut = grain - lerp(-.04,1.04,_DissolveAmount);
                clip(cut);
                half rim = pow(1-saturate(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS))),2.0);
                half seam = (1-smoothstep(0,.08,cut)) * saturate(_DissolveAmount*30);
                half3 body = lerp(_CoreColor.rgb, _RimColor.rgb, rim) + seam*_RimColor.rgb;
                return half4(lerp(body,_FlashColor.rgb,_HitFlash), saturate(_CoreColor.a*.65 + rim*.35 + seam*.3 + _HitFlash));
            }
            ENDHLSL
        }
    }
}
