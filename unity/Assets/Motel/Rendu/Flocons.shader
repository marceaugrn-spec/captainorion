Shader "Motel/Flocons"
{
    // Neige qui tombe : un seul nuage de points replié autour de la caméra, entièrement calculé par la puce graphique.
    Properties { }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Sommet
            #pragma fragment Pixel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _FloconsDecalage, _FloconsVent, _FloconsCouleur; float4 _FloconsP; // P : densité, opacité, taille, étirement
            struct E { float4 p : POSITION; float2 uv : TEXCOORD0; }; struct P { float4 h : SV_POSITION; float2 uv : TEXCOORD0; half a : TEXCOORD1; };
            P Sommet(E i)
            {
                P o; float3 q = i.p.xyz, b = float3(34, 15, 34), c = _WorldSpaceCameraPos, w = float3(sin(q.y * 40 + _FloconsDecalage.y * .9), 0, cos(q.x * 40 + _FloconsDecalage.y * .8)) * .25; float3 r = q * b + _FloconsDecalage.xyz * (.8 + .4 * q.zxy) - c; float3 p = r - b * floor(r / b) - b * .5 + c + w;
                float3 v = TransformWorldToView(p); float d = -v.z, t = _FloconsP.z * (.55 + q.x * .9); float3 vit = mul((float3x3)UNITY_MATRIX_V, _FloconsVent.xyz); float2 dir = vit.xy, u = i.uv - .5; float l = length(dir); dir = l > .001 ? dir / l : float2(0, -1); float2 k = float2(-dir.y, dir.x);
                v.xy += k * (u.x * t) + dir * (u.y * t * (1 + l * _FloconsP.w)); o.a = smoothstep(17, 9, d) * smoothstep(.45, 1.5, d) * step(q.y * .618 + q.z * .382, _FloconsP.x) * _FloconsP.y; o.h = mul(UNITY_MATRIX_P, float4(v, 1)); if (o.a < .01) o.h = float4(2, 2, 2, 1); o.uv = i.uv; return o;
            }
            half4 Pixel(P i) : SV_Target { half r = length(i.uv - .5); return half4(_FloconsCouleur.rgb, i.a * smoothstep(.5, .12, r)); }
            ENDHLSL
        }
    }
}
