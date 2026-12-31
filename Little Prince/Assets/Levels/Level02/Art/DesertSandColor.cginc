// A single smooth grade for the original painted sand, shared by caps, drifts and depth.
float3 DesertSandBase()
{
    // Match the painted slope's midtone, rather than extending its brightest yellow.
    float3 sand = float3(247.0, 197.0, 119.0) / 255.0;
    #ifndef UNITY_COLORSPACE_GAMMA
    sand = GammaToLinearSpace(sand);
    #endif
    return sand;
}
float3 GradeDesertSand(float3 color)
{
    #ifndef UNITY_COLORSPACE_GAMMA
    color = LinearToGammaSpace(color);
    #endif
    // Preserve the painted shadows and highlights without the old pixel-rank palette lookup.
    color = saturate((color - float3(250.0,189.0,83.0)/255.0)*.85 + float3(252.0,201.0,116.0)/255.0);
    #ifndef UNITY_COLORSPACE_GAMMA
    color = GammaToLinearSpace(color);
    #endif
    return color;
}
