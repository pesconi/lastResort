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
    }
}
