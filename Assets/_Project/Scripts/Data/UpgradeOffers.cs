using System.Collections.Generic;

namespace LastResort.Data
{
    /// <summary>As cartas de uma oferta e se foi um dilema (todas pactos).</summary>
    public sealed class UpgradeOffer
    {
        public readonly List<UpgradePick> cards = new List<UpgradePick>();
        public bool dilemma;
        /// <summary>A fusão que entrou na oferta (4.3d), ou nula.</summary>
        public UpgradeData fusion;
    }

    /// <summary>
    /// Sorteio da oferta de melhorias (fatia 4.3c). Lógica pura, sempre com a semente de quem chama, para os testes repetirem.
    /// Regras (todas em <see cref="UpgradeRules"/>): a melhoria já pega pode voltar até o nível máximo; cada carta comum
    /// sorteia a qualidade; uma oferta comum traz no máximo <see cref="UpgradeRules.maxPactsInCommonOffer"/> pacto, com a
    /// chance <see cref="UpgradeRules.pactChance"/>; e uma sala em cerca de 1 em 6 vira dilema (todas pactos), nunca duas
    /// seguidas. Pacto que levaria a vida máxima abaixo do piso não é oferecido.
    /// </summary>
    public static class UpgradeOffers
    {
        /// <param name="offerNumber">Qual oferta da tentativa é esta (1, 2, ...).</param>
        /// <param name="lastWasDilemma">A oferta anterior da tentativa foi dilema.</param>
        public static UpgradeOffer Plan(IReadOnlyList<UpgradeData> catalog, IReadOnlyList<UpgradePick> taken, PlayerTuning baseTuning,
            UpgradeRules rules, int count, int offerNumber, bool lastWasDilemma, System.Random random)
            => Plan(catalog, null, null, taken, baseTuning, rules, count, offerNumber, lastWasDilemma, random);

        /// <summary>
        /// Com fusões (4.3d): a fusão liberada (as duas melhorias pegas) e ainda não oferecida entra garantida; a que já foi
        /// oferecida e não foi pega volta com <see cref="UpgradeRules.fusionReofferChance"/>. No máximo uma fusão por oferta,
        /// no lugar de uma carta (as outras ficam para as ofertas seguintes), e uma oferta com fusão nunca é dilema.
        /// </summary>
        public static UpgradeOffer Plan(IReadOnlyList<UpgradeData> catalog, IReadOnlyList<UpgradeData> fusions, IReadOnlyCollection<UpgradeData> offeredFusions,
            IReadOnlyList<UpgradePick> taken, PlayerTuning baseTuning, UpgradeRules rules, int count, int offerNumber, bool lastWasDilemma, System.Random random)
        {
            rules = rules != null ? rules : UpgradeRules.CreateDefault();
            UpgradeData fusion = null;
            foreach (var pending in FusionInfo.Pending(fusions, taken))
            {
                bool seen = offeredFusions != null && System.Linq.Enumerable.Contains(offeredFusions, pending);
                if (!seen) { fusion = pending; break; }
            }
            if (fusion == null)
                foreach (var pending in FusionInfo.Pending(fusions, taken))
                    if (random.NextDouble() < rules.fusionReofferChance) { fusion = pending; break; }

            if (fusion == null || count < 2) return PlanCommon(catalog, taken, baseTuning, rules, count, offerNumber, lastWasDilemma, random, true);
            var offer = PlanCommon(catalog, taken, baseTuning, rules, count - 1, offerNumber, lastWasDilemma, random, false);
            offer.fusion = fusion;
            offer.cards.Insert(random.Next(offer.cards.Count + 1), new UpgradePick(fusion, 1));
            return offer;
        }

        static UpgradeOffer PlanCommon(IReadOnlyList<UpgradeData> catalog, IReadOnlyList<UpgradePick> taken, PlayerTuning baseTuning,
            UpgradeRules rules, int count, int offerNumber, bool lastWasDilemma, System.Random random, bool allowDilemma)
        {
            var offer = new UpgradeOffer();
            if (catalog == null || count <= 0) return offer;

            var commons = new List<UpgradeData>();
            var pacts = new List<UpgradeData>();
            foreach (var u in catalog)
            {
                if (u == null || commons.Contains(u) || pacts.Contains(u)) continue;
                int level = LevelOf(taken, u);
                if (u.isPact)
                {
                    if (level == 0 && (baseTuning == null || UpgradeMath.PactFits(baseTuning, taken, new UpgradePick(u, 1)))) pacts.Add(u);
                }
                else if (level < u.MaxLevel(rules.maxLevel) && (baseTuning == null || Changes(baseTuning, taken, new UpgradePick(u, level + 1)))) commons.Add(u);
            }

            bool dilemma = allowDilemma && pacts.Count >= count && offerNumber >= rules.dilemmaFromOffer
                           && !(rules.noBackToBackDilemma && lastWasDilemma)
                           && random.NextDouble() < rules.dilemmaChance;
            if (dilemma)
            {
                offer.dilemma = true;
                while (offer.cards.Count < count) offer.cards.Add(new UpgradePick(Take(pacts, random), 1));
                return offer;
            }

            int pactCards = 0;
            if (pacts.Count > 0 && rules.maxPactsInCommonOffer > 0 && random.NextDouble() < rules.pactChance) pactCards = 1;
            pactCards = System.Math.Min(pactCards, rules.maxPactsInCommonOffer);

            var cards = new List<UpgradePick>();
            for (int i = 0; i < pactCards; i++) cards.Add(new UpgradePick(Take(pacts, random), 1));
            while (cards.Count < count && commons.Count > 0)
            {
                var data = Take(commons, random);
                var quality = RollQuality(rules, random);
                cards.Add(new UpgradePick(data, LevelOf(taken, data) + 1, quality, rules.StrengthOf(quality)));
            }

            // A posição do pacto também é sorteada (senão ele sempre seria a primeira carta).
            while (cards.Count > 0) offer.cards.Add(cards.Count == 1 ? Pop(cards, 0) : Pop(cards, random.Next(cards.Count)));
            return offer;
        }

        /// <summary>A carta muda algum número que o jogador vê (um degrau já no limite da conta não vale uma carta).</summary>
        static bool Changes(PlayerTuning baseTuning, IReadOnlyList<UpgradePick> taken, UpgradePick pick)
        {
            foreach (var line in UpgradeInfo.Describe(baseTuning, taken, pick))
                if (line.before != line.after) return true;
            return false;
        }

        public static UpgradeQuality RollQuality(UpgradeRules rules, System.Random random)
        {
            double r = random.NextDouble();
            if (r < rules.rareChance) return UpgradeQuality.Rare;
            if (r < rules.rareChance + rules.weakChance) return UpgradeQuality.Weak;
            return UpgradeQuality.Common;
        }

        public static int LevelOf(IReadOnlyList<UpgradePick> taken, UpgradeData data)
        {
            int level = 0;
            if (taken != null)
                foreach (var p in taken) if (p.data == data && p.level > level) level = p.level;
            return level;
        }

        static UpgradeData Take(List<UpgradeData> pool, System.Random random)
        {
            int at = random.Next(pool.Count);
            var item = pool[at];
            pool.RemoveAt(at);
            return item;
        }

        static UpgradePick Pop(List<UpgradePick> list, int at)
        {
            var item = list[at];
            list.RemoveAt(at);
            return item;
        }
    }
}
