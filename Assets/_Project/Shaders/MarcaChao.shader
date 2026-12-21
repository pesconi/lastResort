// Marca de golpe no chão: cor lisa, cortada na beira do piso da sala. Sem o corte, a faixa que passa da parede baixa reaparecia do lado de fora.
Shader "LastResort/MarcaChao"
{
    Properties
    {
        [MainColor][HDR] _BaseColor("Cor", Color) = (1.2, 0.1, 0.05, 1)
        _Metade("Metade do lado do piso (m, sala centrada na origem)", Float) = 9
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float _Metade;
        CBUFFER_END

        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half fog : TEXCOORD2; };

        Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(normalOS);
            o.fog = ComputeFogFactor(o.positionCS.z);
            return o;
        }

        void Cortar(Varyings i) { clip(_Metade - max(abs(i.positionWS.x), abs(i.positionWS.z))); }
        ENDHLSL

        Pass
        {
            Name "Marca"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            half4 Frag(Varyings i) : SV_Target { Cortar(i); return half4(MixFog(_BaseColor.rgb, i.fog), 1); }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Varyings i) : SV_Target { Cortar(i); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { Cortar(i); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
