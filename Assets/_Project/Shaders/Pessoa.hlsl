// Peças comuns dos passes de LastResort/Pessoa. A posição de repouso (metros, raiz do modelo, frente +Z) vem em TEXCOORD2,
// gravada na importação (Editor/ArteImporter): o ruído e os olhos ficam presos ao corpo, não à pose.
#ifndef LASTRESORT_PESSOA
#define LASTRESORT_PESSOA

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_ManchaMapa); SAMPLER(sampler_ManchaMapa);

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor;
    half4 _LuzPropria;
    half4 _FioDeLuz;
    half4 _CorSombra;
    half4 _CorBrasa;
    half4 _CorOlhos;
    half4 _CorAviso;
    float4 _OlhoE;
    float4 _OlhoD;
    half _Contorno;
    half _Brilho;
    half _RaioOlho;
    half4 _FioPessoa;
    half _Desfiar;
    half _SoCurva;
    half _Filtro;
    half _Sumir;
    half _Olhos;
    half _Semente;
    half _Aviso;
    half4 _Flash;
    half4 _NevoaBorda;
    half4 _NevoaMiolo;
    half4 _SangueBorda;
    half4 _SangueMiolo;
    half _Molhado;
    half _Mancha;
    half _ManchaFiltro;
    half4 _ManchaCanal;
    half _Rosto;
CBUFFER_END

// Globais escritos por LastResort.Style.FilterGlitch.
half _LR_Falha;
half4 _LR_ContornoQuente;

float PessoaHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float PessoaRuido(float3 x)
{
    float3 i = floor(x), f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(PessoaHash(i), PessoaHash(i + float3(1, 0, 0)), f.x), lerp(PessoaHash(i + float3(0, 1, 0)), PessoaHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(PessoaHash(i + float3(0, 0, 1)), PessoaHash(i + float3(1, 0, 1)), f.x), lerp(PessoaHash(i + float3(0, 1, 1)), PessoaHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// 0 a 1 bem espalhado: manchas grandes roídas por manchas pequenas.
float PessoaManchas(float3 repouso)
{
    float3 p = repouso + _Semente;
    float n = PessoaRuido(p * 7.0) * 0.6 + PessoaRuido(p * 19.0) * 0.28 + PessoaRuido(p * 47.0) * 0.12;
    return saturate((n - 0.18) / 0.64);
}

// O corpo que se desfaz depois de um tempo no chão.
void PessoaSumir(float3 repouso)
{
    if (_Sumir > 0.0h) clip(PessoaManchas(repouso) - _Sumir * 1.02 + 0.01);
}
#endif
