// Contorno brillante alrededor del soldado mientras tiene el kevlar: la malla inflada un poquito
// por las normales, dibujada solo por detras (Cull Front), asi solo asoma el borde.
Shader "Desertion/ContornoKevlar"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 0.8)
        _Ancho ("Ancho (m)", Float) = 0.012
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Contorno"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Ancho;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert (Attributes a)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(a.positionOS.xyz);
                float3 n = normalize(TransformObjectToWorldNormal(a.normalOS));
                o.positionCS = TransformWorldToHClip(w + n * _Ancho);
                return o;
            }

            half4 frag (Varyings i) : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
