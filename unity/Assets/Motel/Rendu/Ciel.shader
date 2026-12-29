Shader "Motel/Ciel"
{
    // Ciel polaire : dégradé selon l'heure, soleil ou lune, étoiles, voie lactée, nuages et aurores boréales.
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _MotelHorizon, _MotelZenith, _CielSoleilC; float4 _CielSoleil, _CielP; // P : nuit, nuages, poudrerie, aurore
            float4 _MotelBrume;
            struct E { float4 p : POSITION; }; struct P { float4 h : SV_POSITION; float3 d : TEXCOORD0; };
            P Sommet(E i) { P o; o.d = i.p.xyz; o.h = TransformObjectToHClip(i.p.xyz); return o; }
            float Al(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Br(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Al(i), Al(i + float2(1, 0)), f.x), lerp(Al(i + float2(0, 1)), Al(i + float2(1, 1)), f.x), f.y); }
            half3 Aurore(float3 n, float t)
            {
                half3 c = 0; float2 b = n.xz / (n.y * .9 + .16);
                for (int i = 0; i < 9; i++)
                {
                    float f = i / 9.0; float2 p = b * (1 + f * .42) * .62, w = float2(Br(p * .8 + t * .02), Br(p * .8 + 7.3 - t * .016)); float r = 1 - abs(Br(p * float2(.55, 1.1) + w * 1.9 + float2(t * .012, 0)) * 2 - 1);
                    r = pow(saturate(r), 11) * (.55 + .75 * Br(p * 9 + w * 3)); c += r * exp(-f * 2.1) * lerp(half3(.12, 1, .5), half3(.52, .22, .95), smoothstep(.25, .95, f));
                }
                return c * (.42 * smoothstep(.04, .2, n.y) * (1 - .45 * smoothstep(.6, 1, n.y)));
            }
            half4 Pixel(P i) : SV_Target
            {
                float3 n = normalize(i.d); float t = _MotelBrume.z, y = max(n.y, 0); half nuit = _CielP.x, nuages = _CielP.y; half3 c = lerp(_MotelHorizon.rgb, _MotelZenith.rgb, pow(y, .52)); float s = saturate(dot(n, _CielSoleil.xyz));
                c += _CielSoleilC.rgb * (pow(s, 6) * .16 * (1 - nuit) + pow(s, 60) * .3 + smoothstep(.9994, .9997, s) * (nuit > .5 ? 1.6 : 9));
                [branch] if (nuit > .02 && n.y > 0)
                {
                    float3 q = n * 190, id = floor(q), f = frac(q) - .5; float r = frac(sin(dot(id, float3(12.98, 78.23, 37.72))) * 43758.54), e = step(.988, r) * smoothstep(.42, 0, length(f)) * (.6 + .4 * sin(t * 3 + r * 900));
                    float bande = exp(-pow(dot(n, normalize(float3(.5, .35, .8))) * 3.4, 2)), lac = bande * (.35 + .65 * Br(n.xy * 7 + n.z * 4)) * (.5 + .5 * Br(n.zx * 17)); e += step(.975, frac(sin(dot(floor(n * 330), float3(39.3, 11.1, 83.1))) * 24634.63)) * bande * .55;
                    c += nuit * (1 - nuages * .8) * smoothstep(0, .18, n.y) * (e * half3(1, .95, .86) + lac * half3(.05, .055, .1));
                }
                [branch] if (_CielP.w > .01 && n.y > .03) c += Aurore(n, t) * _CielP.w;
                [branch] if (nuages > .01 && n.y > .02)
                {
                    float2 p = n.xz / (n.y + .12) * 1.4 + t * .006; float k = Br(p) * .5 + Br(p * 2.3 + 3) * .28 + Br(p * 5.1) * .14 + Br(p * 11) * .08, ep = smoothstep(.62 - nuages * .4, .85, k);
                    half3 cl = lerp(_MotelHorizon.rgb * 1.08, _CielSoleilC.rgb * (.35 * (1 - nuit)) + _MotelZenith.rgb * .5 + _MotelHorizon.rgb * .4, saturate(1 - ep * .7)); c = lerp(c, cl, ep * smoothstep(.02, .22, n.y) * .85);
                }
                return half4(lerp(c, _MotelHorizon.rgb, _CielP.z * (1 - y * .45)), 1);
            }
            ENDHLSL
        }
    }
}
