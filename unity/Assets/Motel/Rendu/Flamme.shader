Shader "Motel/Flamme"
{
    Properties { _Force ("Force", Range(0,2)) = 1 _Phase ("Décalage", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+5" }
        Blend One One ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Force; float _Phase;
            CBUFFER_END
            float4 _MotelBrume;
            struct E { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct P { float4 h : SV_POSITION; float2 uv : TEXCOORD0; };
            float Al(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Br(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Al(i), Al(i + float2(1, 0)), f.x), lerp(Al(i + float2(0, 1)), Al(i + float2(1, 1)), f.x), f.y); }
            P Sommet(E i)
            {   // toujours face à la caméra, mais toujours verticale
                P o; float3 c = TransformObjectToWorld(float3(0, 0, 0)), v = _WorldSpaceCameraPos - c; float2 d = normalize(v.xz + 1e-4); float t = length(TransformObjectToWorldDir(float3(1, 0, 0), false)); o.h = TransformWorldToHClip(c + float3(d.y, 0, -d.x) * (i.p.x * t) + float3(0, i.p.y * t, 0)); o.uv = i.uv; return o;
            }
            half4 Pixel(P i) : SV_Target
            {
                float t = _MotelBrume.z + _Phase * 7; float2 u = i.uv; float n = Br(float2(u.x * 3.2 + _Phase, u.y * 2.6 - t * 2.3)) * .6 + Br(float2(u.x * 7, u.y * 5 - t * 4.1)) * .4; float x = abs(u.x - .5 + (n - .5) * .34 * u.y) * 2, l = (1 - u.y) * (.55 + .45 * smoothstep(0, .16, u.y)); 
                half f = saturate((l - x) * 2.4 + (n - .55) * 1.5 * u.y) * smoothstep(0, .05, u.y) * smoothstep(1, .75, u.y); half3 c = lerp(half3(1.5, .16, .02), half3(3.4, 1.35, .22), f); c = lerp(c, half3(4.6, 3.1, 1.3), saturate(f * 1.8 - .9) * (1 - u.y)); return half4(c * (f * _Force), 0);
            }
            ENDHLSL
        }
    }
}
