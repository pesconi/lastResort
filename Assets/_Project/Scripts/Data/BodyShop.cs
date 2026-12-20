using System.Collections.Generic;
using System.Text;
using LastResort.Core;

namespace LastResort.Data
{
    public enum BuyResult { Bought, NoCurrency, MaxLevel, Unknown }

    /// <summary>
    /// Regras puras da compra das melhorias do corpo sobre o <see cref="BodyProgress"/> do save: ganho da moeda, preço do
    /// próximo nível, compra e os modificadores que valem no começo da tentativa. Sem estado; testável em EditMode.
    /// </summary>
    public static class BodyShop
    {
        public static int Level(BodyProgress body, string id)
        {
            if (body == null || body.purchases == null) return 0;
            foreach (var p in body.purchases)
                if (p != null && p.id == id) return p.level;
            return 0;
        }

        /// <summary>Preço do próximo nível; -1 se já está no máximo.</summary>
        public static int NextCost(BodyUpgradeData upgrade, BodyProgress body)
        {
            int level = Level(body, upgrade.id);
            return level >= upgrade.MaxLevel ? -1 : System.Math.Max(0, upgrade.costs[level]);
        }

        public static void Earn(BodyProgress body, int amount)
        {
            if (body != null && amount > 0) body.currency = (int)System.Math.Min((long)body.currency + amount, 999999);
        }

        /// <summary>Compra o próximo nível. Sem moeda suficiente, no nível máximo ou com id desconhecido, nada muda.</summary>
        public static BuyResult TryBuy(BodyCatalog catalog, BodyProgress body, string id)
        {
            var upgrade = catalog != null ? catalog.Find(id) : null;
            if (upgrade == null || body == null) return BuyResult.Unknown;
            int cost = NextCost(upgrade, body);
            if (cost < 0) return BuyResult.MaxLevel;
            if (body.currency < cost) return BuyResult.NoCurrency;
            body.currency -= cost;
            body.purchases ??= new List<BodyPurchase>();
            var entry = body.purchases.Find(p => p != null && p.id == id);
            if (entry == null) body.purchases.Add(new BodyPurchase { id = id, level = 1 });
            else entry.level++;
            return BuyResult.Bought;
        }

        /// <summary>Modificadores de tudo o que foi comprado, na ordem do catálogo (cada nível aplica de novo).</summary>
        public static List<UpgradeModifier> Modifiers(BodyCatalog catalog, BodyProgress body, string extraId = null)
        {
            var list = new List<UpgradeModifier>();
            if (catalog == null || catalog.upgrades == null) return list;
            foreach (var upgrade in catalog.upgrades)
            {
                if (upgrade == null || upgrade.modifiersPerLevel == null) continue;
                int level = Level(body, upgrade.id) + (upgrade.id == extraId ? 1 : 0);
                level = System.Math.Min(level, upgrade.MaxLevel);
                for (int i = 0; i < level; i++) list.AddRange(upgrade.modifiersPerLevel);
            }
            return list;
        }

        /// <summary>As linhas "antes → depois" de comprar o próximo nível, sobre os números reais do jogador.</summary>
        public static List<UpgradeLine> Describe(PlayerTuning raw, BodyCatalog catalog, BodyProgress body, BodyUpgradeData upgrade)
        {
            var lines = new List<UpgradeLine>();
            if (raw == null || upgrade == null || upgrade.modifiersPerLevel == null) return lines;
            if (Level(body, upgrade.id) >= upgrade.MaxLevel) return lines;
            var before = UpgradeMath.ApplyModifiers(raw, Modifiers(catalog, body));
            var after = UpgradeMath.ApplyModifiers(raw, Modifiers(catalog, body, upgrade.id));
            try
            {
                var seen = new HashSet<UpgradeStat>();
                foreach (var m in upgrade.modifiersPerLevel)
                {
                    if (!seen.Add(m.stat)) continue;
                    float b = UpgradeInfo.Value(before, m.stat), a = UpgradeInfo.Value(after, m.stat);
                    lines.Add(new UpgradeLine(m.stat, UpgradeInfo.Label(m.stat), UpgradeInfo.Format(m.stat, b), UpgradeInfo.Format(m.stat, a),
                        UpgradeInfo.IsBetter(m.stat, b, a), b, a));
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(before);
                UnityEngine.Object.DestroyImmediate(after);
            }
            return lines;
        }

        /// <summary>Texto curto das compras para a medição, ex.: "casco:2;reflexo:1" (vazio se nada foi comprado).</summary>
        public static string Snapshot(BodyProgress body)
        {
            var sb = new StringBuilder();
            if (body?.purchases != null)
                foreach (var p in body.purchases)
                {
                    if (p == null || p.level < 1) continue;
                    if (sb.Length > 0) sb.Append(';');
                    sb.Append(p.id).Append(':').Append(p.level);
                }
            return sb.ToString();
        }
    }
}
