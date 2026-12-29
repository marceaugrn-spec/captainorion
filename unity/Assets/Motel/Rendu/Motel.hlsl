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

// Reflets : une capture à 360° du dehors (deux images fondues l'une dans l'autre) et une de la pièce où se trouve Adam.
TEXTURECUBE(_MotelRefletA); SAMPLER(sampler_MotelRefletA); TEXTURECUBE(_MotelRefletB); TEXTURECUBE(_MotelRefletPiece);
float4 _MotelRefletE;                                      // x : présence du dehors, y : fondu A vers B, z : dernier niveau de flou, w : présence de la pièce
float4 _MotelRefletP, _MotelRefletMin, _MotelRefletMax;    // point de vue et murs de la pièce
float4 _MotelPhareP, _MotelPhareD; half4 _MotelPhareC;     // phares du véhicule conduit. P.w : 1 / portée², D.w : cosinus du bord, C.w : allumés

struct Matiere { half3 base; half metal, brillance, occ, ciel; half3 lampe, emission; half neige, peau; half4 miroir; };

float EcartBoite(float2 p, float4 b) { return min(min(p.x - b.x, b.z - p.x), min(p.y - b.y, b.w - p.y)); }

// 1 : plein ciel, 0 : à l'intérieur.
half CielDynamique(float3 p)
{
    half d = 0; for (int i = 0; i < _MotelAbrisN; i++) d = max(d, smoothstep(-.15, 1.1, EcartBoite(p.xz, _MotelAbris[i])));
    d *= 1 - smoothstep(-1.2, 1.4, EcartBoite(p.xz, _MotelCour)); return 1 - d * step(p.y, _MotelAbrisH.x) * .98;
}

