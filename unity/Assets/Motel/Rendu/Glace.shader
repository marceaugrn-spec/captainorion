Shader "Motel/Glace"
{
    // Lac gelé, glaçons, glacier et eau : fresnel, fissures en profondeur et reflets du ciel. Aucune capture d'écran, donc peu coûteux.
    Properties { _Teinte ("Teinte", Color) = (.35, .62, .78, 1) _Fond ("Teinte profonde", Color) = (.04, .16, .26, 1) _Couche ("Couche", Float) = 17 _Echelle ("Échelle", Float) = .12 _Relief ("Relief", Range(0,2)) = .4 _Brillance ("Brillance", Range(0,1)) = .88 _Coule ("Vitesse", Vector) = (0,0,0,0) _Profondeur ("Profondeur", Range(0,2)) = .5 _Lampe ("Lampes", Range(0,2)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+15" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #include "Motel.hlsl"
            TEXTURE2D(_MotelMiroir); SAMPLER(sampler_MotelMiroir); float4x4 _MotelMiroirVP; float4 _MotelMiroirP;   // P : hauteur du plan, présence, dernier niveau de flou
            CBUFFER_START(UnityPerMaterial)
            half4 _Teinte, _Fond; float4 _Coule; float _Couche, _Echelle; half _Relief, _Brillance, _Profondeur, _Lampe;
            CBUFFER_END
            struct E { float4 p : POSITION; half4 n : NORMAL; };
            struct P { float4 h : SV_POSITION; float3 p : TEXCOORD0; centroid half3 n : TEXCOORD1; centroid half ciel : TEXCOORD2; };
            P Sommet(E i) { P o; o.p = TransformObjectToWorld(i.p.xyz); o.h = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n.xyz); o.ciel = CielDynamique(o.p); return o; }
            half4 Pixel(P i, bool face : SV_IsFrontFace) : SV_Target
            {
                half3 N = normalize(i.n) * (face ? 1 : -1), V = GetWorldSpaceNormalizeViewDir(i.p); float2 u = (abs(N.y) > .5 ? i.p.xz : float2(i.p.x + i.p.z, i.p.y)) * _Echelle, t = _Coule.xy * _MotelBrume.z; half4 b = SAMPLE_TEXTURE2D_ARRAY(_MotelReliefs, sampler_MotelReliefs, u + t, _Couche);
                half2 b2 = SAMPLE_TEXTURE2D_ARRAY(_MotelReliefs, sampler_MotelReliefs, u * 2.3 - t * 1.3, _Couche).rg; half2 xy = (b.rg + b2 - 1) * _Relief; half3 n = abs(N.y) > .5 ? normalize(half3(N.x + xy.x, N.y, N.z + xy.y)) : normalize(N + half3(xy.x, xy.y, -xy.x) * .6);
                float2 dec = V.xz / max(.25, V.y) * (_Profondeur * _Echelle); half3 haut = SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, u + t, _Couche).rgb, bas = SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, u * .7 - dec, _Couche).rgb;
                Matiere m = (Matiere)0; half nv = saturate(dot(N, V)); m.base = lerp(_Teinte.rgb * haut * 1.4, _Fond.rgb + _Teinte.rgb * bas * bas * .8, nv * saturate(_Profondeur * 1.6)); m.brillance = _Brillance; m.occ = 1; m.ciel = i.ciel; m.lampe = LampesDynamiques(i.p, n) * _Lampe;
                m.brillance = _Brillance * lerp(.72, 1, b.b);   // les fissures blanches et le givre sont mats
                [branch] if (_MotelMiroirP.y > .01 && abs(i.p.y - _MotelMiroirP.x) < .2)
                {
                    float4 q = mul(_MotelMiroirVP, float4(i.p.x + (n.x - N.x) * 1.6, _MotelMiroirP.x, i.p.z + (n.z - N.z) * 1.6, 1)); float2 e = q.xy / max(q.w, 1e-3) * .5 + .5; half ru = 1 - m.brillance;
                    m.miroir = half4(SAMPLE_TEXTURE2D_LOD(_MotelMiroir, sampler_MotelMiroir, e, ru * 1.6 * _MotelMiroirP.z).rgb, _MotelMiroirP.y * step(0, q.w) * saturate(min(min(e.x, 1 - e.x), min(e.y, 1 - e.y)) * 12));
                }
                return Eclairer(m, i.p, n, V);
            }
            ENDHLSL
        }
    }
}
