using System.Collections.Generic;
using LastResort.Data;
using LastResort.Room;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    public class UpgradeTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
            RunState.ResetForTests();
        }

        PlayerTuning Base()
        {
            var t = ScriptableObject.CreateInstance<PlayerTuning>();
            created.Add(t);
            return t;
        }

        UpgradeData Upgrade(params UpgradeModifier[] modifiers)
        {
            var u = ScriptableObject.CreateInstance<UpgradeData>();
            u.modifiers = modifiers;
            created.Add(u);
            return u;
        }

        PlayerTuning Apply(PlayerTuning b, params UpgradeData[] list)
        {
            var r = UpgradeMath.Apply(b, list);
            created.Add(r);
            return r;
        }

        static UpgradeModifier Mul(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Multiply, v);
        static UpgradeModifier Add(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Add, v);

        [Test]
        public void Apply_MultiplicaESoma_SemTocarNaBase()
        {
            var b = Base();
            int damage = b.attack.damage;
            float speed = b.moveSpeed;
            var r = Apply(b, Upgrade(Mul(UpgradeStat.Damage, 1.2f)), Upgrade(Add(UpgradeStat.MaxHealth, 25f)),
                Upgrade(Mul(UpgradeStat.MoveSpeed, 1.12f)));

            Assert.AreEqual(Mathf.RoundToInt(damage * 1.2f), r.attack.damage);
            Assert.AreEqual(b.maxHealth + 25, r.maxHealth);
            Assert.AreEqual(speed * 1.12f, r.moveSpeed, 1e-4f);
            Assert.AreEqual(damage, b.attack.damage, "o asset de base não pode mudar");
            Assert.AreEqual(speed, b.moveSpeed);
        }

        [Test]
        public void Apply_SemMelhorias_DaCopiaIgual()
        {
            var b = Base();
            var r = Apply(b);
            Assert.AreNotSame(b, r);
            Assert.AreEqual(b.maxHealth, r.maxHealth);
            Assert.AreEqual(b.attack.timing.recovery, r.attack.timing.recovery);
        }

        [Test]
        public void Apply_Acumula_NaOrdem()
        {
            var b = Base();
            var up = Upgrade(Mul(UpgradeStat.DodgeCooldown, 0.5f));
            var r = Apply(b, up, Upgrade(Add(UpgradeStat.DodgeCooldown, 0.1f)));
            Assert.AreEqual(b.dodgeCooldown * 0.5f + 0.1f, r.dodgeCooldown, 1e-4f);
        }

        [Test]
        public void Apply_LimitaValoresAbsurdos()
        {
            var b = Base();
            var r = Apply(b, Upgrade(Add(UpgradeStat.MaxHealth, -10000f), Mul(UpgradeStat.AttackRecovery, 0f),
                Mul(UpgradeStat.DodgeCooldown, 0f), Add(UpgradeStat.ArcDegrees, 1000f),
                Add(UpgradeStat.DodgeInvulnerable, 10f)));
            Assert.AreEqual(1, r.maxHealth);
            Assert.Greater(r.attack.timing.recovery, 0f);
            Assert.GreaterOrEqual(r.dodgeCooldown, 0.05f);
            Assert.AreEqual(360f, r.attack.arcDegrees);
            Assert.LessOrEqual(r.dodgeInvulnerable, r.dodgeDuration);
        }

        [Test]
        public void Draw_DaOpcoesDiferentes_SemAsJaPegas()
        {
            var all = new List<UpgradeData>();
            for (int i = 0; i < 6; i++) all.Add(Upgrade());
            var taken = new List<UpgradeData> { all[0], all[1] };

            for (int seed = 0; seed < 50; seed++)
            {
                var offers = UpgradeMath.Draw(all, taken, 3, new System.Random(seed));
                Assert.AreEqual(3, offers.Count);
                CollectionAssert.AllItemsAreUnique(offers);
                CollectionAssert.DoesNotContain(offers, all[0]);
                CollectionAssert.DoesNotContain(offers, all[1]);
            }
        }

        [Test]
        public void Draw_ComPoucasSobrando_DaSoAsQueRestam()
        {
            var all = new List<UpgradeData> { Upgrade(), Upgrade() };
            Assert.AreEqual(1, UpgradeMath.Draw(all, new[] { all[0] }, 3, new System.Random(1)).Count);
            Assert.AreEqual(0, UpgradeMath.Draw(all, all, 3, new System.Random(1)).Count);
        }

        [Test]
        public void Draw_MesmaSemente_MesmasOpcoes()
        {
            var all = new List<UpgradeData>();
            for (int i = 0; i < 10; i++) all.Add(Upgrade());
            CollectionAssert.AreEqual(UpgradeMath.Draw(all, null, 3, new System.Random(42)),
                UpgradeMath.Draw(all, null, 3, new System.Random(42)));
        }

        [Test]
        public void RunState_MelhoriasZeramNaReimpressao()
        {
            RunState.NewRun(new LastResort.Core.SectorPlan(1, 5), 7);
            RunState.AddUpgrade(Upgrade());
            RunState.Advance(80);
            Assert.AreEqual(1, RunState.Upgrades.Count, "a melhoria vale nas salas seguintes");
            RunState.Reprint();
            Assert.AreEqual(0, RunState.Upgrades.Count, "a reimpressão zera as melhorias");
        }

        [Test]
        public void Catalogo_TemVinteMelhoriasValidas()
        {
            var catalog = UpgradeCatalogDefaults.Build();
            created.AddRange(catalog);
            Assert.AreEqual(20, catalog.Count);
            var names = new HashSet<string>();
            var b = Base();
            foreach (var u in catalog)
            {
                Assert.IsNotEmpty(u.displayName);
                Assert.IsNotEmpty(u.description);
                Assert.IsNotEmpty(u.modifiers);
                Assert.IsTrue(names.Add(u.displayName), "nome repetido: " + u.displayName);
                var r = Apply(b, u);
                Assert.Greater(r.maxHealth, 0);
            }
        }
    }
}
