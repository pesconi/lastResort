// Gente pintada sob a sombra (Arte A1). O mesmo modelo, com um número por personagem (_Filtro): 0 é a pessoa, com a cor pintada e a
// luz da sala; 1 é a sombra, preta, com a borda que se desfia, olhos pálidos e um fio de luz só no que está virado para cima.
// Entre os dois, a sombra se desfaz em manchas com a borda em brasa. A falha global do filtro (_LR_Falha) abre manchas por instantes.
Shader "LastResort/Pessoa"
{
    Properties
    {
        [MainTexture] _BaseMap("Pintura", 2D) = "white" {}
        [MainColor] _BaseColor("Tom", Color) = (1, 1, 1, 1)
        _LuzPropria("Luz propria da pessoa", Color) = (1.22, 1.13, 1.06, 1)
        [HDR] _FioPessoa("Fio de luz da pessoa (preto = nenhum)", Color) = (0, 0, 0, 1)
        _FioDeLuz("Fio de luz de cima", Color) = (0.95, 1.08, 1.30, 1)
        _CorSombra("Corpo da sombra", Color) = (0.002, 0.002, 0.003, 1)
        [HDR] _CorBrasa("Borda da troca", Color) = (3.2, 1.05, 0.28, 1)
        [HDR] _CorOlhos("Olhos da sombra", Color) = (1.35, 1.32, 1.12, 1)
        [HDR] _CorAviso("Aviso de golpe", Color) = (1.7, 0.30, 0.05, 1)
        _OlhoE("Olho esquerdo (repouso)", Vector) = (-0.034, 1.665, 0.075, 0)
        _OlhoD("Olho direito (repouso)", Vector) = (0.034, 1.665, 0.075, 0)
        _Contorno("Contorno do aviso (pontos numa tela de 1080)", Range(0, 8)) = 3
        _Brilho("Brilho de metal", Range(0, 3)) = 0
        _RaioOlho("Raio do olho (0 = sem olhos)", Float) = 0.013
        _Desfiar("Desfiado da borda", Range(0, 0.6)) = 0.34
        _SoCurva("Fio de luz so onde a superficie curva (1 = pano liso nao acende)", Range(0, 1)) = 0
        _Filtro("Filtro", Range(0, 1)) = 0
        _Sumir("Sumir", Range(0, 1)) = 0
        _Olhos("Olhos acesos", Range(0, 1)) = 1
        _Semente("Semente", Float) = 0
        _Aviso("Aviso", Range(0, 1)) = 0
        _Flash("Flash", Color) = (0, 0, 0, 0)
        [NoScaleOffset] _ManchaMapa("Mancha: quando cada ponto se suja (linear; branco = nunca)", 2D) = "white" {}
        _NevoaBorda("Mancha com filtro, borda (linear)", Vector) = (0.030, 0.030, 0.040, 0)
        _NevoaMiolo("Mancha com filtro, miolo (linear)", Vector) = (0.006, 0.006, 0.009, 0)
        _SangueBorda("Mancha sem filtro, borda (linear)", Vector) = (0.270, 0.010, 0.008, 0)
        _SangueMiolo("Mancha sem filtro, miolo (linear)", Vector) = (0.075, 0.002, 0.002, 0)
        _Molhado("Brilho molhado do sangue", Range(0, 2)) = 0.55
        _Mancha("Mancha", Range(0, 1)) = 0
        _ManchaFiltro("Mancha vista com o filtro", Range(0, 1)) = 0
        _ManchaCanal("Qual dos quatro desenhos da máscara", Vector) = (1, 0, 0, 0)
        _Rosto("Lampejo de rosto (só a cabeça sai da sombra)", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Faces("Faces escondidas (Back = pano com avesso proprio)", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Faces] // padrão Off: a borda desfiada deixa ver o avesso, que também é preto

        // O aviso de golpe é um contorno por fora do corpo: acende forte sem cobrir o rosto, a roupa nem o preto da sombra.
        Pass
        {
            Name "Aviso"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Pessoa.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float3 repouso : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 repouso : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.repouso = input.repouso;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 olhar = GetWorldSpaceNormalizeViewDir(positionWS);
                // Um pouco atrás do corpo, para não riscar por dentro (braço sobre o peito).
                o.positionCS = TransformWorldToHClip(positionWS - olhar * 0.10);
                float2 lado = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(input.normalOS)).xy * _ScreenParams.xy;
                float pontos = _Contorno * _ScreenParams.y / 1080.0 * saturate(_Aviso * 1.5);
                o.positionCS.xy += lado / max(length(lado), 1e-4) * pontos * 2.0 / _ScreenParams.xy * o.positionCS.w;
                if (_Aviso <= 0.001h) o.positionCS = float4(2, 2, 2, 1); // sem aviso, nada a desenhar
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                PessoaSumir(i.repouso);
                return half4(_CorAviso.rgb * (0.25h + 0.75h * _Aviso * _Aviso), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Pessoa"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Pessoa.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float3 repouso : TEXCOORD2; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float3 repouso : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.repouso = i.repouso;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            // Luz macia (meia volta), como pintura: o lado escuro nunca zera.
            half3 Macia(Light l, half3 n)
            {
                half d = saturate(dot(n, l.direction) * 0.6h + 0.4h);
                return l.color * (d * d * l.distanceAttenuation * l.shadowAttenuation);
            }

            half Olho(float3 repouso, float3 centro, float raio)
            {
                return repouso.z > 0.02 ? 1.0h - smoothstep(raio * 0.55, raio, distance(repouso.xy, centro.xy)) : 0.0h;
            }

            // A mancha do protagonista: um número (_Mancha) revela a máscara. O filtro só muda como ela é vista: névoa preta que se mexe na
            // borda ou sangue parado e molhado, no mesmo lugar; a troca se abre nas mesmas manchas da sombra dos inimigos.
            half3 Manchar(half3 limpa, Varyings i, float manchas, out half molhado)
            {
                half mascara = dot(SAMPLE_TEXTURE2D(_ManchaMapa, sampler_ManchaMapa, i.uv), _ManchaCanal);
                half nevoa = smoothstep(-0.05, 0.05, _ManchaFiltro * 1.2 - 0.1 - _LR_Falha * 0.22 * _ManchaFiltro - manchas);
                float onda = PessoaRuido(i.repouso * float3(17, 12, 17) - float3(0, _Time.y * 0.35, 0)) - 0.5;
                half passou = _Mancha - mascara + onda * 0.16 * nevoa * saturate(_Mancha * 5.0h);
                half suja = mascara < 0.998h ? smoothstep(0.0h, 0.46h, passou) * 0.96h : 0.0h;
                half fundo = saturate(passou / 0.70h);
                half3 mancha = lerp(lerp(_SangueBorda.rgb, _SangueMiolo.rgb, fundo), lerp(_NevoaBorda.rgb, _NevoaMiolo.rgb, fundo), nevoa);
                molhado = suja * (1.0h - nevoa);
                return lerp(limpa, mancha, suja);
            }

            half4 Frag(Varyings i, bool frente : SV_IsFrontFace) : SV_Target
            {
                PessoaSumir(i.repouso);
                float3 n = normalize(i.normalWS) * (frente ? 1.0 : -1.0);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half ndv = saturate(abs(dot(n, v)));
                half fresnel = 1.0h - ndv;

                // Onde a sombra ainda cobre. A falha do filtro abre manchas por instantes: o humano por trás.
                float manchas = PessoaManchas(i.repouso);
                float limite = _Filtro * 1.12 - 0.06 - _LR_Falha * 0.22 * _Filtro;
                // Do queixo para cima (o olho em repouso dá a altura), com a beira desfiada pelo mesmo ruído da sombra.
                limite -= _Rosto * 1.3 * smoothstep(-0.15, -0.09, i.repouso.y - _OlhoE.y);
                half sombra = manchas < limite ? 1.0h : 0.0h;
                half meio = saturate(min(_Filtro, 1.0h - _Filtro) * 12.0h + _LR_Falha * 1.5h * _Filtro);
                half brasa = (1.0h - smoothstep(0.0h, 0.075h, abs(manchas - limite))) * meio;

                half3 cor;
                if (sombra > 0.5h)
                {
                    // Borda que se desfia: rói o contorno com um ruído que sobe.
                    float fio = PessoaRuido(i.positionWS * float3(26, 11, 26) - float3(0, _Time.y * 1.6, 0) + _Semente);
                    clip(ndv - _Desfiar * smoothstep(0.42, 0.95, fio));

                    half cima = smoothstep(0.15h, 0.85h, n.y);
                    half3 fioDeLuz = lerp(_FioDeLuz.rgb, _LR_ContornoQuente.rgb * 0.5h, saturate(_LR_Falha * 1.5h));
                    // Pano grande e liso (o avental) visto de raspão acenderia inteiro: ali o fio fica só na dobra e na beira.
                    half curva = smoothstep(3.0, 11.0, length(fwidth(n)) / max(1e-5, length(fwidth(i.positionWS))));
                    cor = _CorSombra.rgb + fioDeLuz * (lerp(1.0h, curva, _SoCurva) * cima * fresnel * fresnel * fresnel * fresnel * (0.55h + 0.45h * fio));
                    if (frente && _RaioOlho > 0.0h)
                    {
                        // De longe o olho não pode ficar menor que um ponto da tela.
                        float ponto = length(float2(ddx(i.repouso.x), ddy(i.repouso.x)) ) + length(float2(ddx(i.repouso.y), ddy(i.repouso.y)));
                        float raio = clamp(ponto * 0.75, _RaioOlho, 0.021);
                        half olho = max(Olho(i.repouso, _OlhoE.xyz, raio), Olho(i.repouso, _OlhoD.xyz, raio));
                        cor += _CorOlhos.rgb * (olho * _Olhos);
                    }
                    cor += _CorAviso.rgb * (_Aviso * _Aviso * 0.22h * fresnel * fresnel * fresnel);
                }
                else
                {
                    half3 pintura = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                    half molhado = 0.0h;
                    if (_Mancha > 0.0h) pintura = Manchar(pintura, i, manchas, molhado);
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalWS = n;
                    inputData.viewDirectionWS = v;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    half3 luz = SampleSH(n) + _LuzPropria.rgb * (0.62h + 0.38h * n.y);
                    luz += Macia(GetMainLight(TransformWorldToShadowCoord(i.positionWS)), n);
                    #if defined(_ADDITIONAL_LIGHTS)
                    uint quantas = GetAdditionalLightsCount();
                    #if USE_CLUSTER_LIGHT_LOOP
                    for (uint extra = 0; extra < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); extra++)
                        luz += Macia(GetAdditionalLight(extra, i.positionWS, half4(1, 1, 1, 1)), n);
                    #endif
                    LIGHT_LOOP_BEGIN(quantas)
                        luz += Macia(GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)), n);
                    LIGHT_LOOP_END
                    #endif
                    // Luz forte de perto (placa do aviso, brasa) não pode lavar a pintura.
                    half forte = max(luz.r, max(luz.g, luz.b));
                    luz *= forte > 1.3h ? (1.3h + (forte - 1.3h) * 0.25h) / forte : 1.0h;
                    half metal = pow(saturate(dot(n, normalize(v + float3(0, 1.2, 0)))), 22.0h) * _Brilho;
                    cor = pintura * luz + pintura * metal + pintura * fresnel * fresnel * saturate(n.y) * 0.25h;
                    if (molhado > 0.0h) // sangue fresco: um reflexo claro e estreito, da mesma luz de cima
                        cor += luz * (pow(saturate(dot(n, normalize(v + float3(0, 1.2, 0)))), 36.0h) * molhado * _Molhado);
                    cor += _FioPessoa.rgb * (fresnel * fresnel * fresnel * saturate(0.6h + 0.4h * n.y)); // recorta do chão escuro
                    cor += _CorAviso.rgb * (_Aviso * _Aviso * 0.22h * fresnel * fresnel * fresnel);
                }
                cor += _CorBrasa.rgb * brasa;
                cor = lerp(cor, _Flash.rgb, _Flash.a * 0.85h);
                return half4(MixFog(cor, i.fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Pessoa.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float3 repouso : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 repouso : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirection = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirection = _LightDirection;
            #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirection)));
                o.repouso = input.repouso;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { PessoaSumir(i.repouso); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Pessoa.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 repouso : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 repouso : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.repouso = input.repouso;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { PessoaSumir(i.repouso); return 0; }
            ENDHLSL
        }
    }
}
