// Matériau unique du décor : la couche de texture, la teinte et la lumière cuite viennent des sommets.
#include "Motel.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Teinte; float _Couche, _Echelle; half _Lampe, _Neige, _Alpha, _Vent;
CBUFFER_END

float4 _MotelVent;   // xy : direction, z : force, w : temps
struct Entree { float4 p : POSITION; half4 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; half4 info : TEXCOORD1; half4 lampe : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Passage { float4 h : SV_POSITION; float3 p : TEXCOORD0; centroid half3 n : TEXCOORD1; centroid half4 c : TEXCOORD2; float2 uv : TEXCOORD3; nointerpolation half4 mat : TEXCOORD4; centroid half4 l : TEXCOORD5; };

float3 Vent(float3 p, float y) { float s = _Vent * y * y; p.xz += _MotelVent.xy * (s * _MotelVent.z * (sin(_MotelVent.w * 2.6 + p.x * .9 + p.z * .7) * .6 + sin(_MotelVent.w * 6.1 + p.x * 4) * .25 + .7)); return p; }
Passage Sommet(Entree i)
{
    UNITY_SETUP_INSTANCE_ID(i); Passage o; o.p = Vent(TransformObjectToWorld(i.p.xyz), i.p.y); o.h = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n.xyz); o.c = i.c; o.uv = i.uv * _Echelle; o.mat = half4(floor(i.info.x * 255 + .5), i.info.z, i.info.w, 0);
#if defined(_DYNAMIQUE)
    o.l = half4(0, 0, 0, CielDynamique(o.p));
#else
    half f = _Lampe * lerp(_MotelForce.x, _MotelForce.y, smoothstep(.25, .5, i.info.y)); o.l = half4(Tiede(i.lampe.rgb * i.lampe.rgb) * (4 * f), i.info.y);
#endif
    return o;
}

half4 Pixel(Passage i, bool face : SV_IsFrontFace) : SV_Target
{
    Matiere m = (Matiere)0; half3 N = normalize(i.n) * (face ? 1 : -1), V = GetWorldSpaceNormalizeViewDir(i.p); float couche = _Couche < 0 ? i.mat.x : _Couche; half3 t = _Couche < 0 ? i.c.rgb * i.c.rgb * 4 : _Teinte.rgb;
    half4 a = SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, i.uv, couche), b = SAMPLE_TEXTURE2D_ARRAY(_MotelReliefs, sampler_MotelReliefs, i.uv, couche);
    m.base = a.rgb * lerp(half3(1, 1, 1), t, a.a); N = Bosse(N, i.p, i.uv, b.rg * 2 - 1, 1); m.brillance = clamp(b.b * i.mat.z * 2, 0, .96); m.metal = i.mat.y; m.occ = i.c.a * b.a; m.ciel = i.l.a; m.neige = _Neige;
#if defined(_DYNAMIQUE)
    m.lampe = LampesDynamiques(i.p, N); m.peau = abs(couche - 23) < .5 ? 1 : 0;
    half bord = 1 - saturate(dot(N, V)); m.lampe += (m.lampe + lerp(_MotelInterieur.rgb, _MotelCiel.rgb, m.ciel)) * (bord * bord * bord * 1.2);   // liseré du tissu et des cheveux : la silhouette se détache du décor
#else
    m.lampe = i.l.rgb;
#endif
    return Eclairer(m, i.p, N, V);
}
