Shader "Sin/Lookdev/Realistic Stream Water"
{
    Properties
    {
        _WaveNormal ("Flow normal (linear XY)", 2D) = "gray" {}
        _Shallow ("Shallow scatter", Color) = (.36,.49,.42,1)
        _Deep ("Pool scatter", Color) = (.15,.30,.30,1)
        _DepthRange ("Shallow transition (metres)", Range(.05,1)) = .35
        _NormalStrength ("Ripple normal strength", Range(0,1)) = .63
        _Refraction ("Refraction", Range(0,.03)) = .012
        _Foam ("Contact foam", Range(0,.4)) = .14
        _Clarity ("Clear mountain stream", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+1" "RenderType"="Transparent" }
        Pass
        {
            Name "RefractedStream"
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_WaveNormal); SAMPLER(sampler_WaveNormal);
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep;
                float _DepthRange, _NormalStrength, _Refraction, _Foam, _Clarity;
            CBUFFER_END
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float2 flow:TEXCOORD0; float2 patch:TEXCOORD1; half4 dye:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 normal:TEXCOORD1; float2 flow:TEXCOORD2; float2 patch:TEXCOORD3; half2 dyeFog:TEXCOORD4; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i); V o; UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(i.pos.xyz);
                o.pos=p.positionCS; o.ws=p.positionWS; o.normal=TransformObjectToWorldNormal(i.normal);
                o.flow=i.flow; o.patch=i.patch; o.dyeFog=half2(i.dye.g,ComputeFogFactor(o.pos.z)); return o;
            }
            float EyeDepth(float raw) { return IsPerspectiveProjection() ? LinearEyeDepth(raw,_ZBufferParams) : LinearDepthToEyeDepth(raw); }
            half4 Frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float radius=max(abs(i.patch.x),abs(i.patch.y));
                float edge=1-smoothstep(18,20,radius);
                float2 uv=i.flow, dx=ddx(uv), dy=ddy(uv); float3 px=ddx(i.ws), py=ddy(i.ws);
                float hand=sign(dx.x*dy.y-dx.y*dy.x);
                float3 across=SafeNormalize(px*dy.y-py*dx.y)*hand, along=SafeNormalize(py*dx.x-px*dy.x)*hand;
                float2 broadUV=uv*float2(1.25,.34)+_Time.y*float2(.025,-.12);
                half2 broad=SAMPLE_TEXTURE2D(_WaveNormal,sampler_WaveNormal,broadUV).rg*2-1;
                float2 fineUV=uv*float2(-3.8,.96)+_Time.y*float2(-.047,-.29)+broad*.13;
                half2 fine=SAMPLE_TEXTURE2D(_WaveNormal,sampler_WaveNormal,fineUV).rg*2-1;
                float2 slopes=(broad+.48*float2(-fine.x,fine.y))*_NormalStrength;
                float riffle=dot(i.ws.xz,float2(4.3,9.1))+1.1*sin(i.ws.x*3+i.ws.z*1.7)-_Time.y*2.6;
                slopes+=_Clarity*.073*float2(cos(riffle),sin(riffle*.73+i.ws.z*2));
                half3 baseN=normalize(i.normal), n=normalize(baseN+across*slopes.x+along*slopes.y);
                half3 view=GetWorldSpaceNormalizeViewDir(i.ws);
                float2 screen=GetNormalizedScreenSpaceUV(i.pos); float raw=SampleSceneDepth(screen);
                float eye=-TransformWorldToView(i.ws).z;
                // Measure below the sloping water plane, even when looking uphill above the horizon.
                float rayLength=max(0,EyeDepth(raw)-eye)/max(.01,dot(view,-GetViewForwardDir()));
                float gap=rayLength*saturate(dot(view,baseN))/max(.15h,baseN.y);
                half d=smoothstep(0,_DepthRange,gap);
                float2 offset=TransformWorldToViewDir(n-baseN,false).xy*_Refraction*d;
                offset.x*=_ScaledScreenParams.y/_ScaledScreenParams.x;
                float2 refractUV=saturate(screen+offset);
                if (EyeDepth(SampleSceneDepth(refractUV)) < eye+.008) refractUV=screen;
                half3 bed=SampleSceneColor(refractUV);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.ws));
                half3 lit=sun.color*(sun.shadowAttenuation*sun.distanceAttenuation);
                half3 body=lerp(_Shallow.rgb,_Deep.rgb,d);
                body=lerp(body,half3(.08,.047,.079),saturate(i.dyeFog.x)*.38);
                half3 scatter=body*(max(SampleSH(n),.12h)+lit*saturate(dot(n,sun.direction))*.55);
                half f=.021h+.979h*pow(1-saturate(dot(n,view)),5);
                half3 refl=GlossyEnvironmentReflection(reflect(-view,n),i.ws,.12h,1,screen);
                half spec=pow(saturate(dot(n,SafeNormalize(view+sun.direction))),190);
                half foam=(1-smoothstep(.014,.075,gap))*smoothstep(.04,.22,broad.y+fine.x*.45)*(_Foam*.50h);
                // The opaque copy is already fogged. Only fog light originating at the surface.
                half3 surface=lerp(bed*(1-d*half3(.29,.14,.10)),MixFog(scatter,i.dyeFog.y),.045h+.30h*d);
                surface=lerp(surface,lerp(bed*half3(.94,.985,.92),MixFog(scatter,i.dyeFog.y),.035h+.10h*d),_Clarity);
                half3 greenBed=bed*half3(.73,.91,.80);
                half caustic=pow(saturate(.54h+.46h*sin(riffle+3*slopes.x)*cos(riffle*.66+2*slopes.y)),5);
                surface=lerp(surface,greenBed*(1+.19h*caustic*sun.shadowAttenuation)+half3(.018,.037,.029)*d,_Clarity*.88);
                half3 reflectedSky=lerp(half3(.23,.31,.34),half3(.38,.53,.64),saturate(reflect(-view,n).y));
                refl=lerp(refl,max(refl,reflectedSky),_Clarity*.64);
                f=lerp(f,.063h+.69h*pow(1-saturate(dot(n,view)),3.5h),_Clarity);
                surface=lerp(surface,MixFog(refl,i.dyeFog.y),f)+lit*spec*(.15h+.53h*f);
                return half4(lerp(surface,MixFog(half3(.53,.59,.54),i.dyeFog.y),foam),edge*smoothstep(0,.032,gap));
            }
            ENDHLSL
        }
    }
}
