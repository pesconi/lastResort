using System.IO;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Feedback;
using LastResort.Room;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Número de dano na tela (4.11): arredondamento, tipos e estilos, opções gravadas, pool e cura.</summary>
    public sealed class DamageNumberTests
    {
        string folder, previousOverride;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "LastResortTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            previousOverride = Persistence.FolderOverride;
            Persistence.FolderOverride = folder;
            AudioService.ReloadOptions();
            DisplayOptions.Reload();
        }

        [TearDown]
        public void TearDown()
        {
            Persistence.FolderOverride = previousOverride;
            AudioService.ReloadOptions();
            DisplayOptions.Reload();
            try { Directory.Delete(folder, true); } catch (System.Exception) { }
        }

        [TestCase(0f, 0)]
        [TestCase(-3f, 0)]
        [TestCase(0.2f, 1)]
        [TestCase(0.49f, 1)]
        [TestCase(0.5f, 1)]
        [TestCase(1.4f, 1)]
        [TestCase(1.5f, 2)]
        [TestCase(2.5f, 3)]
        [TestCase(24.6f, 25)]
        [TestCase(25f, 25)]
        [TestCase(56f, 56)]
        public void Round_InteiroMaisProximo_ComMinimoDeUmQuandoHouveDano(float value, int expected) =>
            Assert.AreEqual(expected, DamageNumberModel.Round(value));

        [Test]
        public void Round_NaN_NaoMostra() => Assert.AreEqual(0, DamageNumberModel.Round(float.NaN));

        [Test]
        public void Text_CuraTemMais_DanoNaoTemSinal()
        {
            Assert.AreEqual("25", DamageNumberModel.Text(NumberKind.Dealt, 25));
            Assert.AreEqual("12", DamageNumberModel.Text(NumberKind.Taken, 12));
            Assert.AreEqual("+6", DamageNumberModel.Text(NumberKind.Heal, 6));
        }

        [Test]
        public void Tier_AltoEFusao()
        {
            Assert.AreEqual(NumberTier.Normal, DamageNumberModel.Tier(NumberKind.Dealt, DamageNumberModel.HighDealt - 1, false));
            Assert.AreEqual(NumberTier.High, DamageNumberModel.Tier(NumberKind.Dealt, DamageNumberModel.HighDealt, false));
            Assert.AreEqual(NumberTier.Normal, DamageNumberModel.Tier(NumberKind.Taken, DamageNumberModel.HighTaken - 1, false));
            Assert.AreEqual(NumberTier.High, DamageNumberModel.Tier(NumberKind.Taken, DamageNumberModel.HighTaken, false));
            Assert.AreEqual(NumberTier.Fusion, DamageNumberModel.Tier(NumberKind.Dealt, 5, true));
            Assert.AreEqual(NumberTier.Normal, DamageNumberModel.Tier(NumberKind.Taken, 5, true), "fusão só vale para o dano causado");
            Assert.AreEqual(NumberTier.Normal, DamageNumberModel.Tier(NumberKind.Heal, 200, false));
        }

        [Test]
        public void Style_CadaTipoTemSuaCor()
        {
            var taken = DamageNumberModel.Style(NumberKind.Taken, NumberLayer.Life, NumberTier.Normal);
            Assert.Greater(taken.color.r, 0.8f);
            Assert.Less(taken.color.g, 0.4f);
            var dealt = DamageNumberModel.Style(NumberKind.Dealt, NumberLayer.Life, NumberTier.Normal);
            Assert.Greater(dealt.color.g, 0.9f);
            var heal = DamageNumberModel.Style(NumberKind.Heal, NumberLayer.Life, NumberTier.Normal);
            Assert.Greater(heal.color.g, heal.color.r);
            var gold = DamageNumberModel.Style(NumberKind.Dealt, NumberLayer.Life, NumberTier.Fusion);
            Assert.Greater(gold.color.r, gold.color.b + 0.4f);
        }

        [Test]
        public void Style_AltoEMaiorQueComum_ECurtoAcimaDeMeioSegundo()
        {
            foreach (var kind in new[] { NumberKind.Taken, NumberKind.Dealt })
            {
                var normal = DamageNumberModel.Style(kind, NumberLayer.Life, NumberTier.Normal);
                var high = DamageNumberModel.Style(kind, NumberLayer.Life, NumberTier.High);
                Assert.Greater(high.scale, normal.scale);
                Assert.That(normal.duration, Is.InRange(0.6f, 0.9f));
                Assert.That(high.duration, Is.InRange(0.6f, 0.95f));
            }
        }

        [Test]
        public void Style_ArmaduraTemEstiloProprio_DiferenteDaVida()
        {
            var life = DamageNumberModel.Style(NumberKind.Dealt, NumberLayer.Life, NumberTier.Normal);
            var armor = DamageNumberModel.Style(NumberKind.Dealt, NumberLayer.Armor, NumberTier.Normal);
            Assert.AreNotEqual(life.color, armor.color);
            Assert.Greater(armor.color.b, armor.color.r, "armadura é azul-aço");
        }

        [Test]
        public void ShouldShow_RespeitaCadaOpcao()
        {
            Assert.IsTrue(DamageNumberModel.ShouldShow(NumberKind.Taken, true, false));
            Assert.IsFalse(DamageNumberModel.ShouldShow(NumberKind.Taken, false, true));
            Assert.IsTrue(DamageNumberModel.ShouldShow(NumberKind.Dealt, false, true));
            Assert.IsFalse(DamageNumberModel.ShouldShow(NumberKind.Dealt, true, false));
            Assert.IsTrue(DamageNumberModel.ShouldShow(NumberKind.Heal, true, false), "a cura segue o tomado");
            Assert.IsFalse(DamageNumberModel.ShouldShow(NumberKind.Heal, false, true));
        }

        [Test]
        public void Jitter_DeterministicoELimitado()
        {
            Assert.AreEqual(DamageNumberModel.Jitter(7), DamageNumberModel.Jitter(7));
            bool different = false;
            for (int i = 1; i < 50; i++)
            {
                var j = DamageNumberModel.Jitter(i, 26f);
                Assert.LessOrEqual(Mathf.Abs(j.x), 26f + 1e-3f);
                Assert.LessOrEqual(Mathf.Abs(j.y), 26f * 0.6f + 1e-3f);
                if (j != DamageNumberModel.Jitter(i + 1, 26f)) different = true;
            }
            Assert.IsTrue(different, "sementes diferentes devem espalhar");
        }

        [Test]
        public void Slots_TetoFixo_ReusaOMaisAntigo()
        {
            var slots = new NumberSlots(4);
            for (int i = 0; i < 4; i++) Assert.AreEqual(i, slots.Acquire(i * 0.01f, 1f));
            Assert.AreEqual(4, slots.Alive(0.05f));
            Assert.AreEqual(0, slots.Acquire(0.1f, 1f), "cheio: cede a vaga do mais antigo");
            Assert.AreEqual(4, slots.Alive(0.1f), "nunca passa da capacidade");
            for (int i = 0; i < 100; i++) slots.Acquire(0.2f, 1f);
            Assert.AreEqual(4, slots.Alive(0.2f));
            Assert.AreEqual(0, slots.Alive(5f), "tudo expira");
        }

        [Test]
        public void Slots_TetoDoJogoEOModelo() =>
            Assert.AreEqual(DamageNumberModel.MaxAlive, new NumberSlots(DamageNumberModel.MaxAlive).Capacity);

        // ---- opções

        [Test]
        public void Opcoes_Padrao_LigadoNosDois()
        {
            Assert.IsTrue(DisplayOptions.ShowTaken);
            Assert.IsTrue(DisplayOptions.ShowDealt);
        }

        [Test]
        public void Opcoes_GravamELem_EmPastaDeTeste()
        {
            Assert.IsTrue(DisplayOptions.SetShowDealt(false));
            Assert.IsTrue(File.Exists(Path.Combine(folder, OptionsStore.FileName)));
            DisplayOptions.Reload();
            Assert.IsFalse(DisplayOptions.ShowDealt);
            Assert.IsTrue(DisplayOptions.ShowTaken);
            DisplayOptions.SetShowTaken(false);
            DisplayOptions.SetShowDealt(true);
            DisplayOptions.Reload();
            Assert.IsFalse(DisplayOptions.ShowTaken);
            Assert.IsTrue(DisplayOptions.ShowDealt);
        }

        [Test]
        public void Opcoes_GravarOVolumeNaoApagaAsOpcoesDeTela()
        {
            string path = Path.Combine(folder, OptionsStore.FileName);
            OptionsStore.Save(path, new OptionsStore.Options(0.7f, false, true));
            Assert.IsTrue(OptionsStore.SaveVolume(path, 0.2f));
            var loaded = OptionsStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(0.2f, loaded.masterVolume, 1e-6f);
            Assert.IsFalse(loaded.showDamageTaken);
            Assert.IsTrue(loaded.showDamageDealt);
        }

        [Test]
        public void Opcoes_ArquivoAntigoSemOsCampos_ValeLigado()
        {
            string path = Path.Combine(folder, OptionsStore.FileName);
            File.WriteAllText(path, "{\"version\":1,\"masterVolume\":0.4}");
            var loaded = OptionsStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Loaded, status);
            Assert.AreEqual(0.4f, loaded.masterVolume, 1e-6f);
            Assert.IsTrue(loaded.showDamageTaken);
            Assert.IsTrue(loaded.showDamageDealt);
        }

        [Test]
        public void Opcoes_Quebrado_DaPadraoLigado()
        {
            string path = Path.Combine(folder, OptionsStore.FileName);
            File.WriteAllText(path, "{ não é json");
            var loaded = OptionsStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Corrupted, status);
            Assert.IsTrue(loaded.showDamageTaken && loaded.showDamageDealt);
        }

        // ---- cura e sabor do golpe

        [Test]
        public void Cura_AvisaSoOQueDeFatoCurou_ELimitaNoMaximo()
        {
            var go = new GameObject("c", typeof(Combatant));
            try
            {
                var c = go.GetComponent<Combatant>();
                c.Initialize(100, 0f);
                int heard = 0, count = 0;
                void On(Combatant who, int amount) { heard += amount; count++; }
                Combatant.AnyHeal += On;
                try
                {
                    Assert.AreEqual(0, c.Heal(10), "vida cheia: nada a curar");
                    c.Health.Apply(30);
                    Assert.AreEqual(10, c.Heal(10));
                    Assert.AreEqual(20, c.Heal(500), "limitada ao máximo");
                    Assert.AreEqual(30, heard);
                    Assert.AreEqual(2, count);
                    Assert.AreEqual(100, c.Health.Current);
                }
                finally { Combatant.AnyHeal -= On; }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Golpe_SaborPadraoENormal_ENaoMudaODano()
        {
            var plain = new HitInfo(Team.Player, 25, Vector3.forward, 1f, "x");
            var fusion = new HitInfo(Team.Player, 25, Vector3.forward, 1f, "x", HitFlavor.Fusion);
            Assert.AreEqual(HitFlavor.Normal, plain.flavor);
            Assert.AreEqual(HitFlavor.Fusion, fusion.flavor);
            Assert.AreEqual(plain.damage, fusion.damage);
        }
    }
}