// Lampes proches ; chaque lampe reste enfermée dans sa pièce, la lumière ne traverse donc pas les murs.
// Lumière de lampe adoucie : garde la chaleur sans saturer le bois.
half3 Tiede(half3 c) { return lerp(dot(c, half3(.32, .55, .13)).xxx, c, .7); }
half3 LampesDynamiques(float3 p, half3 N)
{
    half3 o = 0;
    for (int i = 0; i < _MotelLampeN; i++)
    {
        float3 a = step(_MotelLampeMin[i].xyz, p) * step(p, _MotelLampeMax[i].xyz), v = _MotelLampeP[i].xyz - p; float d2 = dot(v, v), f = saturate(1 - d2 * _MotelLampeP[i].w);
        // part directe, puis lumière renvoyée par les murs et le sol : sans elle, un personnage vu de dos est noir
        o += Tiede(_MotelLampeC[i].rgb) * (f * a.x * a.y * a.z * (f / (d2 + .35) * saturate((dot(v, N) * rsqrt(d2 + 1e-4) + .15) / 1.15) + (.55 - .15 * N.y) / (1 + d2 * .22)));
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

// ---------- matière physique (PBR) : microfacettes GGX, Fresnel, énergie conservée ----------
// Rugosité au carré. Le relief trop fin pour l'écran devient de la rugosité : la neige et le bois ne scintillent pas.
float Rugosite(half brillance, half3 N) { float r = 1 - brillance; r = max(r * r, .003); float3 u = ddx(N), v = ddy(N); return sqrt(saturate(r * r + min(.5 * (dot(u, u) + dot(v, v)), .16))); }
half3 Speculaire(half3 N, half3 V, half3 L, half3 F0, float a, float nv)
{
    float3 H = normalize((float3)L + V); float nh = saturate(dot(N, H)), lh = saturate(dot(L, H)), nl = saturate(dot(N, L)), a2 = a * a, q = nh * nh * (a2 - 1) + 1.00001, f = 1 - lh, f2 = f * f;
    return min(a2 / (q * q) * nl * .5 / max(1e-4, lerp(2 * nl * nv, nl + nv, a)), 48) * (F0 + (1 - F0) * (f2 * f2 * f));
}
// Part de l'environnement renvoyée par la surface (approximation de Karis, sans texture).
half3 Renvoi(half3 F0, half r, half nv) { half4 k = r * half4(-1, -.0275, -.572, .022) + half4(1, .0425, 1.04, -.04); half g = min(k.x * k.x, exp2(-9.28 * nv)) * k.x + k.y; half2 ab = half2(-1.04, 1.04) * g + k.zw; return F0 * ab.x + ab.y; }

half3 Environnement(float3 p, half3 R, half r, half ciel, half3 lampe)
{
    half3 dehors = CielReflet(R), piece = _MotelInterieur.rgb * 1.4 + lampe * .5; half flou = r * (1.7 - .7 * r) * _MotelRefletE.z;
    [branch] if (_MotelRefletE.x > .01 && ciel > .02 && r < .8)
    {
        half3 c = SAMPLE_TEXTURECUBE_LOD(_MotelRefletA, sampler_MotelRefletA, R, flou).rgb; [branch] if (_MotelRefletE.y > .004) c = lerp(c, SAMPLE_TEXTURECUBE_LOD(_MotelRefletB, sampler_MotelRefletA, R, flou).rgb, _MotelRefletE.y);
        dehors = lerp(dehors, c, _MotelRefletE.x * smoothstep(.8, .6, r));
    }
    float3 bas = p - _MotelRefletMin.xyz, haut = _MotelRefletMax.xyz - p; float bord = min(min(min(bas.x, bas.y), bas.z), min(min(haut.x, haut.y), haut.z));
    [branch] if (_MotelRefletE.w > .01 && bord > -.06 && r < .85)
    {
        // le reflet est recalé sur les murs de la pièce : une lampe se reflète au bon endroit du plancher
        float3 d = R + (abs(R) < 1e-4) * 1e-4, t = max(haut / d, -bas / d); half3 q = (half3)(p + d * min(t.x, min(t.y, t.z)) - _MotelRefletP.xyz);
        piece = lerp(piece, SAMPLE_TEXTURECUBE_LOD(_MotelRefletPiece, sampler_MotelRefletA, q, flou).rgb, _MotelRefletE.w * smoothstep(.85, .65, r));
    }
    return lerp(piece, dehors, ciel);
}

// Lueur des lampes proches sur les surfaces lisses.
half3 LampesLuisantes(float3 p, half3 N, half3 V, half3 F0, float a, float nv)
{
    half3 o = 0; int n = min(_MotelLampeN, 4);
    for (int i = 0; i < n; i++)
    {
        float3 k = step(_MotelLampeMin[i].xyz, p) * step(p, _MotelLampeMax[i].xyz), v = _MotelLampeP[i].xyz - p; float d2 = dot(v, v), f = saturate(1 - d2 * _MotelLampeP[i].w), id = rsqrt(d2 + 1e-4), large = saturate(a + .06 * id), e = a / large;
        o += Tiede(_MotelLampeC[i].rgb) * (f * f / (d2 + .35) * k.x * k.y * k.z * e * e) * Speculaire(N, V, (half3)(v * id), F0, large, nv);
    }
    return o;
}
half PhareEn(float3 p, out float3 L) { float3 v = _MotelPhareP.xyz - p; float d2 = dot(v, v); L = v * rsqrt(d2 + 1e-4); float c = dot(-L, _MotelPhareD.xyz), f = saturate(1 - d2 * _MotelPhareP.w); return f * f * smoothstep(_MotelPhareD.w, lerp(_MotelPhareD.w, 1, .55), c) / (1 + d2 * .02); }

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
    m.ciel = saturate(m.ciel); m.occ = saturate(m.occ); m.lampe = clamp(m.lampe, 0, 16);   // au bord d'un triangle très fin, les valeurs interpolées sortent de leurs limites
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
    float nv = max(.04, abs(dot(N, V))), a = Rugosite(m.brillance, N); half r = sqrt(a); half3 F0 = lerp(half3(.04, .04, .04), m.base, m.metal), dif = m.base * (.96 * (1 - m.metal));
    half3 lum = soleil + amb + m.lampe * lerp(1, m.occ, .5), eclat = l.color * ombre * Speculaire(N, V, l.direction, F0, a, nv);
    [branch] if (m.brillance > .28 && _MotelLampeN > 0) eclat += LampesLuisantes(p, N, V, F0, a, nv);
    [branch] if (_MotelPhareC.w > .01) { float3 L; half f = PhareEn(p, L); lum += _MotelPhareC.rgb * (f * saturate(dot(N, L))); eclat += _MotelPhareC.rgb * f * Speculaire(N, V, (half3)L, F0, a, nv); }
    half3 R = reflect(-V, N); R = normalize(lerp(R, N, a * a)); half3 env = Environnement(p, R, r, m.ciel, m.lampe); env = lerp(env, m.miroir.rgb, m.miroir.a);
    half creux = saturate(pow(nv + m.occ, exp2(-16 * a - 1)) - 1 + m.occ);   // un creux ne reflète pas le ciel
    half3 c = dif * lum + eclat + env * Renvoi(F0, r, nv) * creux + m.emission;
    c += m.neige * _MotelForce.w * Paillettes(p, N, V, l.direction, dist) * (l.color * ombre * 9 + m.lampe * 5);
    return half4(clamp(Brume(c, p, m.ciel, V), 0, 60), 1);   // aucun pixel ne peut éblouir tout l'écran
}
#endif
