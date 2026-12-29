Shader "Motel/Verre"
{
    // Vitres : reflet du ciel le jour, lueur chaude vue du dehors la nuit.
    Properties { _Lampe ("Lueur de la pièce", Range(0,2)) = 1 _Givre ("Givre", Range(0,1)) = .25 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Motel.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half _Lampe, _Givre;
            CBUFFER_END
            struct E { float4 p : POSITION; half4 n : NORMAL; float2 uv : TEXCOORD0; };
            struct P { float4 h : SV_POSITION; float3 p : TEXCOORD0; centroid half3 n : TEXCOORD1; float2 uv : TEXCOORD2; centroid half ciel : TEXCOORD3; };
            P Sommet(E i) { P o; o.p = TransformObjectToWorld(i.p.xyz); o.h = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n.xyz); o.uv = i.uv; o.ciel = CielDynamique(_WorldSpaceCameraPos); return o; }
            half4 Pixel(P i, bool face : SV_IsFrontFace) : SV_Target
            {
                half3 N = normalize(i.n) * (face ? 1 : -1), V = GetWorldSpaceNormalizeViewDir(i.p); half f = 1 - saturate(dot(N, V)); f = f * f * f; half g = SAMPLE_TEXTURE2D_ARRAY(_MotelCouleurs, sampler_MotelCouleurs, i.p.xy * .5 + i.p.zz * .5, 17).r; g = saturate(g * 1.6 - .55) * _Givre;
                half a = saturate(.08 + f * .7 + g); half3 c = Environnement(i.p, reflect(-V, N), .12, i.ciel, 0) * (.06 + f * .75) + (_MotelCiel.rgb * i.ciel + _MotelInterieur.rgb) * g + half3(1.5, .86, .4) * (_Lampe * _MotelForce.y * i.ciel * .42); return half4(Brume(c, i.p, i.ciel, V) , a);
            }
            ENDHLSL
        }
    }
}
