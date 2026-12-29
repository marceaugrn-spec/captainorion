// Passe d'ombre et de profondeur commune.
#ifndef MOTEL_OMBRES
#define MOTEL_OMBRES
float3 _LightDirection;
float4 PositionOmbre(float3 p, float3 n)
{
    float4 h = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
#if UNITY_REVERSED_Z
    h.z = min(h.z, UNITY_NEAR_CLIP_VALUE);
#else
    h.z = max(h.z, UNITY_NEAR_CLIP_VALUE);
#endif
    return h;
}
#endif
