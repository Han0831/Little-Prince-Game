float _GradeStrength;
float3 MatchWindFoundationColor(float3 color)
{
    #ifndef UNITY_COLORSPACE_GAMMA
    color = LinearToGammaSpace(color);
    #endif
    // Final in-scene match to the neighboring cliff faces, preserving painted shading.
    color = lerp(color, color * float3(.94, .89, .85), _GradeStrength);
    #ifndef UNITY_COLORSPACE_GAMMA
    color = GammaToLinearSpace(color);
    #endif
    return color;
}
