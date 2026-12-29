Shader "Motel/Lumineux"
{
    // Ampoules, guirlandes, écrans et enseignes. _Exterieur : suit les lampes du dehors, sinon celles du dedans.
    Properties { _BaseMap ("Image", 2D) = "white" {} [HDR] _Teinte ("Lumière", Color) = (3.2, 2.1, 1.05, 1) _Repos ("Éclat éteint", Range(0,1)) = .2 _Lampe ("Allumage", Range(0,2)) = 1 [Toggle(_IMAGE)] _Img ("Image éclairée", Float) = 0 _Fenetre ("Fenêtre", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma shader_feature_local _IMAGE
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Motel.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Teinte; half _Repos, _Lampe, _Fenetre;
            CBUFFER_END
            struct E { float4 p : POSITION; half4 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; half4 info : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct P { float4 h : SV_POSITION; float3 p : TEXCOORD0; centroid half3 n : TEXCOORD1; centroid half4 c : TEXCOORD2; float2 uv : TEXCOORD3; centroid half ciel : TEXCOORD4; };
            P Sommet(E i)
            {
                UNITY_SETUP_INSTANCE_ID(i); P o; o.p = TransformObjectToWorld(i.p.xyz); o.h = TransformWorldToHClip(o.p); o.n = TransformObjectToWorldNormal(i.n.xyz); o.c = i.c; o.uv = i.uv;
            #if defined(_IMAGE)
                o.ciel = CielDynamique(o.p);
            #else
                o.ciel = i.info.y;
            #endif
                return o;
            }
            half4 Pixel(P i) : SV_Target
            {
                half f = _Lampe * lerp(_MotelForce.x, _MotelForce.y, smoothstep(.25, .5, i.ciel)); half3 V = GetWorldSpaceNormalizeViewDir(i.p), N = normalize(i.n);
            #if defined(_IMAGE)
                Matiere m = (Matiere)0; m.base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb; m.brillance = .25; m.occ = 1; m.ciel = i.ciel; m.lampe = LampesDynamiques(i.p, N); m.emission = m.base * _Teinte.rgb * (f * _Repos); return Eclairer(m, i.p, N, V);
            #else
                half3 t = i.c.rgb * i.c.rgb * 4; half bas = lerp(1, .55 + .45 * saturate(i.uv.y), _Fenetre); half3 c = _Teinte.rgb * lerp(half3(1, 1, 1), t / max(.2, max(t.r, max(t.g, t.b))), .55 * (1 - _Fenetre)) * (_Repos + f) * bas; c += Environnement(i.p, reflect(-V, N), .1, i.ciel, 0) * (.14 * _Fenetre); return half4(Brume(c, i.p, i.ciel, V), 1);
            #endif
            }
            ENDHLSL
        }
    }
}
