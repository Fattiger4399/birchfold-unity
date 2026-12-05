#ifndef BIRCHFOLD_EAST_STREAM_CLOUDS
#define BIRCHFOLD_EAST_STREAM_CLOUDS
float CloudHash(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
float CloudNoise(float2 p)
{
    float2 a=floor(p), f=frac(p); f=f*f*(3-2*f);
    return lerp(lerp(CloudHash(a),CloudHash(a+float2(1,0)),f.x),lerp(CloudHash(a+float2(0,1)),CloudHash(a+1),f.x),f.y);
}
float CloudLayers(float2 p)
{
    float sum=0, weight=.52;
    for(int j=0;j<5;j++){sum+=CloudNoise(p)*weight;p=mul(float2x2(1.62,-1.12,1.12,1.62),p)+7.13;weight*=.5;}
    return sum;
}
half3 EastStreamCloudSky(float3 d, half3 horizon)
{
    float elev=saturate(d.y);
    half3 sky=lerp(horizon,half3(.115,.27,.49),sqrt(elev));
    float2 uv=d.xz/max(.08,elev+.13)*1.55+float2(5.6,12.4);
    float n=CloudLayers(uv), thickness=smoothstep(.385,.625,n)*smoothstep(.002,.14,elev);
    float rim=saturate((CloudLayers(uv+float2(.12,.08))-n)*4+.56);
    return lerp(sky,lerp(half3(.44,.52,.60),half3(.99,.93,.82),rim),thickness*.87);
}
#endif
