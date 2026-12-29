Shader "Hidden/Motel/Trace"
{
    // Dessine empreintes et traces de roues dans l'image de profondeur de la neige, et les efface quand il neige.
    SubShader
    {
        ZTest Always ZWrite Off Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
        struct E { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; }; struct P { float4 h : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
        P Sommet(E i)
        {
            P o; o.h = float4(i.p.xy * 2 - 1, .5, 1);
        #if UNITY_UV_STARTS_AT_TOP
            o.h.y = -o.h.y;
        #endif
            o.uv = i.uv; o.c = i.c; return o;
        }
        ENDHLSL
        Pass
        {
            BlendOp Max Blend One One
            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            half4 Pixel(P i) : SV_Target
            {   // couleur.g = 0 : semelle ; 1 : pneu
                float2 u = i.uv * 2 - 1; half r; if (i.c.g < .5) { float2 a = float2(u.x * 1.15, (u.y - .32) * 1.6), b = float2(u.x * 1.5, (u.y + .58) * 2.5); r = max(smoothstep(1.05, .7, length(a)), smoothstep(1.05, .7, length(b))) * (.82 + .18 * step(.5, frac(u.y * 5))); } else r = smoothstep(1, .8, abs(u.x)) * (.72 + .28 * step(.45, frac(u.y * 2 + abs(u.x) * .7))); return (r * i.c.r).xxxx;
            }
            ENDHLSL
        }
        Pass
        {
            BlendOp RevSub Blend One One
            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            half4 Pixel(P i) : SV_Target { return i.c.rrrr; }
            ENDHLSL
        }
    }
}
