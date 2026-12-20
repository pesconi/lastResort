using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Hud;
using LastResort.Room;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Melhorias com nível, qualidade, pactos e dilema (fatia 4.3c): sorteio com semente, teto, piso de vida, texto e medição.</summary>
    public sealed class UpgradeLevelsTests
    {
        readonly List<Object> created = new List<Object>();
        List<UpgradeData> all;
        PlayerTuning baseTuning;
        UpgradeRules rules;

        [SetUp]
        public void Setup()
        {
            all = UpgradeCatalogDefaults.Build();
            created.AddRange(all);
            baseTuning = AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_Project/Dados/AjustesJogador.asset");
            rules = UpgradeRules.CreateDefault();
            created.Add(rules);
            RunState.ResetForTests();
        }

        [TearDown]
        public void Clean()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
            RunState.ResetForTests();
        }

        UpgradeData Get(string file) => all.First(u => u.name == file);

        PlayerTuning Apply(params UpgradePick[] picks)
        {
            var t = UpgradeMath.ApplyPicks(baseTuning, picks);
            created.Add(t);
            return t;
        }

        static UpgradeOffer Plan(UpgradeRules r, List<UpgradeData> catalog, IReadOnlyList<UpgradePick> taken, PlayerTuning tuning, int number, bool lastDilemma, int seed) =>
            UpgradeOffers.Plan(catalog, taken, tuning, r, 3, number, lastDilemma, new System.Random(seed));

        // ---------------------------------------------------------------- catálogo e níveis

        [Test]
        public void CatalogHas17CommonsWith3LevelsAnd10Pacts()
        {
            Assert.AreEqual(27, all.Count);
            Assert.AreEqual(10, all.Count(u => u.isPact), "cerca de 10 pactos");
            foreach (var u in all.Where(u => !u.isPact))
            {
                Assert.AreEqual(2, u.extraLevels.Length, u.name);
                Assert.AreEqual(3, u.MaxLevel(3), u.name);
            }
            foreach (var u in all.Where(u => u.isPact)) Assert.AreEqual(1, u.MaxLevel(3), u.name + ": pacto não tem nível");
        }

        [Test]
        public void RealAssetsCarryTheLevelTablesAndRules()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>("Assets/_Project/Dados/CatalogoMelhorias.asset");
            Assert.IsNotNull(catalog);
            Assert.IsNotNull(catalog.rules, "as regras ficam em Dados/AjustesMelhorias");
            Assert.AreEqual(27, catalog.upgrades.Length);
            Assert.AreEqual(10, catalog.upgrades.Count(u => u.isPact));
            foreach (var u in catalog.upgrades.Where(u => !u.isPact)) Assert.AreEqual(2, u.extraLevels.Length, u.name);
            foreach (var u in catalog.upgrades) Assert.IsNotNull(UpgradeIcons.For(u), u.name);
        }

        [Test]
        public void LevelOneKeepsTodaysNumbers()
        {
            foreach (var u in all)
            {
                var viaPick = Apply(new UpgradePick(u, 1));
                var viaList = UpgradeMath.Apply(baseTuning, new[] { u });
                created.Add(viaList);
                Assert.AreEqual(JsonUtility.ToJson(viaList), JsonUtility.ToJson(viaPick), u.name);
            }
            // Os valores do nível 1 são os de antes da 4.3c.
            Assert.AreEqual(1.2f, Get("LaminaAfiada").modifiers[0].value);
            Assert.AreEqual(25f, Get("CascoReforcado").modifiers[0].value);
            Assert.AreEqual(1.45f, Get("FuriaDeVidro").modifiers[0].value);
        }

        [Test]
        public void EachLevelAddsOnTopOfThePreviousOne()
        {
            var blade = Get("LaminaAfiada");
            int d1 = Apply(new UpgradePick(blade, 1)).attack.damage;
            int d2 = Apply(new UpgradePick(blade, 1), new UpgradePick(blade, 2)).attack.damage;
            int d3 = Apply(new UpgradePick(blade, 1), new UpgradePick(blade, 2), new UpgradePick(blade, 3)).attack.damage;
            Assert.Greater(d1, baseTuning.attack.damage);
            Assert.Greater(d2, d1);
            Assert.Greater(d3, d2);
            Assert.Less(d3 - d2, d2 - d1 + 1, "o terceiro degrau não é maior que o segundo");
        }

        [Test]
        public void SelectionTracksLevelAndFeedsTheMath()
        {
            var blade = Get("LaminaAfiada");
            RunState.NewRun(new SectorPlan(1, 5), 3);
            RunState.AddUpgrade(blade);
            RunState.AddUpgrade(blade);
            RunState.AddUpgrade(blade);
            Assert.AreEqual(3, RunState.Upgrades.LevelOf(blade));
            Assert.AreEqual(3, RunState.Upgrades.Count);
            var viaSelection = UpgradeMath.Apply(baseTuning, RunState.Upgrades);
            created.Add(viaSelection);
            Assert.AreEqual(Apply(new UpgradePick(blade, 1), new UpgradePick(blade, 2), new UpgradePick(blade, 3)).attack.damage, viaSelection.attack.damage,
                "a lista de melhorias passada ao jogador usa os níveis, não o nível 1 três vezes");
        }

        [Test]
        public void NewRunAndReprintClearLevelsAndOfferState()
        {
            RunState.NewRun(new SectorPlan(1, 5), 3);
            RunState.AddUpgrade(Get("Calo"));
            RunState.NoteOffer(true);
            Assert.AreEqual(1, RunState.OffersOpened);
            Assert.IsTrue(RunState.LastOfferWasDilemma);
            RunState.Reprint();
            Assert.AreEqual(0, RunState.Upgrades.Count);
            Assert.AreEqual(0, RunState.OffersOpened);
            Assert.IsFalse(RunState.LastOfferWasDilemma);
        }

        // ---------------------------------------------------------------- teto

        [Test]
        public void AUpgradeAtLevelThreeIsNeverOfferedAgain()
        {
            var blade = Get("LaminaAfiada");
            var taken = new[] { new UpgradePick(blade, 1), new UpgradePick(blade, 2), new UpgradePick(blade, 3) };
            for (int seed = 0; seed < 300; seed++)
                foreach (var card in Plan(rules, all, taken, baseTuning, 5, false, seed).cards)
                    Assert.AreNotSame(blade, card.data, "seed " + seed);
        }

        [Test]
        public void ATakenUpgradeComesBackOneLevelHigher()
        {
            var blade = Get("LaminaAfiada");
            var taken = new[] { new UpgradePick(blade, 1) };
            bool seen = false;
            for (int seed = 0; seed < 400; seed++)
                foreach (var card in Plan(rules, all, taken, baseTuning, 5, false, seed).cards)
                    if (card.data == blade) { seen = true; Assert.AreEqual(2, card.level); }
            Assert.IsTrue(seen, "a melhoria já pega pode aparecer de novo");
        }

        [Test]
        public void WhenEverythingIsAtTheCeilingNothingIsOffered()
        {
            var taken = new List<UpgradePick>();
            foreach (var u in all.Where(u => !u.isPact)) for (int l = 1; l <= 3; l++) taken.Add(new UpgradePick(u, l));
            foreach (var u in all.Where(u => u.isPact)) taken.Add(new UpgradePick(u, 1));
            Assert.AreEqual(0, Plan(rules, all, taken, null, 9, false, 1).cards.Count);
        }

        [Test]
        public void ARoomOfferNeverHasTheSameUpgradeTwice()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var cards = Plan(rules, all, null, baseTuning, 3, false, seed).cards;
                Assert.AreEqual(3, cards.Count);
                CollectionAssert.AllItemsAreUnique(cards.Select(c => c.data));
            }
        }

        // ---------------------------------------------------------------- qualidade

        [Test]
        public void QualityScalesTheEffectNotTheDirection()
        {
            Assert.AreEqual(1.3f, UpgradeMath.Scaled(new UpgradeModifier(UpgradeStat.Damage, UpgradeOperation.Multiply, 1.2f), 1.5f).value, 0.0001f);
            Assert.AreEqual(0.79f, UpgradeMath.Scaled(new UpgradeModifier(UpgradeStat.AttackWindup, UpgradeOperation.Multiply, 0.7f), 0.7f).value, 0.0001f);
            Assert.AreEqual(17.5f, UpgradeMath.Scaled(new UpgradeModifier(UpgradeStat.MaxHealth, UpgradeOperation.Add, 25f), 0.7f).value, 0.0001f);
            Assert.AreEqual(37.5f, UpgradeMath.Scaled(new UpgradeModifier(UpgradeStat.MaxHealth, UpgradeOperation.Add, 25f), 1.5f).value, 0.0001f);

            var blade = Get("LaminaAfiada");
            int common = Apply(new UpgradePick(blade, 1)).attack.damage;
            int rare = Apply(new UpgradePick(blade, 1, UpgradeQuality.Rare, rules.rareStrength)).attack.damage;
            int weak = Apply(new UpgradePick(blade, 1, UpgradeQuality.Weak, rules.weakStrength)).attack.damage;
            Assert.Greater(rare, common);
            Assert.Greater(common, weak);
            Assert.Greater(weak, baseTuning.attack.damage, "a fraca ainda ajuda");
            Assert.AreEqual(100, Mathf.RoundToInt(rules.rareStrength * 100f) - 50, "rara = +50% do efeito");
            Assert.AreEqual(70, Mathf.RoundToInt(rules.weakStrength * 100f), "fraca = −30% do efeito");
        }

        [Test]
        public void QualityFollowsTheRulesChances()
        {
            var counts = new Dictionary<UpgradeQuality, int>();
            var rng = new System.Random(11);
            const int n = 20000;
            for (int i = 0; i < n; i++)
            {
                var q = UpgradeOffers.RollQuality(rules, rng);
                counts.TryGetValue(q, out int c);
                counts[q] = c + 1;
            }
            Assert.AreEqual(rules.rareChance, counts[UpgradeQuality.Rare] / (float)n, 0.015f);
            Assert.AreEqual(rules.weakChance, counts[UpgradeQuality.Weak] / (float)n, 0.015f);
            Assert.AreEqual(1f - rules.rareChance - rules.weakChance, counts[UpgradeQuality.Common] / (float)n, 0.02f);
        }

        [Test]
        public void ChancesComeFromTheRulesNotTheCode()
        {
            rules.rareChance = 1f; rules.weakChance = 0f; rules.pactChance = 0f;
            foreach (var card in Plan(rules, all, null, baseTuning, 3, false, 4).cards)
            {
                Assert.AreEqual(UpgradeQuality.Rare, card.quality);
                Assert.AreEqual(rules.rareStrength, card.strength);
            }
        }

        [Test]
        public void PactsAreAlwaysCommonQuality()
        {
            for (int seed = 0; seed < 300; seed++)
                foreach (var card in Plan(rules, all, null, baseTuning, 3, false, seed).cards.Where(c => c.IsPact))
                {
                    Assert.AreEqual(UpgradeQuality.Common, card.quality);
                    Assert.AreEqual(1, card.level);
                }
        }

        // ---------------------------------------------------------------- pactos e dilema

        [Test]
        public void AnOrdinaryOfferHasAtMostOnePactAboutOneInThree()
        {
            int withPact = 0, offers = 0;
            for (int seed = 0; seed < 3000; seed++)
            {
                var offer = Plan(rules, all, null, baseTuning, 1, false, seed); // a 1ª oferta nunca é dilema
                Assert.IsFalse(offer.dilemma);
                int pacts = offer.cards.Count(c => c.IsPact);
                Assert.LessOrEqual(pacts, 1);
                if (pacts > 0) withPact++;
                offers++;
            }
            Assert.AreEqual(rules.pactChance, withPact / (float)offers, 0.04f, "cerca de 1 oferta em 3 traz pacto");
        }

        [Test]
        public void TheMaximumPactsPerOfferComesFromTheRules()
        {
            rules.maxPactsInCommonOffer = 0;
            for (int seed = 0; seed < 300; seed++)
                Assert.AreEqual(0, Plan(rules, all, null, baseTuning, 1, false, seed).cards.Count(c => c.IsPact));
        }

        [Test]
        public void ADilemmaIsThreePactsAboutOneRoomInSix()
        {
            int dilemmas = 0;
            const int n = 4000;
            for (int seed = 0; seed < n; seed++)
            {
                var offer = Plan(rules, all, null, baseTuning, 4, false, seed);
                if (!offer.dilemma) continue;
                dilemmas++;
                Assert.AreEqual(3, offer.cards.Count);
                Assert.IsTrue(offer.cards.All(c => c.IsPact), "dilema: as 3 cartas são pactos");
                CollectionAssert.AllItemsAreUnique(offer.cards.Select(c => c.data));
            }
            Assert.AreEqual(1f / 6f, dilemmas / (float)n, 0.025f);
        }

        [Test]
        public void NeverTwoDilemmasInARowAndNeverOnTheFirstOffer()
        {
            rules.dilemmaChance = 1f; // sempre que puder
            Assert.IsFalse(Plan(rules, all, null, baseTuning, 1, false, 1).dilemma, "a 1ª oferta é comum");
            Assert.IsTrue(Plan(rules, all, null, baseTuning, 2, false, 1).dilemma);
            Assert.IsFalse(Plan(rules, all, null, baseTuning, 3, true, 1).dilemma, "depois de um dilema vem oferta comum");

            // Uma sequência inteira de ofertas, passando o estado como o jogo passa.
            for (int seed = 0; seed < 60; seed++)
            {
                bool last = false;
                var taken = new List<UpgradePick>();
                for (int n = 1; n <= 20; n++)
                {
                    var offer = Plan(rules, all, taken, baseTuning, n, last, seed * 100 + n);
                    if (offer.cards.Count == 0) break;
                    Assert.IsFalse(offer.dilemma && last, "dois dilemas seguidos (seed " + seed + ", oferta " + n + ")");
                    last = offer.dilemma;
                    taken.Add(offer.cards[0]);
                }
            }
        }

        [Test]
        public void NoDilemmaWithoutEnoughPactsLeft()
        {
            rules.dilemmaChance = 1f;
            var taken = all.Where(u => u.isPact).Take(8).Select(u => new UpgradePick(u, 1)).ToList(); // sobram 2
            Assert.IsFalse(Plan(rules, all, taken, baseTuning, 5, false, 2).dilemma);
        }

        [Test]
        public void APactIsTakenOnlyOncePerAttempt()
        {
            var pact = Get("Pesado");
            var taken = new[] { new UpgradePick(pact, 1) };
            for (int seed = 0; seed < 300; seed++)
                foreach (var card in Plan(rules, all, taken, baseTuning, 3, false, seed).cards) Assert.AreNotSame(pact, card.data);
        }

        // ---------------------------------------------------------------- piso de vida

        [Test]
        public void PactCostsNeverTakeMaxHealthBelowTheFloor()
        {
            int floor = baseTuning.upgradeHealthFloor;
            Assert.AreEqual(50, floor);
            var taken = new List<UpgradePick>();
            foreach (var u in all.Where(u => u.isPact)) taken.Add(new UpgradePick(u, 1)); // todos os pactos reais: o custo de vida cabe
            Assert.GreaterOrEqual(Apply(taken.ToArray()).maxHealth, floor);

            // Um pacto de custo absurdo (inventado) passa do piso na soma crua e é segurado pela conta.
            var brutal = ScriptableObject.CreateInstance<UpgradeData>();
            created.Add(brutal);
            brutal.isPact = true;
            brutal.modifiers = new[] { new UpgradeModifier(UpgradeStat.MaxHealth, UpgradeOperation.Add, -90f) };
            taken.Add(new UpgradePick(brutal, 1));
            var raw = UpgradeMath.ApplyPicks(baseTuning, taken, false);
            created.Add(raw);
            Assert.Less(raw.maxHealth, floor, "sem o piso, a soma dos custos passaria dele");
            Assert.AreEqual(floor, Apply(taken.ToArray()).maxHealth, "com o piso, a vida máxima para nele");
        }

        [Test]
        public void APactThatWouldBreakTheFloorIsNotOffered()
        {
            var furia = Get("FuriaDeVidro");   // −20
            var sangue = Get("SangueQuente");   // −25
            var cristal = Get("PeleFantasma");
            var taken = new List<UpgradePick> { new UpgradePick(furia, 1), new UpgradePick(sangue, 1) }; // 100 − 45 = 55
            Assert.IsTrue(UpgradeMath.PactFits(baseTuning, new[] { new UpgradePick(furia, 1) }, new UpgradePick(sangue, 1)));
            // Outro pacto de vida (−25) levaria a 30: abaixo de 50.
            var heavy = ScriptableObject.CreateInstance<UpgradeData>();
            created.Add(heavy);
            heavy.isPact = true;
            heavy.modifiers = new[] { new UpgradeModifier(UpgradeStat.MaxHealth, UpgradeOperation.Add, -25f), new UpgradeModifier(UpgradeStat.Damage, UpgradeOperation.Multiply, 1.5f) };
            Assert.IsFalse(UpgradeMath.PactFits(baseTuning, taken, new UpgradePick(heavy, 1)));
            var catalog = new List<UpgradeData>(all) { heavy };
            for (int seed = 0; seed < 300; seed++)
                foreach (var card in Plan(rules, catalog, taken, baseTuning, 6, false, seed).cards) Assert.AreNotSame(heavy, card.data);
            Assert.IsNotNull(cristal);
        }

        [Test]
        public void ThePactCostNeverKillsOnTheSpot()
        {
            // O custo de cada pacto é só um número do jogador piorando: a vida máxima desce até o piso (>= 1), nunca a zero.
            foreach (var u in all.Where(u => u.isPact))
            {
                var t = Apply(new UpgradePick(u, 1));
                Assert.GreaterOrEqual(t.maxHealth, baseTuning.upgradeHealthFloor, u.name);
                Assert.GreaterOrEqual(t.maxHealth, 1);
            }
        }

        [Test]
        public void EveryPactHasAClearGainAndACost()
        {
            foreach (var u in all.Where(u => u.isPact))
            {
                var lines = UpgradeInfo.Describe(baseTuning, new List<UpgradePick>(), new UpgradePick(u, 1));
                Assert.IsTrue(lines.Any(l => l.better), u.name + ": sem ganho");
                Assert.IsTrue(lines.Any(l => !l.better), u.name + ": sem custo à vista");
                Assert.IsFalse(string.IsNullOrWhiteSpace(u.description), u.name);
            }
        }

        // ---------------------------------------------------------------- semente

        [Test]
        public void TheSameSeedGivesTheSameOffer()
        {
            for (int seed = 0; seed < 60; seed++)
            {
                var a = Plan(rules, all, null, baseTuning, 4, false, seed);
                var b = Plan(rules, all, null, baseTuning, 4, false, seed);
                Assert.AreEqual(a.dilemma, b.dilemma);
                CollectionAssert.AreEqual(a.cards.Select(c => c.data.name + c.level + c.quality), b.cards.Select(c => c.data.name + c.level + c.quality));
            }
            var differ = Enumerable.Range(0, 30).Select(s => string.Join(",", Plan(rules, all, null, baseTuning, 4, false, s).cards.Select(c => c.data.name))).Distinct().Count();
            Assert.Greater(differ, 10, "sementes diferentes dão ofertas diferentes");
        }

        // ---------------------------------------------------------------- texto antes → depois

        [Test]
        public void TheCardTextShowsRealNumbersAcrossLevels()
        {
            var blade = Get("LaminaAfiada");
            var l1 = UpgradeInfo.Describe(baseTuning, new List<UpgradePick>(), new UpgradePick(blade, 1));
            Assert.AreEqual(1, l1.Count);
            Assert.AreEqual("25", l1[0].before);
            Assert.AreEqual("30", l1[0].after);

            var taken = new List<UpgradePick> { new UpgradePick(blade, 1) };
            var l2 = UpgradeInfo.Describe(baseTuning, taken, new UpgradePick(blade, 2));
            Assert.AreEqual("30", l2[0].before, "o antes é o que o jogador tem agora");
            Assert.AreNotEqual(l2[0].before, l2[0].after);
            Assert.IsTrue(l2[0].better);
            Assert.AreEqual("Nível II (sobe de I)", UpgradeInfo.LevelLine(new UpgradePick(blade, 2)));
            Assert.AreEqual("Nível I", UpgradeInfo.LevelLine(new UpgradePick(blade, 1)));
            Assert.AreEqual("III", UpgradeInfo.Roman(3));
        }

        [Test]
        public void QualityIsShownAsTextAndNumberNotOnlyColor()
        {
            var blade = Get("LaminaAfiada");
            Assert.AreEqual("RARA  +50%", UpgradeInfo.QualityHeader(new UpgradePick(blade, 1, UpgradeQuality.Rare, 1.5f), rules));
            Assert.AreEqual("FRACA  −30%", UpgradeInfo.QualityHeader(new UpgradePick(blade, 1, UpgradeQuality.Weak, 0.7f), rules));
            Assert.AreEqual("COMUM", UpgradeInfo.QualityHeader(new UpgradePick(blade, 1), rules));
            Assert.AreEqual("PACTO", UpgradeInfo.QualityHeader(new UpgradePick(Get("Pesado"), 1), rules));

            // A carta rara mostra um depois maior que a comum, sobre os mesmos números.
            var common = UpgradeInfo.Describe(baseTuning, new List<UpgradePick>(), new UpgradePick(blade, 1));
            var rare = UpgradeInfo.Describe(baseTuning, new List<UpgradePick>(), new UpgradePick(blade, 1, UpgradeQuality.Rare, 1.5f));
            Assert.Greater(int.Parse(rare[0].after), int.Parse(common[0].after));
        }

        [Test]
        public void NoOfferedCardLooksUnchanged()
        {
            // Cartas que não mudariam nada na tela (degrau já no limite da conta) não entram na oferta.
            var taken = new List<UpgradePick>();
            var rng = new System.Random(5);
            for (int round = 0; round < 25; round++)
            {
                var offer = Plan(rules, all, taken, baseTuning, round + 1, false, 500 + round);
                if (offer.cards.Count == 0) break;
                foreach (var card in offer.cards)
                    Assert.IsTrue(UpgradeInfo.Describe(baseTuning, taken, card).Any(l => l.before != l.after), card.data.name + " nível " + card.level + " não muda nada");
                taken.Add(offer.cards[rng.Next(offer.cards.Count)]);
            }
        }

        // ---------------------------------------------------------------- HUD e tela

        [Test]
        public void HudBadgeShowsTheLevel()
        {
            var blade = Get("LaminaAfiada");
            Assert.AreEqual("", HudText.Stack(new[] { blade })[0].Badge);
            Assert.AreEqual("II", HudText.Stack(new[] { blade, blade })[0].Badge);
            Assert.AreEqual("III", HudText.Stack(new[] { blade, blade, blade })[0].Badge);
        }

        [Test]
        public void TheChoiceScreenFitsAndNeverCoversTheHud()
        {
            foreach (var screen in new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080), new Vector2Int(3440, 1440) })
                foreach (int count in new[] { 1, 2, 3 })
                {
                    var canvas = HudLayout.CanvasSize(screen.x, screen.y);
                    var layout = HudLayout.UpgradeChoice(canvas, count);
                    var hud = new List<(string, Rect)>
                    {
                        ("vida", HudLayout.Health(canvas)), ("arma", HudLayout.Weapon(canvas)), ("setor", HudLayout.Sector(canvas)),
                        ("chefao", HudLayout.Boss(canvas)), ("aviso", HudLayout.Banner(canvas)), ("apoio", HudLayout.SubBanner(canvas)),
                        ("voz", HudLayout.Voice(canvas)), ("melhorias", HudLayout.Upgrades(canvas)),
                    };
                    var pieces = new List<(string, Rect)> { ("titulo", layout.title), ("dica", layout.hint) };
                    for (int i = 0; i < count; i++) pieces.Add(("carta " + i, layout.cards[i]));
                    string where = screen.x + "x" + screen.y + " (" + count + "): ";
                    Assert.AreEqual(count, layout.cards.Length);
                    foreach (var (name, rect) in pieces)
                    {
                        Assert.IsTrue(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= canvas.x + 0.01f && rect.yMax <= canvas.y + 0.01f, where + name + " saiu da tela");
                        foreach (var (hudName, area) in hud) Assert.IsFalse(rect.Overlaps(area), where + name + " cobre " + hudName);
                    }
                    for (int i = 1; i < count; i++) Assert.IsFalse(layout.cards[i - 1].Overlaps(layout.cards[i]), where + "cartas se sobrepõem");
                    Assert.GreaterOrEqual(layout.cards[0].width, 300f, where + "carta estreita demais");
                    Assert.GreaterOrEqual(layout.cards[0].height, 380f, where + "carta baixa demais");
                    // Lida em pixels: o menor texto (20 unidades) fica legível em 1280x720.
                    Assert.GreaterOrEqual(20f * HudLayout.Scale(screen.x, screen.y), 13f, where);
                }
        }

        // ---------------------------------------------------------------- medição

        static AttemptReport Report(Dictionary<string, (int level, string quality, bool pact)> chosen, bool dilemma, params (string name, int level, string quality, bool pact)[] offered)
        {
            var report = new AttemptReport { outcome = AttemptReport.Death, deathCause = "X", seed = 1 };
            var room = new RoomReport { index = 1, room = "Doca", seconds = 10f, cleared = true, dilemma = dilemma };
            foreach (var o in offered)
                room.offers.Add(new OfferCardReport { name = o.name, level = o.level, quality = o.quality, pact = o.pact, chosen = chosen.ContainsKey(o.name) });
            var pick = chosen.First();
            room.upgrade = pick.Key;
            room.upgradeLevel = pick.Value.level;
            room.upgradeQuality = pick.Value.quality;
            report.rooms.Add(room);
            return report;
        }

        [Test]
        public void TheReportRecordsOffersChoiceLevelQualityAndDilemma()
        {
            var report = Report(new Dictionary<string, (int, string, bool)> { ["Pesado"] = (1, "comum", true) }, true,
                ("Pesado", 1, "comum", true), ("Ágil", 1, "comum", true), ("Fúria de vidro", 1, "comum", true));
            var back = JsonUtility.FromJson<AttemptReport>(report.ToJsonLine());
            var room = back.rooms[0];
            Assert.IsTrue(room.dilemma);
            Assert.AreEqual(3, room.offers.Count);
            Assert.AreEqual("Pesado", room.upgrade);
            Assert.AreEqual(1, room.upgradeLevel);
            Assert.AreEqual("comum", room.upgradeQuality);
            Assert.IsTrue(room.offers[0].chosen);
            Assert.IsFalse(room.offers[1].chosen);
        }

        [Test]
        public void TheSummaryCountsOffersLevelsQualitiesPactsAndDilemmas()
        {
            var a = Report(new Dictionary<string, (int, string, bool)> { ["Lâmina afiada"] = (2, "rara", false) }, false,
                ("Lâmina afiada", 2, "rara", false), ("Reflexo", 1, "fraca", false), ("Pesado", 1, "comum", true));
            var b = Report(new Dictionary<string, (int, string, bool)> { ["Pesado"] = (1, "comum", true) }, true,
                ("Pesado", 1, "comum", true), ("Ágil", 1, "comum", true), ("Frenesi", 1, "comum", true));
            var s = AttemptSummary.FromLines(new[] { a.ToJsonLine(), b.ToJsonLine() });
            Assert.AreEqual(2, s.OffersMeasured);
            Assert.AreEqual(1, s.Dilemmas);
            Assert.AreEqual(2, s.Offered["Pesado"]);
            Assert.AreEqual(4, s.PactsOffered);
            Assert.AreEqual(1, s.PactsChosen);
            Assert.AreEqual(1, s.ChosenLevels[1]);
            Assert.AreEqual(1, s.ChosenLevels[2]);
            Assert.AreEqual(1, s.ChosenQualities["rara"]);
            Assert.AreEqual(1, s.ChosenQualities["comum"]);
            var text = s.Format();
            StringAssert.Contains("OFERTAS DE MELHORIA", text);
            StringAssert.Contains("dilemas 1", text);
            StringAssert.Contains("Pesado: oferecida 2, escolhida 1", text);
        }

        [Test]
        public void OldLinesWithoutOffersStillReadAndKeepTheChosenName()
        {
            const string old = "{\"seed\":1,\"outcome\":\"morte\",\"deathCause\":\"X\",\"rooms\":[{\"index\":1,\"room\":\"Doca\",\"seconds\":10.0,\"cleared\":true,\"upgrade\":\"Calo\"}]}";
            var s = AttemptSummary.FromLines(new[] { old });
            Assert.AreEqual(1, s.Attempts);
            Assert.AreEqual(1, s.Upgrades["Calo"]);
            Assert.AreEqual(0, s.OffersMeasured);
            StringAssert.Contains("nenhuma medida", s.Format());
        }

        [Test]
        public void ThePlayerTuningFloorStaysOutOfTheSavedProgress()
        {
            // O save não guarda as melhorias da tentativa (só corpo, Fragmentos e história): sem migração. A tentativa em curso
            // nunca é gravada; o teste prende essa regra ao formato do save.
            string json = ProgressStore.Serialize(new ProgressData());
            Assert.AreEqual(2, ProgressStore.CurrentVersion, "o formato do save não mudou na 4.3c");
            StringAssert.DoesNotContain("upgrade", json.ToLowerInvariant());
            StringAssert.DoesNotContain("melhoria", json.ToLowerInvariant());
        }
    }
}
