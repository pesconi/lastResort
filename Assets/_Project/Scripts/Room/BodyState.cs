using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// A moeda e as melhorias do corpo em jogo (fatia 4.1b): liga o <see cref="BodyShop"/> ao progresso salvo
    /// (<c>StoryState.Progress.Data.body</c>), ao catálogo de <c>Resources</c> e à medição da tentativa. A moeda entra no saldo
    /// na hora em que é ganha e as compras são gravadas no mesmo instante: morrer não perde nada disso.
    /// </summary>
    public static class BodyState
    {
        static BodyCatalog catalogOverride, loaded;

        /// <summary>O catálogo em uso (testes e fumaças podem trocá-lo por <see cref="UseCatalog"/>).</summary>
        public static BodyCatalog Catalog
        {
            get
            {
                if (catalogOverride != null) return catalogOverride;
                if (loaded == null) loaded = Resources.Load<BodyCatalog>(BodyCatalog.ResourceName);
                return loaded;
            }
        }

        public static void UseCatalog(BodyCatalog catalog) => catalogOverride = catalog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            catalogOverride = null;
            loaded = null;
        }

        public static BodyProgress Data => StoryState.Progress.Data.body;
        public static int Currency => Data.currency;
        public static string CurrencyName => Catalog != null ? Catalog.currencyName : "Fragmentos";

        /// <summary>Uma sala do setor foi limpa: rende moeda.</summary>
        public static void RoomCleared() => Earn(Catalog != null ? Catalog.perRoomCleared : 0);

        /// <summary>O chefão caiu: rende mais moeda (a sala dele não soma o prêmio de sala comum).</summary>
        public static void BossDefeated() => Earn(Catalog != null ? Catalog.perBossDefeated : 0);

        static void Earn(int amount)
        {
            if (amount <= 0) return;
            BodyShop.Earn(Data, amount);
            AttemptLog.CurrencyEarned(amount);
            StoryState.Progress.NotifyChanged();
        }

        public static BuyResult Buy(string id)
        {
            var result = BodyShop.TryBuy(Catalog, Data, id);
            if (result == BuyResult.Bought) StoryState.Progress.NotifyChanged();
            return result;
        }

        public static int Level(BodyUpgradeData upgrade) => BodyShop.Level(Data, upgrade.id);
        public static List<UpgradeModifier> Modifiers() => BodyShop.Modifiers(Catalog, Data);
    }
}
