// Clarão muito fraco no chão, em volta dos pés da sombra (Arte A1): garante contraste para o preto nos cantos escuros sem mexer na
// luz da sala. Mistura de tela: vários juntos não estouram.
Shader "LastResort/ClaraoChao"
{
    Properties
    {
        [MainColor] _BaseColor("Cor", Color) = (0.05, 0.06, 0.075, 1)
        _Filtro("Filtro", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-50" }
        Blend One OneMinusSrcColor
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Filtro;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half d = saturate((1.0h - length(i.uv - 0.5) * 2.0h) * 1.7h); // patamar no meio, borda macia
                return half4(_BaseColor.rgb * (d * d * (3.0h - 2.0h * d) * _Filtro), 1.0h);
            }
            ENDHLSL
        }
    }
}
