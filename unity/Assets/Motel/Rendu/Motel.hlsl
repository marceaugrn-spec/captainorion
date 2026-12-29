// Lumière commune à tous les matériaux du motel.
// Le décor fixe porte sa lumière cuite dans les sommets (creux, part de ciel visible, lampes et rebonds) : presque rien à calculer sur l'iPhone.
// Les objets mobiles (_DYNAMIQUE) retrouvent la même ambiance à partir des volumes du motel et des lampes les plus proches.
#ifndef MOTEL_COMMUN
#define MOTEL_COMMUN
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D_ARRAY(_MotelCouleurs); SAMPLER(sampler_MotelCouleurs);   // rgb : couleur, a : part de la teinte
TEXTURE2D_ARRAY(_MotelReliefs); SAMPLER(sampler_MotelReliefs);     // rg : relief, b : brillance, a : creux
TEXTURE2D(_MotelTraces); SAMPLER(sampler_MotelTraces);             // empreintes et traces de roues autour du joueur

#define MOTEL_LAMPES 8
#define MOTEL_ABRIS 6
half4 _MotelCiel, _MotelSol, _MotelInterieur, _MotelHorizon, _MotelZenith;
float4 _MotelBrume;        // x : densité, y : exposant, z : temps, w : part du soleil dans la brume
half4 _MotelForce;         // x : lampes intérieures, y : lampes extérieures, z : vacillement du feu, w : éclat des flocons
float4 _MotelTracesP;      // xy : centre, z : 1 / taille de la zone, w : 1 / nombre de pixels
float4 _MotelAbris[MOTEL_ABRIS]; float4 _MotelAbrisH; float4 _MotelCour; // x0 z0 x1 z1 en mètres
float4 _MotelLampeP[MOTEL_LAMPES], _MotelLampeC[MOTEL_LAMPES], _MotelLampeMin[MOTEL_LAMPES], _MotelLampeMax[MOTEL_LAMPES];
int _MotelLampeN, _MotelAbrisN;

struct Matiere { half3 base; half metal, brillance, occ, ciel; half3 lampe, emission; half neige, peau; };

float EcartBoite(float2 p, float4 b) { return min(min(p.x - b.x, b.z - p.x), min(p.y - b.y, b.w - p.y)); }

// 1 : plein ciel, 0 : à l'intérieur.
half CielDynamique(float3 p)
{
    half d = 0; for (int i = 0; i < _MotelAbrisN; i++) d = max(d, smoothstep(-.15, 1.1, EcartBoite(p.xz, _MotelAbris[i])));
    d *= 1 - smoothstep(-1.2, 1.4, EcartBoite(p.xz, _MotelCour)); return 1 - d * step(p.y, _MotelAbrisH.x) * .98;
}

// Lampes proches ; chaque lampe reste enfermée dans sa pièce, la lumière ne traverse donc pas les murs.
half3 LampesDynamiques(float3 p, half3 N)
{
    half3 o = 0;
    for (int i = 0; i < _MotelLampeN; i++)
    {
        float3 a = step(_MotelLampeMin[i].xyz, p) * step(p, _MotelLampeMax[i].xyz), v = _MotelLampeP[i].xyz - p; float d2 = dot(v, v), f = saturate(1 - d2 * _MotelLampeP[i].w);
        o += _MotelLampeC[i].rgb * (f * f / (d2 + .35) * saturate((dot(v, N) * rsqrt(d2 + 1e-4) + .15) / 1.15) * a.x * a.y * a.z);
    }
    return o;
}

// Relief sans tangentes stockées : le repère est déduit de l'écran.
half3 Bosse(half3 N, float3 p, float2 uv, half2 xy, half force)
{
    float3 dp1 = ddx(p), dp2 = ddy(p); float2 d1 = ddx(uv), d2 = ddy(uv); float3 a = cross(dp2, N), b = cross(N, dp1), T = a * d1.x + b * d2.x, B = a * d1.y + b * d2.y;
    float m = rsqrt(max(dot(T, T), max(dot(B, B), 1e-12))) * (dot(dp1, a) < 0 ? -1 : 1);   // le signe rend le calcul juste sur toutes les puces
    return normalize(N + (half3)(T * m * xy.x + B * m * xy.y) * force);
}

