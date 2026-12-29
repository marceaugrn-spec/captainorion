Shader "Motel/Fumee"
{
    // Fumée, vapeur, buée, neige soulevée et étincelles. couleur.a : opacité, uv.z : braise.
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Motel.hlsl"
            struct E { float4 p : POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; }; struct P { float4 h : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; float3 p : TEXCOORD1; };
            float Al(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Br(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Al(i), Al(i + float2(1, 0)), f.x), lerp(Al(i + float2(0, 1)), Al(i + float2(1, 1)), f.x), f.y); }
            P Sommet(E i) { P o; o.p = i.p.xyz; o.h = TransformWorldToHClip(o.p); o.uv = i.uv; o.c = i.c; return o; }
            half4 Pixel(P i) : SV_Target
            {
                half r = length(i.uv.xy - .5) * 2, n = Br(i.uv.xy * 3.1 + i.uv.w) * .6 + Br(i.uv.xy * 7.3 + i.uv.w) * .4, a = saturate(1 - r) * i.c.a; a *= lerp(saturate(n * 1.7 - .1), 1, i.uv.z); half3 l = _MotelCiel.rgb + _MainLightColor.rgb * .35 + half3(1, .6, .3) * (_MotelForce.y * .25);
                half3 c = lerp(l, half3(6, 2.4, .6), i.uv.z); half3 V = GetWorldSpaceNormalizeViewDir(i.p); return half4(Brume(c, i.p, 1 - i.uv.z, V) * a, a * (1 - i.uv.z * .9));
            }
            ENDHLSL
        }
    }
}
