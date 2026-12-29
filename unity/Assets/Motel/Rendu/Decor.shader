Shader "Motel/Decor"
{
    Properties
    {
        _Teinte ("Teinte imposée", Color) = (1,1,1,1)
        _Couche ("Couche imposée (-1 : celle du modèle)", Float) = -1
        _Echelle ("Échelle", Float) = 1
        _Lampe ("Lampes de la pièce", Range(0,2)) = 1
        _Neige ("Neige", Range(0,1)) = 0
        _Vent ("Souplesse au vent", Range(0,4)) = 0
        _Alpha ("Alpha", Range(0,1)) = 1
        [Toggle(_DYNAMIQUE)] _Dyn ("Objet mobile", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Faces ("Faces cachées", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Faces]
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma shader_feature_local _DYNAMIQUE
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM
            #include "Decor.hlsl"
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
            #include "Decor.hlsl"
            #include "Ombres.hlsl"
            struct EO { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 SommetOmbre(EO i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return PositionOmbre(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n)); }
            half4 PixelOmbre() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SommetProf
            #pragma fragment PixelProf
            #pragma multi_compile_instancing
            #include "Decor.hlsl"
            struct EP { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 SommetProf(EP i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half4 PixelProf(float4 h : SV_POSITION) : SV_Target { return h.z; }
            ENDHLSL
        }
    }
}