half3 CielReflet(half3 R) { half y = R.y; return y > 0 ? lerp(_MotelHorizon.rgb, _MotelZenith.rgb, sqrt(y)) : lerp(_MotelHorizon.rgb, _MotelSol.rgb, saturate(-y * 3)); }

half Paillettes(float3 p, half3 N, half3 V, half3 L, float dist)
{
    float2 q = p.xz * 60 + p.y * 13, c = floor(q); float3 r = frac(sin(float3(dot(c, float2(12.71, 31.17)), dot(c, float2(26.95, 18.33)), dot(c, float2(41.92, 37.19)))) * 43758.5453);
    half3 n = normalize((half3)(r * 2 - 1) + N * .9), h = normalize(L + V); half k = saturate(dot(n, h)); k *= k; k *= k; k *= k; k *= k; k *= k; k *= k; k *= k;
    return k * smoothstep(.5, .1, length(frac(q) - .5)) * saturate(1 - dist * .09);
}

half3 Brume(half3 c, float3 p, half ciel, half3 V)
{
    float d = distance(_WorldSpaceCameraPos, p); half f = 1 - exp(-pow(max(0, d * _MotelBrume.x), _MotelBrume.y)); f *= smoothstep(.06, .3, ciel);
    half s = saturate(dot(-V, _MainLightPosition.xyz)); s *= s; s *= s; return lerp(c, _MotelHorizon.rgb + _MainLightColor.rgb * (s * _MotelBrume.w), f);
}

half4 Eclairer(Matiere m, float3 p, half3 N, half3 V)
{
#if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    float4 sc = ComputeScreenPos(TransformWorldToHClip(p));
#else
    float4 sc = TransformWorldToShadowCoord(p);
#endif
    Light l = GetMainLight(sc, p, half4(1, 1, 1, 1)); half loin = GetMainLightShadowFade(p), ndl = dot(N, l.direction), dist = distance(_WorldSpaceCameraPos, p);
    half ombre = l.shadowAttenuation * lerp(1, smoothstep(.1, .5, m.ciel), loin) * smoothstep(.0, .05, m.ciel);
    half s = lerp(saturate(ndl), saturate((ndl + .3) / 1.3), max(m.neige * .7, m.peau * .6)) * ombre, h = N.y * .5 + .5;
    half3 soleil = l.color * s; soleil *= lerp(half3(1, 1, 1), lerp(half3(1.15, .8, .66), half3(1, 1, 1), saturate(ndl * 2)), m.peau);
    half3 amb = lerp(_MotelSol.rgb, _MotelCiel.rgb, h) * (m.ciel * m.occ) + _MotelInterieur.rgb * ((1 - m.ciel) * m.occ);
    half ru = 1 - m.brillance, a2 = ru * ru; a2 = a2 * a2 + .002; half3 H = normalize(l.direction + V); half nh = saturate(dot(N, H)), nv = max(.05, dot(N, V)), q = nh * nh * (a2 - 1) + 1, D = min(24, a2 / (q * q) * .32);
    half fr = 1 - nv; fr = fr * fr * fr * fr * fr; half3 F0 = lerp(half3(.04, .04, .04), m.base, m.metal), F = F0 + (1 - F0) * (fr * m.brillance);
    half3 env = CielReflet(reflect(-V, N)) * lerp(.6, 1, m.brillance) * m.ciel + _MotelInterieur.rgb * (1.4 * (1 - m.ciel)) + m.lampe * .5;
    half3 c = m.base * (1 - m.metal) * (soleil + amb + m.lampe * lerp(1, m.occ, .5)) + l.color * (saturate(ndl) * ombre * D * .25 / nv) * F + env * F * m.occ + m.emission;
    c += m.neige * _MotelForce.w * Paillettes(p, N, V, l.direction, dist) * (l.color * ombre * 9 + m.lampe * 5);
    return half4(Brume(c, p, m.ciel, V), 1);
}
#endif
