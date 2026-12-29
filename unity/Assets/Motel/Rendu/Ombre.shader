Shader "Motel/Ombre"
{
    // Ombre de contact douce sous les meubles, les personnages et les véhicules.
    Properties { _Force ("Force", Range(0,1)) = .5 _Rond ("Arrondi", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-60" }
        Blend DstColor Zero ZWrite Off Offset -2, -2
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Force, _Rond;
            CBUFFER_END
            struct E { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct P { float4 h : SV_POSITION; float2 uv : TEXCOORD0; };
            P Sommet(E i) { P o; o.h = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * 2 - 1; return o; }
            half4 Pixel(P i) : SV_Target { half2 q = abs(i.uv); half r = saturate(1 - length(q)), b = saturate((1 - q.x) * 2.2) * saturate((1 - q.y) * 2.2); half a = lerp(b * b * (3 - 2 * b), r * r * (3 - 2 * r), _Rond) * _Force; return half4((1 - a).xxx, 1); }
            ENDHLSL
        }
    }
}
