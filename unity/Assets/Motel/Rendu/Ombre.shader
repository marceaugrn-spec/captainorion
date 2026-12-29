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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Force;
            CBUFFER_END
            UNITY_INSTANCING_BUFFER_START(Par)
            UNITY_DEFINE_INSTANCED_PROP(float, _Rond)
            UNITY_INSTANCING_BUFFER_END(Par)
            struct E { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct P { float4 h : SV_POSITION; float3 uv : TEXCOORD0; };
            P Sommet(E i) { UNITY_SETUP_INSTANCE_ID(i); P o; o.h = TransformObjectToHClip(i.p.xyz); o.uv = float3(i.uv * 2 - 1, UNITY_ACCESS_INSTANCED_PROP(Par, _Rond)); return o; }
            half4 Pixel(P i) : SV_Target { half2 q = abs(i.uv.xy); half r = saturate(1 - length(q)), b = saturate((1 - q.x) * 2.2) * saturate((1 - q.y) * 2.2); half a = lerp(b * b * (3 - 2 * b), r * r * (3 - 2 * r), i.uv.z) * _Force; return half4((1 - a).xxx, 1); }
            ENDHLSL
        }
    }
}
