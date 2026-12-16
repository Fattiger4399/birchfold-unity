Shader "Sin/VFX/Chapter2/Foundry Motes"
{
    Properties
    {
        _NoiseTex("Shared erosion", 2D) = "gray" {}
        _SmokeTex("Shared cloud", 2D) = "white" {}
        _EffectAge("Playback (seconds)", Float) = 0
        _LoopPeriod("Loop (seconds)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            TEXTURE2D(_SmokeTex); SAMPLER(sampler_SmokeTex);
            CBUFFER_START(UnityPerMaterial)
            float _EffectAge, _LoopPeriod;
            CBUFFER_END
            struct Particle
            {
                float3 origin : POSITION;
                float4 color : COLOR;
                float4 card : TEXCOORD0;    // UV, half width, half length
                float4 motion : TEXCOORD1;  // initial velocity, downward acceleration
                float4 timing : TEXCOORD2;  // birth, life, family, rotation seed
            };
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 detail : TEXCOORD1;
            };
            Varyings Vert(Particle p)
            {
                Varyings o;
                float age = _EffectAge - p.timing.x;
                if (_LoopPeriod > 0) age -= floor(age/_LoopPeriod)*_LoopPeriod;
                float life = saturate(age/p.timing.y);
                float elapsed = life*p.timing.y;
                float3 center = p.origin + p.motion.xyz*elapsed;
                center.y -= .5*p.motion.w*elapsed*elapsed;
                float family = p.timing.z;
                float seed = p.timing.w;
                float2 axis = float2(sin(seed+elapsed*.6),cos(seed+elapsed*.6));
                if (family < .5)
                    center.xz += .18*elapsed*float2(cos(seed+elapsed),sin(seed+elapsed));
                else
                {
                    float3 velocity = p.motion.xyz - float3(0,p.motion.w*elapsed,0);
                    float2 direction = mul((float3x3)UNITY_MATRIX_V,TransformObjectToWorldDir(velocity,false)).xy;
                    axis = direction * rsqrt(max(.00001,dot(direction,direction)));
                }
                float2 size = p.card.zw;
                if (family < .5) size *= .68+life*.80;
                float2 corners = (2*p.card.xy-1)*size;
                float3 view = TransformWorldToView(TransformObjectToWorld(center));
                view.xy += corners.x*float2(axis.y,-axis.x) + corners.y*axis;
                o.pos = mul(UNITY_MATRIX_P,float4(view,1));
                o.color = p.color;
                o.color.a *= step(0,age) * (1-smoothstep(.60,1,life)) * smoothstep(-.015,.07,life) * smoothstep(-.1,.04,center.y);
                o.uv = p.card.xy;
                o.detail = float3(family,seed,life);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 q = 2*i.uv-1;
                float noise = SAMPLE_TEXTURE2D(_NoiseTex,sampler_NoiseTex,i.uv*1.8+i.detail.y+float2(0,-i.detail.z*.23)).r;
                float r = length(q);
                half4 col = i.color;
                if (i.detail.x < .5)
                {
                    float density = SAMPLE_TEXTURE2D(_SmokeTex,sampler_SmokeTex,saturate(i.uv + .06*(noise-.5))).r;
                    float envelope = 1-smoothstep(.15,1,r+.10*(noise-.5));
                    col.a *= envelope*(.33+.67*density);
                    col.rgb *= .76+.20*noise+.16*i.uv.y;
                }
                else if (i.detail.x < 1.5) // Hot fragments and embers.
                {
                    col.a *= 1-smoothstep(.54,1,abs(q.x)+abs(q.y)*.67);
                    col.rgb *= .47+1.25*saturate(1-r);
                }
                else // Glossy liquid (oil droplets and ribbons of water).
                {
                    col.a *= 1-smoothstep(.65,1,r+.1*(noise-.5));
                    col.rgb += float3(.25,.28,.31)*exp2(-34*dot(q-float2(-.26,.35),q-float2(-.26,.35)));
                }
                return col;
            }
            ENDHLSL
        }
    }
}
