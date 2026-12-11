// Color plano que se dibuja encima de todo (ZTest Always): la flecha de los heridos
// se ve aunque haya paredes en medio, para saber hacia dónde ir.
Shader "FICCT/FlechaEncima"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.85, 0.05, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Overlay" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Entrada { float4 posicion : POSITION; };
            struct Salida { float4 posicion : SV_POSITION; };

            Salida vert(Entrada e)
            {
                Salida s;
                s.posicion = TransformObjectToHClip(e.posicion.xyz);
                return s;
            }

            half4 frag(Salida s) : SV_Target
            {
                return _BaseColor;
            }
            ENDHLSL
        }
    }
}
