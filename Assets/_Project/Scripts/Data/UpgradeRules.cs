using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Regras de sorteio das melhorias (fatia 4.3c): nível máximo, qualidade, pactos e dilema. Todos os números ficam
    /// no asset <c>Dados/AjustesMelhorias</c>; nada disto está no código. O piso de vida máxima é
    /// <see cref="PlayerTuning.upgradeHealthFloor"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Regras das melhorias", fileName = "AjustesMelhorias")]
    public sealed class UpgradeRules : ScriptableObject
    {
        [Header("Nível")]
        [Tooltip("Quantas vezes a mesma melhoria pode ser pega (cada vez sobe um nível).")]
        [Range(1, 3)] public int maxLevel = 3;

        [Header("Qualidade da carta (pactos são sempre comuns)")]
        [Range(0f, 1f)] public float rareChance = 0.15f;
        [Range(0f, 1f)] public float weakChance = 0.15f;
        [Tooltip("Efeito da carta rara (1,5 = +50%).")] public float rareStrength = 1.5f;
        [Tooltip("Efeito da carta fraca (0,7 = −30%).")] public float weakStrength = 0.7f;

        [Header("Pactos")]
        [Tooltip("Chance de uma oferta comum trazer um pacto (cerca de 1 em 3).")]
        [Range(0f, 1f)] public float pactChance = 0.33f;
        [Tooltip("No máximo quantos pactos numa oferta comum.")]
        [Min(0)] public int maxPactsInCommonOffer = 1;

        [Header("Dilema (as 3 cartas são pactos)")]
        [Tooltip("Chance de uma sala trazer o dilema (cerca de 1 em 6).")]
        [Range(0f, 1f)] public float dilemmaChance = 0.1667f;
        [Tooltip("Nunca dois dilemas seguidos.")] public bool noBackToBackDilemma = true;
        [Tooltip("O dilema só pode acontecer a partir desta oferta da tentativa (a 1ª é sempre comum).")]
        [Min(1)] public int dilemmaFromOffer = 2;

        [Header("Fusões (4.3d)")]
        [Tooltip("A fusão liberada vem garantida na oferta seguinte; se não for pega, volta nas próximas com esta chance.")]
        [Range(0f, 1f)] public float fusionReofferChance = 0.5f;

        public float StrengthOf(UpgradeQuality quality) =>
            quality == UpgradeQuality.Rare ? rareStrength : quality == UpgradeQuality.Weak ? weakStrength : 1f;

        /// <summary>Regras de reserva (os mesmos números do asset), para testes e para cena sem o asset.</summary>
        public static UpgradeRules CreateDefault()
        {
            var rules = CreateInstance<UpgradeRules>();
            rules.name = "AjustesMelhorias (padrão)";
            return rules;
        }
    }
}
