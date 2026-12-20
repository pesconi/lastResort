using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Todas as melhorias que podem aparecer na escolha de 1 entre 3 (teto do plano: 20).</summary>
    [CreateAssetMenu(menuName = "LastResort/Catálogo de melhorias", fileName = "CatalogoMelhorias")]
    public sealed class UpgradeCatalog : ScriptableObject
    {
        public UpgradeData[] upgrades = new UpgradeData[0];
        [Tooltip("Quantas opções a tela de escolha mostra.")]
        [Min(1)] public int offerCount = 3;
        [Tooltip("Regras de nível, qualidade, pacto e dilema (Dados/AjustesMelhorias). Vazio = números padrão.")]
        public UpgradeRules rules;
        [Tooltip("As fusões (4.3d): fora da lista comum; a oferta as traz quando as duas melhorias que elas pedem foram pegas.")]
        public UpgradeData[] fusions = new UpgradeData[0];

        UpgradeRules fallback;
        public UpgradeRules RulesOrDefault => rules != null ? rules : (fallback != null ? fallback : (fallback = UpgradeRules.CreateDefault()));
    }
}
