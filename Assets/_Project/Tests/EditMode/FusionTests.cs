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
    /// <summary>Fusões (fatia 4.3d): etiquetas, desbloqueio pelas duas melhorias certas, oferta garantida, carta dourada e os efeitos puros.</summary>
    public sealed class FusionTests
    {
        const string CatalogPath = "Assets/_Project/Dados/CatalogoMelhorias.asset";
        UpgradeCatalog catalog;
        PlayerTuning baseTuning;
        UpgradeRules rules;
        readonly List<Object> created = new List<Object>();

        [SetUp]
        public void Setup()
        {
            catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CatalogPath);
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

        UpgradeData Up(string file) => catalog.upgrades.First(u => u.name == file);
        UpgradeData Fusion(FusionEffect effect) => catalog.fusions.First(f => f.fusionEffect == effect);
        static UpgradePick Pick(UpgradeData data) => new UpgradePick(data, 1);

        UpgradeOffer Plan(IReadOnlyList<UpgradePick> taken, IReadOnlyCollection<UpgradeData> offered, int seed = 1, int number = 3, bool lastDilemma = false) =>
            UpgradeOffers.Plan(catalog.upgrades, catalog.fusions, offered, taken, baseTuning, rules, 3, number, lastDilemma, new System.Random(seed));

        List<UpgradePick> Taken(params string[] files) => files.Select(f => Pick(Up(f))).ToList();

        // ---------------------------------------------------------------- dados

        [Test]
        public void EightFusionsEachNeedTwoDifferentRealUpgrades()
        {
            Assert.AreEqual(8, catalog.fusions.Length);
            Assert.AreEqual(8, catalog.fusions.Select(f => f.fusionEffect).Distinct().Count(), "um efeito por fusão");
            Assert.IsFalse(catalog.fusions.Any(f => f.fusionEffect == FusionEffect.None));
            foreach (var f in catalog.fusions)
            {
                Assert.IsTrue(f.isFusion, f.name);
                Assert.IsFalse(f.isPact, f.name + ": fusão não é pacto");
                Assert.AreEqual(1, f.MaxLevel(3), f.name + ": fusão não tem nível");
                Assert.AreEqual(2, f.requires.Length, f.name);
                Assert.AreNotSame(f.requires[0], f.requires[1], f.name);
                foreach (var need in f.requires)
                {
                    Assert.IsTrue(catalog.upgrades.Contains(need), f.name + " pede uma melhoria que não está no catálogo");
                    Assert.IsFalse(need.isPact, f.name + ": pacto não libera fusão");
                }
                Assert.IsNotNull(f.fusionTuning, f.name + " sem os números (AjustesFusoes)");
                Assert.IsNotEmpty(FusionInfo.Effect(f.fusionEffect, f.fusionTuning), f.name);
            }
            Assert.IsFalse(catalog.upgrades.Any(u => u.isFusion), "fusão fica fora da lista comum");
        }

        [Test]
        public void EveryUpgradeHasTagsAndEachFusionSpansItsPair()
        {
            foreach (var u in catalog.upgrades) Assert.IsNotEmpty(u.tags, u.name + " sem etiqueta");
            var seen = new HashSet<UpgradeTag>(catalog.upgrades.SelectMany(u => u.tags));
            Assert.AreEqual(4, seen.Count, "golpe, movimento, esquiva e corpo");
            foreach (var f in catalog.fusions) Assert.IsNotEmpty(FusionInfo.TagLine(f), f.name);
            Assert.AreEqual("MOVIMENTO + ESQUIVA", FusionInfo.TagLine(Fusion(FusionEffect.Corrida)));
            Assert.AreEqual("CORPO", FusionInfo.TagLine(Fusion(FusionEffect.Armadura)), "duas etiquetas iguais aparecem uma vez");
        }

        [Test]
        public void TheEightPairsUseSixteenDifferentUpgrades()
        {
            var all = catalog.fusions.SelectMany(f => f.requires).ToList();
            Assert.AreEqual(16, all.Distinct().Count());
        }

        // ---------------------------------------------------------------- desbloqueio

        [Test]
        public void BothUpgradesUnlockTheFusionAtAnyLevel()
        {
            var corrida = Fusion(FusionEffect.Corrida);
            Assert.IsFalse(FusionInfo.RequirementsMet(corrida, Taken()));
            Assert.IsFalse(FusionInfo.RequirementsMet(corrida, Taken("PassoLeve")));
            Assert.IsFalse(FusionInfo.RequirementsMet(corrida, Taken("PassoLeve", "Calo")), "a outra metade tem de ser a certa");
            Assert.IsTrue(FusionInfo.RequirementsMet(corrida, Taken("Reflexo", "PassoLeve")), "a ordem não importa");
            var level2 = new List<UpgradePick> { new UpgradePick(Up("PassoLeve"), 2), Pick(Up("Reflexo")) };
            Assert.IsTrue(FusionInfo.RequirementsMet(corrida, level2));
        }

        [Test]
        public void PendingListsOnlyUnlockedAndNotOwnedFusions()
        {
            var taken = Taken("PassoLeve", "Reflexo", "CascoReforcado", "Calo");
            var pending = FusionInfo.Pending(catalog.fusions, taken);
            CollectionAssert.AreEquivalent(new[] { FusionEffect.Corrida, FusionEffect.Armadura }, pending.Select(f => f.fusionEffect));
            taken.Add(Pick(Fusion(FusionEffect.Corrida)));
            CollectionAssert.AreEqual(new[] { FusionEffect.Armadura }, FusionInfo.Pending(catalog.fusions, taken).Select(f => f.fusionEffect));
        }

        // ---------------------------------------------------------------- oferta

        [Test]
        public void TheUnlockedFusionIsGuaranteedInTheNextOfferAndNeverRepeatsOnceTaken()
        {
            var taken = Taken("PassoLeve", "Reflexo");
            for (int seed = 0; seed < 60; seed++)
            {
                var offer = Plan(taken, new List<UpgradeData>(), seed, 4);
                Assert.AreEqual(3, offer.cards.Count, "seed " + seed);
                Assert.AreEqual(1, offer.cards.Count(c => c.IsFusion), "seed " + seed);
                Assert.AreSame(Fusion(FusionEffect.Corrida), offer.fusion);
                Assert.IsFalse(offer.dilemma, "oferta com fusão nunca é dilema");
                Assert.AreEqual(3, offer.cards.Select(c => c.data).Distinct().Count());
            }
            taken.Add(Pick(Fusion(FusionEffect.Corrida)));
            for (int seed = 0; seed < 60; seed++)
                Assert.IsFalse(Plan(taken, new List<UpgradeData>(), seed, 4).cards.Any(c => c.IsFusion), "fusão já pega não volta");
        }

        [Test]
        public void NoFusionWhenThePairIsIncomplete()
        {
            var taken = Taken("PassoLeve");
            for (int seed = 0; seed < 40; seed++) Assert.IsFalse(Plan(taken, null, seed).cards.Any(c => c.IsFusion));
        }

        [Test]
        public void OnlyOneFusionPerOfferTheOthersWait()
        {
            var taken = Taken("PassoLeve", "Reflexo", "CascoReforcado", "Calo", "LaminaAfiada", "GolpeLongo");
            var offered = new List<UpgradeData>();
            var seenEffects = new List<FusionEffect>();
            for (int n = 0; n < 3; n++)
            {
                var offer = Plan(taken, offered, 7 + n, 4 + n);
                Assert.AreEqual(1, offer.cards.Count(c => c.IsFusion));
                seenEffects.Add(offer.fusion.fusionEffect);
                offered.Add(offer.fusion);
            }
            Assert.AreEqual(3, seenEffects.Distinct().Count(), "cada oferta traz uma fusão nova até todas terem aparecido");
        }

        [Test]
        public void AnOfferedButUnpickedFusionReturnsOnlyWithTheReofferChance()
        {
            var taken = Taken("PassoLeve", "Reflexo");
            var offered = new List<UpgradeData> { Fusion(FusionEffect.Corrida) };
            rules.fusionReofferChance = 0f;
            for (int seed = 0; seed < 40; seed++) Assert.IsFalse(Plan(taken, offered, seed).cards.Any(c => c.IsFusion));
            rules.fusionReofferChance = 1f;
            for (int seed = 0; seed < 40; seed++) Assert.IsTrue(Plan(taken, offered, seed).cards.Any(c => c.IsFusion));
            rules.fusionReofferChance = 0.5f;
            int with = 0;
            for (int seed = 0; seed < 400; seed++) if (Plan(taken, offered, seed).cards.Any(c => c.IsFusion)) with++;
            Assert.That(with, Is.InRange(140, 260), "cerca de metade");
        }

        [Test]
        public void WithoutFusionsTheOfferIsExactlyTheOldOne()
        {
            var taken = Taken("LaminaAfiada");
            for (int seed = 0; seed < 50; seed++)
            {
                var old = UpgradeOffers.Plan(catalog.upgrades, taken, baseTuning, rules, 3, 3, false, new System.Random(seed));
                var withFusions = UpgradeOffers.Plan(catalog.upgrades, catalog.fusions, new List<UpgradeData>(), taken, baseTuning, rules, 3, 3, false, new System.Random(seed));
                CollectionAssert.AreEqual(old.cards.Select(c => c.data), withFusions.cards.Select(c => c.data), "seed " + seed);
                Assert.AreEqual(old.dilemma, withFusions.dilemma);
            }
        }

        [Test]
        public void RunStateKeepsTheOfferedFusionsOnlyForTheAttempt()
        {
            var f = Fusion(FusionEffect.Eco);
            RunState.NoteOffer(false, f);
            RunState.NoteOffer(false, f);
            Assert.AreEqual(1, RunState.OfferedFusions.Count);
            Assert.AreEqual(2, RunState.OffersOpened);
            RunState.Abandon();
            Assert.AreEqual(0, RunState.OfferedFusions.Count);
        }

        // ---------------------------------------------------------------- carta dourada

        [Test]
        public void TheFusionCardIsGoldWithTheWrittenLabelAndNoLevel()
        {
            foreach (var f in catalog.fusions)
            {
                var model = ChoiceCardModel.Build(baseTuning, Taken(f.requires[0].name, f.requires[1].name), Pick(f), rules);
                Assert.AreEqual(CardTier.Fusion, model.tier, f.name);
                Assert.AreEqual("FUSÃO", model.tierLabel);
                Assert.AreEqual(ChoiceStyles.Fusion.edge, model.Style.edge);
                Assert.AreEqual(0, model.squares);
                Assert.AreEqual("SEM NÍVEL", model.noLevelText);
                Assert.AreEqual(0, model.rows.Count, "fusão é efeito novo, não linha de número");
                Assert.AreEqual(FusionInfo.Effect(f.fusionEffect, f.fusionTuning), model.description);
                StringAssert.Contains(f.requires[0].displayName, model.fusionNote);
                StringAssert.Contains(f.requires[1].displayName, model.fusionNote);
                Assert.IsTrue(model.IsFusion);
                Assert.LessOrEqual(model.description.Length, 100, f.name + ": o texto tem de caber na carta");
            }
        }

        [Test]
        public void TheTextFollowsTheTuningAssetNumbers()
        {
            var t = ScriptableObject.CreateInstance<FusionTuning>();
            created.Add(t);
            t.corridaBonus = 0.8f;
            t.armaduraHeal = 11;
            StringAssert.Contains("+80%", FusionInfo.Effect(FusionEffect.Corrida, t));
            StringAssert.Contains("11", FusionInfo.Effect(FusionEffect.Armadura, t));
        }

        [Test]
        public void FusionIconsAreGoldAndDrawn()
        {
            foreach (var f in catalog.fusions)
            {
                var icon = UpgradeIcons.For(f);
                Assert.IsNotNull(icon);
                Assert.Greater(UpgradeIcons.StrongPixels(icon), 150, f.name + ": desenho vazio");
            }
            Assert.AreNotSame(UpgradeIcons.ForFusion(FusionEffect.Eco), UpgradeIcons.ForFusion(FusionEffect.Revide));
        }

        // ---------------------------------------------------------------- efeitos (conta pura)

        FusionState StateWith(params FusionEffect[] effects)
        {
            var state = new FusionState();
            state.Set(effects.Select(Fusion).ToList());
            return state;
        }

        [Test]
        public void CorridaArmsOnDodgeAndTheNextStrikeDoesFiftyPercentMoreOnce()
        {
            var state = StateWith(FusionEffect.Corrida);
            Assert.AreEqual(1f, state.TakeStrikeMultiplier(0f), "sem esquivar, golpe normal");
            state.OnDodgeStarted(0.3f, 0f);
            Assert.IsTrue(state.StrikeArmed);
            Assert.AreEqual(1.5f, state.TakeStrikeMultiplier(1f), 0.0001f);
            Assert.AreEqual(1f, state.TakeStrikeMultiplier(1f), "gasta o bônus");
            state.OnDodgeStarted(0.3f, 2f);
            state.Tick(0.3f + state.Tuning.corridaWindow + 0.1f);
            Assert.IsFalse(state.StrikeArmed, "passou a janela");
            Assert.AreEqual(1f, state.TakeStrikeMultiplier(9f));
        }

        [Test]
        public void WithoutTheFusionNothingArms()
        {
            var state = new FusionState();
            state.Set(new List<UpgradeData>());
            state.OnDodgeStarted(0.3f, 0f);
            Assert.IsFalse(state.StrikeArmed);
            Assert.AreEqual(1f, state.TakeStrikeMultiplier(0f));
            Assert.AreEqual(1f, state.RecoverySpeed(true));
            Assert.IsFalse(state.CeifaTriggers(5, false));
        }

        [Test]
        public void ComboCutsTheRecoveryOnlyAfterAHit()
        {
            var state = StateWith(FusionEffect.Combo);
            Assert.AreEqual(1f, state.RecoverySpeed(false));
            Assert.AreEqual(1f / state.Tuning.comboRecoveryKept, state.RecoverySpeed(true), 0.0001f);
        }

        [Test]
        public void CeifaRechargesOncePerSwingFromTheMinimumHits()
        {
            var state = StateWith(FusionEffect.Ceifa);
            Assert.IsFalse(state.CeifaTriggers(state.Tuning.ceifaMinHits - 1, false));
            Assert.IsTrue(state.CeifaTriggers(state.Tuning.ceifaMinHits, false));
            Assert.IsFalse(state.CeifaTriggers(state.Tuning.ceifaMinHits + 2, true), "uma vez por golpe");
        }

        [Test]
        public void EcoDoesTheTunedFractionAndAtLeastOne()
        {
            var state = StateWith(FusionEffect.Eco);
            Assert.AreEqual(Mathf.RoundToInt(50 * state.Tuning.ecoFraction), state.EcoDamage(50));
            Assert.AreEqual(1, state.EcoDamage(0));
        }

        [Test]
        public void DodgeRechargeMakesTheDodgeReadyAtOnce()
        {
            var dodge = new DodgeState();
            Assert.IsTrue(dodge.TryStart(0.3f, 0.2f, 2f));
            dodge.Tick(0.4f);
            Assert.IsFalse(dodge.IsReady, "recarga em curso");
            dodge.Recharge();
            Assert.IsTrue(dodge.IsReady);
        }

        [Test]
        public void TheGlowRisesWhenArmedOrTriggeredAndFades()
        {
            var state = StateWith(FusionEffect.Corrida, FusionEffect.Eco);
            Assert.AreEqual(0f, state.Glow(FusionEffect.Eco, 0f));
            state.Signal(FusionEffect.Eco, 10f);
            Assert.AreEqual(1f, state.Glow(FusionEffect.Eco, 10f), 0.001f);
            Assert.Less(state.Glow(FusionEffect.Eco, 10.3f), 1f);
            Assert.AreEqual(0f, state.Glow(FusionEffect.Eco, 11f));
            state.OnDodgeStarted(0.3f, 0f);
            Assert.AreEqual(1f, state.Glow(FusionEffect.Corrida, 100f), "armada fica acesa");
        }

        [Test]
        public void KnockbackSpeedIsReadableForTheWallSlam()
        {
            var k = new KnockbackMotion();
            Assert.AreEqual(0f, k.Speed);
            k.Apply(Vector3.forward, 8f);
            Assert.AreEqual(8f, k.Speed, 0.001f);
        }

        [Test]
        public void ExistingUpgradeNumbersDidNotChange()
        {
            // A 4.3d só acrescenta etiquetas: o nível 1 de cada melhoria comum continua igual ao padrão do código.
            foreach (var entry in UpgradeCatalogDefaults.Entries)
            {
                var asset = catalog.upgrades.First(u => u.name == entry.file);
                Assert.AreEqual(entry.modifiers.Length, asset.modifiers.Length, entry.file);
                for (int i = 0; i < entry.modifiers.Length; i++)
                {
                    Assert.AreEqual(entry.modifiers[i].stat, asset.modifiers[i].stat, entry.file);
                    Assert.AreEqual(entry.modifiers[i].value, asset.modifiers[i].value, 0.0001f, entry.file);
                }
            }
        }
    }
}
