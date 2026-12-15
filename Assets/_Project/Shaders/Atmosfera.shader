// Luz e neblina falsas, baratas: transparente, sem escrever profundidade.
// Feixe: cone aditivo que some nas bordas (pelo ângulo de visão) e embaixo (uv.y = 0 no chão).
// Neblina: plano com ruído que desliza devagar, misturado por alfa.
Shader "LastResort/Atmosfera"
{
    Properties
    {
        [HDR] _BaseColor("Cor", Color) = (0.6, 0.75, 1, 0.2)
        _BaseMap("Ruído", 2D) = "white" {}
        _Scroll("Deslize do ruído (xy, zw)", Vector) = (0.01, 0.005, -0.007, 0.004)
        _EdgeSoftness("Borda suave", Range(0.1, 8)) = 2
        _VerticalFade("Some embaixo", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend("Origem", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Destino", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Atmosfera"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                float4 _Scroll;
                half _EdgeSoftness;
                half _VerticalFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float2 uvWorld : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.uvWorld = p.positionWS.xz * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normalWS) * (frontFace ? 1.0 : -1.0);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half edge = pow(saturate(abs(dot(n, v))), _EdgeSoftness);
                half vertical = lerp(1.0h, saturate(i.uv.y), _VerticalFade);
                float t = _Time.y;
                half noise = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvWorld + _Scroll.xy * t).r
                           * SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uvWorld * 1.7 + _Scroll.zw * t).r * 2.0h;
                half a = _BaseColor.a * edge * vertical * noise;
                return half4(_BaseColor.rgb * a, a);
            }
            ENDHLSL
        }
    }
}
