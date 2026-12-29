Shader "Motel/Sapin"
{
    // Branches enneigées, dessinées par paquets (instances), avec un léger balancement au vent.
    Properties { _BaseMap ("Branches", 2D) = "white" {} _Coupe ("Découpe", Range(0,1)) = .45 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Motel.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST; half _Coupe;
        CBUFFER_END
        float4 _MotelVent;   // xy : direction, z : force, w : temps
        float3 Balancer(float3 p, half souple) { float f = sin(_MotelVent.w * 1.7 + p.x * .35 + p.z * .27) * .6 + sin(_MotelVent.w * 4.3 + p.x * 1.9 + p.y) * .22 + .5; p.xz += _MotelVent.xy * (f * _MotelVent.z * souple * .28); return p; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" } AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            struct E { float4 p : POSITION; half4 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct P { float4 h : SV_POSITION; float3 p : TEXCOORD0; centroid half3 n : TEXCOORD1; centroid half4 c : TEXCOORD2; float2 uv : TEXCOORD3; centroid half3 nuance : TEXCOORD4; };
            P Sommet(E i) { UNITY_SETUP_INSTANCE_ID(i); P o; o.p = Balancer(TransformObjectToWorld(i.p.xyz), i.c.b); o.h = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n.xyz); o.c = i.c; o.uv = i.uv; float2 k = frac(sin(float2(dot(UNITY_MATRIX_M._m03_m23, float2(12.9, 78.2)), dot(UNITY_MATRIX_M._m03_m23, float2(39.3, 11.1)))) * 43758.5); o.nuance = lerp(.82, 1.1, k.x) * lerp(half3(1.05, 1, .9), half3(.92, 1, 1.05), k.y); return o; }
            half4 Pixel(P i) : SV_Target
            {
                half4 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); a.a = saturate((a.a - _Coupe) / max(fwidth(a.a), .0001) + .5); clip(a.a - .02);
                // les branches collées à la caméra s'effacent en pointillé : on voit toujours Adam
                float2 e = floor(i.h.xy); float pres = distance(_WorldSpaceCameraPos, i.p); clip(smoothstep(.9, 3, pres) - .98 * frac(52.9829189 * frac(dot(e, float2(.06711056, .00583715)))));
                Matiere m = (Matiere)0; half3 N = normalize(i.n); m.base = a.rgb * lerp(i.nuance, 1, saturate(a.b * 1.5 - .5)); m.brillance = .15; m.occ = lerp(.25, 1, i.c.a); m.ciel = lerp(.35, 1, i.c.a); m.neige = saturate(a.b * 1.5 - .5) * .6; m.lampe = LampesDynamiques(i.p, N); half4 c = Eclairer(m, i.p, N, GetWorldSpaceNormalizeViewDir(i.p)); c.a = a.a; return c;
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SommetOmbre
            #pragma fragment PixelOmbre
            #pragma multi_compile_instancing
            #include "Ombres.hlsl"
            struct EO { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct PO { float4 h : SV_POSITION; float2 uv : TEXCOORD0; };
            PO SommetOmbre(EO i) { UNITY_SETUP_INSTANCE_ID(i); PO o; o.h = PositionOmbre(Balancer(TransformObjectToWorld(i.p.xyz), i.c.b), TransformObjectToWorldNormal(i.n)); o.uv = i.uv; return o; }
            half4 PixelOmbre(PO i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Coupe); return 0; }
            ENDHLSL
        }
    }
}
