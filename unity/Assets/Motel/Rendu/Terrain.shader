Shader "Motel/Terrain"
{
    // Neige, neige tassée et roche mélangées par sommet ; les pas et les roues creusent la neige autour du joueur.
    Properties { _Tassee ("Neige tassée en plus", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        HLSLINCLUDE
        #include "Motel.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half _Tassee;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            struct E { float4 p : POSITION; half4 n : NORMAL; half4 c : COLOR; };
            struct P { float4 h : SV_POSITION; float3 p : TEXCOORD0; centroid half3 n : TEXCOORD1; centroid half4 c : TEXCOORD2; centroid half ciel : TEXCOORD3; };
            P Sommet(E i) { P o; o.p = TransformObjectToWorld(i.p.xyz); o.h = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n.xyz); o.c = i.c; o.ciel = CielDynamique(o.p + float3(0, .1, 0)); return o; }
            half4 Pixel(P i) : SV_Target
            {
                Matiere m = (Matiere)0; half3 N = normalize(i.n), V = GetWorldSpaceNormalizeViewDir(i.p); float2 q = i.p.xz * .22; float dist = distance(_WorldSpaceCameraPos, i.p); half tas = saturate(i.c.g + _Tassee);
                half4 b = SAMPLE_TEXTURE2D_ARRAY(_MotelReliefs, sampler_MotelReliefs, q, 15); half3 c = SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, q, 15).rgb; half roche = saturate(i.c.r * 1.3); half2 rel = b.rg * 2 - 1; half occ = i.c.a * lerp(1, b.a, .6);
                [branch] if (tas > .02) { half4 b2 = SAMPLE_TEXTURE2D_ARRAY(_MotelReliefs, sampler_MotelReliefs, q * 1.7, 16); c = lerp(c, SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, q * 1.7, 16).rgb, tas); rel = lerp(rel, b2.rg * 2 - 1, tas); b.b = b2.b; }
                [branch] if (roche > .02)
                {
                    float3 k = i.p * .06; half3 w = abs(N); w *= w; w *= w; w /= w.x + w.y + w.z;
                    half3 r = SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, k.zy, 13).rgb * w.x + SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, k.xz, 13).rgb * w.y + SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, k.xy, 13).rgb * w.z; c = lerp(c, r * 1.1, roche);
                }
                N = Bosse(N, i.p, q, rel, .6 * saturate(1.25 - dist * .012));
                // traces : profondeur lue autour du pixel, puis pente et creux
                float2 u = (i.p.xz - _MotelTracesP.xy) * _MotelTracesP.z; half bord = saturate((.5 - max(abs(u.x), abs(u.y))) * 12) * (1 - roche);
                [branch] if (bord > 0)
                {
                    float2 t = i.p.xz * _MotelTracesP.z; float e = _MotelTracesP.w * 1.5; half d0 = SAMPLE_TEXTURE2D_LOD(_MotelTraces, sampler_MotelTraces, t, 0).r, dx = SAMPLE_TEXTURE2D_LOD(_MotelTraces, sampler_MotelTraces, t + float2(e, 0), 0).r, dz = SAMPLE_TEXTURE2D_LOD(_MotelTraces, sampler_MotelTraces, t + float2(0, e), 0).r;
                    N = normalize(N + half3(dx - d0, 0, dz - d0) * (2.6 * bord)); occ *= 1 - d0 * bord * .5; c *= lerp(half3(1, 1, 1), half3(.8, .87, .97), d0 * bord);
                }
                m.base = c; m.brillance = lerp(lerp(.3, saturate(b.b * 1.35), tas), .12, roche); m.occ = occ; m.ciel = i.ciel; m.neige = 1 - roche; m.lampe = LampesDynamiques(i.p, N); return Eclairer(m, i.p, N, V);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SommetOmbre
            #pragma fragment PixelOmbre
            #include "Ombres.hlsl"
            struct EO { float4 p : POSITION; float3 n : NORMAL; };
            float4 SommetOmbre(EO i) : SV_POSITION { return PositionOmbre(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 PixelOmbre() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SommetProf
            #pragma fragment PixelProf
            float4 SommetProf(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 PixelProf(float4 h : SV_POSITION) : SV_Target { return h.z; }
            ENDHLSL
        }
    }
}
