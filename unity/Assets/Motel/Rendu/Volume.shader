Shader "Hidden/Motel/Volume"
{
    // Lumière volumétrique : rayons du soleil entre les sapins et par les portes, halo des lampes dans l'air glacé, faisceau des phares.
    // Calculée au quart de la définition, lissée puis remontée en respectant les contours. Rien n'est stocké d'une image à l'autre.
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #include "Motel.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        TEXTURE2D(_MotelVolume); float4 _MotelVol, _MotelVolQ, _MotelVolT, _MotelVent;   // Vol : air au soleil, air sous les lampes, direction, irrégularité ; Q : portée, pas, présence ; T : 1/largeur, 1/hauteur, largeur, hauteur
        struct V { float4 h : SV_POSITION; float2 uv : TEXCOORD0; };
        V Plein(uint n : SV_VertexID) { V o; o.h = GetFullScreenTriangleVertexPosition(n); o.uv = GetFullScreenTriangleTexCoord(n); return o; }
        float Loin(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
        ENDHLSL
        Pass
        {
            Name "Marche"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Plein
            #pragma fragment Marche
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            float Al(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Volutes(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(Al(i), Al(i + float3(1, 0, 0)), f.x), lerp(Al(i + float3(0, 1, 0)), Al(i + float3(1, 1, 0)), f.x), f.y), lerp(lerp(Al(i + float3(0, 0, 1)), Al(i + float3(1, 0, 1)), f.x), lerp(Al(i + float3(0, 1, 1)), Al(i + float3(1, 1, 1)), f.x), f.y), f.z); }
            float Phase(float c, float g) { float k = 1 + g * g - 2 * g * c; return (1 - g * g) / (k * sqrt(k)); }
            // lumière d'une lampe accumulée le long du regard : calcul exact, sans pas
            half3 Halo(int i, float3 o, float3 d, float T)
            {
                float3 v = _MotelLampeP[i].xyz - o, k = 1 / (d + (abs(d) < 1e-5) * 1e-5), a = (_MotelLampeMin[i].xyz - o) * k, b = (_MotelLampeMax[i].xyz - o) * k, n = min(a, b), x = max(a, b); float t0 = max(max(n.x, max(n.y, n.z)), 0), t1 = min(min(x.x, min(x.y, x.z)), T), tc = dot(v, d), h2 = max(dot(v, v) - tc * tc, 0), h = sqrt(h2 + .05), w = saturate(1 - h2 * _MotelLampeP[i].w);
                return t1 > t0 ? _MotelLampeC[i].rgb * ((atan((t1 - tc) / h) - atan((t0 - tc) / h)) / h * w * w) : 0;
            }
            half4 Marche(V i) : SV_Target
            {
                float z = SampleSceneDepth(i.uv);
            #if !UNITY_REVERSED_Z
                z = lerp(UNITY_NEAR_CLIP_VALUE, 1, z);
            #endif
                float3 o = _WorldSpaceCameraPos, d = ComputeWorldSpacePosition(i.uv, z, UNITY_MATRIX_I_VP) - o; float L = length(d), T = min(L, _MotelVolQ.x); d /= max(L, 1e-4);
                int n = (int)_MotelVolQ.y; float j = InterleavedGradientNoise(i.h.xy, 0), s = 0, ph = 0, avant = 0;
                [loop] for (int k = 0; k < n; k++)
                {
                    float q = (k + 1.0) / n, ap = T * q * q, dt = ap - avant, t = avant + dt * j; avant = ap; float3 p = o + d * t; float air = exp(-max(0, p.y) * .07);   // pas serrés près de l'œil
                    [branch] if (_MotelVol.w > .01) air *= lerp(1, Volutes(p * .22 + float3(-_MotelVent.w * .9, _MotelVent.w * .12, _MotelVent.w * .3) * (.3 + _MotelVent.z)) * 1.9, _MotelVol.w);
                    [branch] if (_MotelVol.x > .0001) s += lerp(MainLightRealtimeShadow(TransformWorldToShadowCoord(p)), 1, GetMainLightShadowFade(p)) * air * dt;
                    [branch] if (_MotelPhareC.w > .01) { float3 l; ph += PhareEn(p, l) * air * dt; }
                }
                float c = dot(d, _MainLightPosition.xyz); half3 e = _MainLightColor.rgb * (s * _MotelVol.x * (Phase(c, _MotelVol.z) * .8 + .2));
                half3 lampes = 0; for (int m = 0; m < _MotelLampeN; m++) lampes += Halo(m, o, d, min(L, 60)); e += lampes * _MotelVol.y + _MotelPhareC.rgb * (ph * _MotelVol.y * 1.4);
                return half4(min(e * _MotelVolQ.z, 24), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Lissage"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Plein
            #pragma fragment Lissage
            half4 Lissage(V i) : SV_Target
            {
                float z = Loin(i.uv); half3 c = 0; half w = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 u = i.uv + float2(x, y) * _MotelVolT.xy; half k = 1 / (.02 + abs(Loin(u) - z) / z); c += SAMPLE_TEXTURE2D_LOD(_MotelVolume, sampler_PointClamp, u, 0).rgb * k; w += k; } return half4(c / w, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Remontée"
            Blend One One
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Plein
            #pragma fragment Remontee
            half4 Remontee(V i) : SV_Target
            {
                float2 q = i.uv * _MotelVolT.zw - .5, b = floor(q), f = q - b; float z = Loin(i.uv); half3 c = 0; half w = 0;
                for (int k = 0; k < 4; k++) { float2 e = float2(k & 1, k >> 1), u = (b + e + .5) * _MotelVolT.xy, g = lerp(1 - f, f, e); half p = (g.x * g.y + .002) / (.01 + abs(Loin(u) - z) / z); c += SAMPLE_TEXTURE2D_LOD(_MotelVolume, sampler_PointClamp, u, 0).rgb * p; w += p; } return half4(c / w, 0);
            }
            ENDHLSL
        }
    }
}
