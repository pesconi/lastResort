using UnityEngine;

namespace LastResort.Data
{
    /// <summary>As melhorias do corpo e a economia da moeda (quanto se ganha). Fica em Resources para a cápsula achar sem ligação de cena.</summary>
    [CreateAssetMenu(menuName = "LastResort/Catálogo do corpo", fileName = "CatalogoCorpo")]
    public sealed class BodyCatalog : ScriptableObject
    {
        public const string ResourceName = "CatalogoCorpo";

        [Tooltip("Nome provisório da moeda.")]
        public string currencyName = "Fragmentos";
        [Min(0)] public int perRoomCleared = 5;
        [Min(0)] public int perBossDefeated = 20;
        public BodyUpgradeData[] upgrades = new BodyUpgradeData[0];

        public BodyUpgradeData Find(string id)
        {
            if (upgrades == null || string.IsNullOrEmpty(id)) return null;
            foreach (var upgrade in upgrades)
                if (upgrade != null && upgrade.id == id) return upgrade;
            return null;
        }
    }
}
