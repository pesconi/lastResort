using UnityEngine;

namespace LastResort.Data
{
    /// <summary>O que cada fusão faz (fatia 4.3d). Cada fusão é uma melhoria com <see cref="UpgradeData.isFusion"/> e um destes efeitos.</summary>
    public enum FusionEffect { None, Corrida, Ariete, Armadura, LaminaFantasma, Eco, Ceifa, Combo, Revide }

    /// <summary>
    /// Números das 8 fusões (asset <c>Dados/AjustesFusoes</c>); nada disto está no código. O texto da carta e da HUD é escrito
    /// a partir destes valores (<see cref="FusionInfo"/>), então muda junto com o asset.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes das fusões", fileName = "AjustesFusoes")]
    public sealed class FusionTuning : ScriptableObject
    {
        [Header("Corrida: depois de esquivar, o próximo golpe causa mais dano")]
        [Tooltip("0,5 = +50% de dano.")] public float corridaBonus = 0.5f;
        [Tooltip("Quantos segundos depois de esquivar o bônus espera o golpe.")] [Min(0.1f)] public float corridaWindow = 2.5f;

        [Header("Aríete: inimigo empurrado contra a parede leva dano")]
        [Min(0)] public int arieteDamage = 30;
        [Tooltip("Velocidade mínima (m/s) do inimigo na hora da batida para ela contar.")] [Min(0f)] public float arieteMinSpeed = 2.5f;

        [Header("Armadura: depois de levar golpe, recupera vida")]
        [Min(0)] public int armaduraHeal = 6;

        [Header("Lâmina fantasma: a esquiva corta quem ela atravessa")]
        [Min(0)] public int fantasmaDamage = 14;
        [Min(0.1f)] public float fantasmaRadius = 1.1f;

        [Header("Eco: o golpe corta de novo ao fim")]
        [Range(0.1f, 1.5f)] public float ecoFraction = 0.6f;
        [Tooltip("Segundos depois do impacto em que o segundo corte sai.")] [Min(0f)] public float ecoDelay = 0.1f;

        [Header("Ceifa: acertar vários inimigos de uma vez recarrega a esquiva")]
        [Min(2)] public int ceifaMinHits = 2;

        [Header("Combo: acertar encurta a recuperação do golpe")]
        [Tooltip("Fração da recuperação que sobra (0,35 = só 35% do tempo).")] [Range(0.05f, 1f)] public float comboRecoveryKept = 0.35f;

        [Header("Revide: ao levar um golpe, uma onda fere e empurra quem está em volta")]
        [Min(0)] public int revideDamage = 10;
        [Min(0.5f)] public float revideRadius = 3.2f;
        [Min(0f)] public float revideKnockback = 10f;

        static FusionTuning fallback;
        /// <summary>Números de reserva (os mesmos do asset), para testes e para cena sem o asset.</summary>
        public static FusionTuning Default => fallback != null ? fallback : (fallback = CreateInstance<FusionTuning>());
    }
}
