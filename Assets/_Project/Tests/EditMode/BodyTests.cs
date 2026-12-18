using System.Collections.Generic;
using System.IO;
using LastResort.Core;
using LastResort.Data;
using LastResort.Room;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Melhorias permanentes do corpo (fatia 4.1b): custo e efeito de cada uma, compra, save e morte.</summary>
    public sealed class BodyTests
    {
        readonly List<Object> created = new List<Object>();
        string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "LastResortTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
            RunState.ResetForTests();
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        BodyCatalog Catalog()
        {
            var catalog = BodyUpgradeDefaults.BuildCatalog();
            created.Add(catalog);
            created.AddRange(catalog.upgrades);
            return catalog;
        }

        PlayerTuning Base()
        {
            var t = ScriptableObject.CreateInstance<PlayerTuning>();
            created.Add(t);
            return t;
        }

        PlayerTuning WithLevel(BodyCatalog catalog, string id, int level)
        {
            var body = new BodyProgress { currency = 100000 };
            for (int i = 0; i < level; i++) Assert.AreEqual(BuyResult.Bought, BodyShop.TryBuy(catalog, body, id));
            var tuned = UpgradeMath.ApplyModifiers(Base(), BodyShop.Modifiers(catalog, body));
            created.Add(tuned);
            return tuned;
        }

        [Test]
        public void Catalog_HasTenUpgradesWithUniqueIdsAndThreeLevels()
        {
            var catalog = Catalog();
            Assert.AreEqual(10, catalog.upgrades.Length);
            CollectionAssert.AllItemsAreUnique(System.Array.ConvertAll(catalog.upgrades, u => u.id));
            foreach (var u in catalog.upgrades)
            {
                Assert.AreEqual(3, u.MaxLevel, u.id);
                Assert.IsNotEmpty(u.modifiersPerLevel, u.id);
                Assert.IsNotEmpty(u.description, u.id);
                for (int i = 1; i < u.costs.Length; i++) Assert.Greater(u.costs[i], u.costs[i - 1], u.id + ": o preço sobe a cada nível");
            }
        }

        [Test]
        public void ProjectAsset_MatchesDefaults()
        {
            var asset = Resources.Load<BodyCatalog>(BodyCatalog.ResourceName);
            Assert.IsNotNull(asset, "Dados/Resources/CatalogoCorpo.asset");
            Assert.AreEqual(10, asset.upgrades.Length);
            Assert.GreaterOrEqual(asset.perRoomCleared, 1);
            Assert.Greater(asset.perBossDefeated, asset.perRoomCleared);
        }

        // id, preços dos níveis 1 a 3
        static readonly object[] Costs =
        {
            new object[] { "casco", 20, 40, 70 }, new object[] { "articulacao", 20, 40, 70 }, new object[] { "lamina", 30, 60, 100 },
            new object[] { "reflexo", 25, 50, 80 }, new object[] { "passo", 25, 50, 80 }, new object[] { "pele", 30, 55, 90 },
            new object[] { "apoio", 25, 50, 80 }, new object[] { "ombro", 20, 40, 70 }, new object[] { "braco", 25, 45, 75 },
            new object[] { "sensor", 35, 65, 100 },
        };

        [TestCaseSource(nameof(Costs))]
        public void EachUpgrade_CostsWhatTheTableSays_LevelByLevel(string id, int c1, int c2, int c3)
        {
            var catalog = Catalog();
            var item = catalog.Find(id);
            Assert.IsNotNull(item, id);
            var body = new BodyProgress { currency = c1 + c2 + c3 };
            int[] costs = { c1, c2, c3 };
            for (int level = 0; level < 3; level++)
            {
                Assert.AreEqual(costs[level], BodyShop.NextCost(item, body), id + " nível " + (level + 1));
                int before = body.currency;
                Assert.AreEqual(BuyResult.Bought, BodyShop.TryBuy(catalog, body, id));
                Assert.AreEqual(before - costs[level], body.currency);
                Assert.AreEqual(level + 1, BodyShop.Level(body, id));
            }
            Assert.AreEqual(0, body.currency, "pagou exatamente a soma");
            Assert.AreEqual(-1, BodyShop.NextCost(item, body));
            body.currency = 10000;
            Assert.AreEqual(BuyResult.MaxLevel, BodyShop.TryBuy(catalog, body, id));
            Assert.AreEqual(10000, body.currency, "nível máximo não cobra");
        }

        // id, stat, valores nos níveis 1 a 3
        static readonly object[] Effects =
        {
            new object[] { "casco", UpgradeStat.MaxHealth, 110f, 120f, 130f },
            new object[] { "articulacao", UpgradeStat.StaggerTime, 0.255f, 0.21675f, 0.1842375f },
            new object[] { "lamina", UpgradeStat.Damage, 27f, 29f, 31f },
            new object[] { "reflexo", UpgradeStat.DodgeCooldown, 0.552f, 0.50784f, 0.4672128f },
            new object[] { "passo", UpgradeStat.MoveSpeed, 6.24f, 6.4896f, 6.749184f },
            new object[] { "pele", UpgradeStat.InvulnerableAfterHit, 0.58f, 0.66f, 0.74f },
            new object[] { "apoio", UpgradeStat.AttackRecovery, 0.235f, 0.22090f, 0.207646f },
            new object[] { "ombro", UpgradeStat.Knockback, 7.56f, 8.1648f, 8.817984f },
            new object[] { "braco", UpgradeStat.Reach, 1.0f, 1.1f, 1.2f },
            new object[] { "sensor", UpgradeStat.DodgeInvulnerable, 0.215f, 0.23f, 0.245f },
        };

        [TestCaseSource(nameof(Effects))]
        public void EachUpgrade_ChangesItsNumberAsExpected_AndOnlyThat(string id, UpgradeStat stat, float l1, float l2, float l3)
        {
            var catalog = Catalog();
            var raw = Base();
            float[] expected = { l1, l2, l3 };
            for (int level = 1; level <= 3; level++)
            {
                var tuned = WithLevel(catalog, id, level);
                Assert.AreEqual(expected[level - 1], UpgradeInfo.Value(tuned, stat), 1e-4f, id + " nível " + level);
                foreach (UpgradeStat other in System.Enum.GetValues(typeof(UpgradeStat)))
                    if (other != stat)
                        Assert.AreEqual(UpgradeInfo.Value(raw, other), UpgradeInfo.Value(tuned, other), 1e-5f, id + " mexeu em " + other);
            }
            Assert.IsTrue(UpgradeInfo.IsBetter(stat, UpgradeInfo.Value(raw, stat), l1), id + " tem de melhorar o número");
        }

        [Test]
        public void AllTenAtMaxLevel_StayInsideSanityBounds()
        {
            var catalog = Catalog();
            var body = new BodyProgress { currency = 100000 };
            foreach (var u in catalog.upgrades) for (int i = 0; i < 3; i++) BodyShop.TryBuy(catalog, body, u.id);
            var raw = Base();
            var tuned = UpgradeMath.ApplyModifiers(raw, BodyShop.Modifiers(catalog, body));
            created.Add(tuned);
            Assert.LessOrEqual(tuned.maxHealth, raw.maxHealth * 1.3f, "o corpo completo não passa de +30% de vida");
            Assert.LessOrEqual(tuned.attack.damage, raw.attack.damage * 1.4f);
            Assert.LessOrEqual(tuned.dodgeInvulnerable, tuned.dodgeDuration);
            Assert.Greater(tuned.dodgeCooldown, 0.3f);
        }

        [Test]
        public void Buy_WithoutCurrency_IsRefusedAndChangesNothing()
        {
            var catalog = Catalog();
            var body = new BodyProgress { currency = 19 };
            Assert.AreEqual(BuyResult.NoCurrency, BodyShop.TryBuy(catalog, body, "casco"));
            Assert.AreEqual(19, body.currency);
            Assert.AreEqual(0, body.purchases.Count);
            Assert.AreEqual(BuyResult.Unknown, BodyShop.TryBuy(catalog, body, "nao-existe"));
            body.currency = 20;
            Assert.AreEqual(BuyResult.Bought, BodyShop.TryBuy(catalog, body, "casco"));
            Assert.AreEqual(0, body.currency);
        }

        [Test]
        public void Describe_ShowsBeforeAndAfterOnRealNumbers()
        {
            var catalog = Catalog();
            var body = new BodyProgress { currency = 1000 };
            var raw = Base();
            var lines = BodyShop.Describe(raw, catalog, body, catalog.Find("casco"));
            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual("100", lines[0].before);
            Assert.AreEqual("110", lines[0].after);
            BodyShop.TryBuy(catalog, body, "casco");
            lines = BodyShop.Describe(raw, catalog, body, catalog.Find("casco"));
            Assert.AreEqual("110", lines[0].before);
            Assert.AreEqual("120", lines[0].after);
        }

        [Test]
        public void Purchases_PersistInTheSave()
        {
            var catalog = Catalog();
            var data = new ProgressData();
            BodyShop.Earn(data.body, 200);
            BodyShop.TryBuy(catalog, data.body, "casco");
            BodyShop.TryBuy(catalog, data.body, "casco");
            BodyShop.TryBuy(catalog, data.body, "reflexo");
            string path = Path.Combine(folder, ProgressStore.FileName);
            Assert.IsTrue(ProgressStore.Save(path, data));
            var loaded = ProgressStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(200 - 20 - 40 - 25, loaded.body.currency);
            Assert.AreEqual(2, BodyShop.Level(loaded.body, "casco"));
            Assert.AreEqual(1, BodyShop.Level(loaded.body, "reflexo"));
            Assert.AreEqual("casco:2;reflexo:1", BodyShop.Snapshot(loaded.body));
        }

        [Test]
        public void Save_WithGarbageBody_IsCleanedNotLost()
        {
            string path = Path.Combine(folder, ProgressStore.FileName);
            File.WriteAllText(path, "{\"version\":2,\"progress\":{\"attempts\":4,\"body\":{\"currency\":-5,\"purchases\":[{\"id\":\"casco\",\"level\":2},{\"id\":\"casco\",\"level\":1},{\"id\":\"\",\"level\":3},{\"id\":\"x\",\"level\":0}]}}}");
            var loaded = ProgressStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(4, loaded.attempts);
            Assert.AreEqual(0, loaded.body.currency);
            Assert.AreEqual(1, loaded.body.purchases.Count);
            Assert.AreEqual(2, BodyShop.Level(loaded.body, "casco"));
        }

        [Test]
        public void SaveV1_And_SaveV2WithoutPurchases_LoseNothing()
        {
            string path = Path.Combine(folder, ProgressStore.FileName);
            string v1 = "{\"version\":1,\"progress\":{\"unlockedMemories\":[1,2],\"seenMemories\":[1],\"voiceIds\":[\"a\"],\"voiceCounts\":[2],\"bestDepth\":6,\"attempts\":9,\"sectorsCompleted\":1,\"bestClearSeconds\":321.5}}";
            File.WriteAllText(path, v1);
            var a = ProgressStore.Load(path, out _);
            Assert.AreEqual(9, a.attempts);
            Assert.AreEqual(6, a.bestDepth);
            CollectionAssert.AreEqual(new[] { 1, 2 }, a.unlockedMemories);
            Assert.AreEqual(0, a.body.currency);
            Assert.AreEqual(0, a.body.purchases.Count);
            Assert.AreEqual(v1, File.ReadAllText(path + ProgressStore.BackupSuffix + "1"), "a cópia da versão 1 continua fiel");

            ProgressStore.Save(path, a); // regravado como versão 2, sem compras
            var b = ProgressStore.Load(path, out _);
            Assert.AreEqual(9, b.attempts);
            Assert.AreEqual(0, b.body.purchases.Count);
            CollectionAssert.AreEqual(a.unlockedMemories, b.unlockedMemories);
        }

        [Test]
        public void Death_KeepsPurchasesAndCurrency_AndResetsTheAttemptUpgrades()
        {
            var catalog = Catalog();
            BodyState.UseCatalog(catalog);
            var story = new StoryProgress();
            BodyShop.Earn(story.Data.body, 60);
            BodyShop.TryBuy(catalog, story.Data.body, "lamina");
            var plan = new SectorPlan(1, 6);
            RunState.NewRun(plan, 123);
            var pick = ScriptableObject.CreateInstance<UpgradeData>();
            created.Add(pick);
            RunState.AddUpgrade(pick);
            Assert.AreEqual(1, RunState.Upgrades.Count);

            story.EndAttempt(new CycleDepth(1, 3), false); // a morte
            RunState.Reprint();

            Assert.AreEqual(0, RunState.Upgrades.Count, "a tentativa nova começa sem as melhorias da tentativa");
            Assert.AreEqual(1, BodyShop.Level(story.Data.body, "lamina"), "a compra fica");
            Assert.AreEqual(30, story.Data.body.currency, "o saldo fica");
            BodyState.UseCatalog(null);
        }

        [Test]
        public void OldMeasurementLine_StillReads_AndNewFieldsRoundTrip()
        {
            string oldLine = "{\"startedAt\":\"2026-12-17T10:00:00\",\"seed\":5,\"deepestSector\":1,\"sequenceLength\":12,\"deepestRoom\":3,\"roomsCleared\":2,\"realSeconds\":50.0,\"playSeconds\":48.0,\"damageTaken\":100,\"hitsTaken\":4,\"outcome\":\"morte\",\"deathCause\":\"x\",\"rooms\":[]}";
            var old = JsonUtility.FromJson<AttemptReport>(oldLine);
            Assert.AreEqual(2, old.roomsCleared);
            Assert.AreEqual(0, old.currencyEarned);
            Assert.IsTrue(string.IsNullOrEmpty(old.bodyLevels));
            var summary = AttemptSummary.FromLines(new[] { oldLine, new AttemptReport { outcome = AttemptReport.Death, currencyEarned = 15, bodyLevels = "casco:1" }.ToJsonLine() });
            Assert.AreEqual(2, summary.Attempts);
            var fresh = JsonUtility.FromJson<AttemptReport>(new AttemptReport { currencyEarned = 15, bodyLevels = "casco:1", currencyBalance = 7 }.ToJsonLine());
            Assert.AreEqual(15, fresh.currencyEarned);
            Assert.AreEqual("casco:1", fresh.bodyLevels);
            Assert.AreEqual(7, fresh.currencyBalance);
        }

        [Test]
        public void Earn_AddsAndNeverGoesNegative()
        {
            var body = new BodyProgress();
            BodyShop.Earn(body, 5);
            BodyShop.Earn(body, -3);
            BodyShop.Earn(body, 0);
            Assert.AreEqual(5, body.currency);
        }
    }
}
