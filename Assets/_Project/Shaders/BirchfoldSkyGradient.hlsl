#ifndef BIRCHFOLD_SKY_GRADIENT
#define BIRCHFOLD_SKY_GRADIENT

float3 BirchfoldHorizon(float3 materialColor)
{
    // At the skyline use the same engine-uploaded RGB as URP/Lit's MixFog, in either color space.
    #if defined(FOG_LINEAR)
        if (IsFogEnabled()) return unity_FogColor.rgb;
    #endif
    return materialColor;
}

float3 BirchfoldSky(float elevation, float3 zenith, float3 horizon, float3 nadir, float exponent)
{
    if (elevation == 0) return horizon; // Exact fog boundary; don't evaluate log2(0) in pow.
    return lerp(horizon, elevation > 0 ? zenith : nadir, pow(saturate(abs(elevation)), max(.01, exponent)));
}
#endif
