using System.Collections.Generic;
using System.Linq;
using LastResort.Data;
using LastResort.Feedback;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Texto do antes e depois, ícones e contagem do efeito das 20 melhorias (entrega 3.7c).</summary>
    public class UpgradeTextTests
    {
        readonly List<Object> created = new List<Object>();
        PlayerTuning baseTuning;
        List<UpgradeData> all;

        [SetUp]
        public void Setup()
        {
            baseTuning = ScriptableObject.CreateInstance<PlayerTuning>();
            all = UpgradeCatalogDefaults.Build();
            created.Add(baseTuning);
            created.AddRange(all);
        }

        [TearDown]
        public void Clean()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        // Conta feita à parte, número a número, sem passar por UpgradeMath: serve de gabarito.
        float Expected(UpgradeStat stat, IEnumerable<UpgradeData> chain)
        {
            float v = UpgradeInfo.Value(baseTuning, stat);
            foreach (var u in chain)
                foreach (var m in u.modifiers.Where(x => x.stat == stat))
                {
                    v = m.operation == UpgradeOperation.Multiply ? v * m.value : v + m.value;
                    if (stat == UpgradeStat.Damage || stat == UpgradeStat.MaxHealth) v = Mathf.RoundToInt(v);
                }
            // O jogo limita a invulnerabilidade à duração da esquiva (0,25 s de base): o texto mostra o valor real.
            if (stat == UpgradeStat.DodgeInvulnerable) v = Mathf.Min(v, Expected(UpgradeStat.DodgeDuration, chain));
            return v;
        }

        [Test]
        public void Antes_e_depois_saem_certos_para_as_20_sem_nada_acumulado()
        {
            Assert.AreEqual(20, all.Count);
            foreach (var up in all)
            {
                var lines = UpgradeInfo.Describe(baseTuning, new UpgradeData[0], up);
                Assert.AreEqual(up.modifiers.Select(m => m.stat).Distinct().Count(), lines.Count, up.name);
                foreach (var line in lines)
                {
                    Assert.AreEqual(UpgradeInfo.Format(line.stat, Expected(line.stat, new UpgradeData[0])), line.before, up.name + " antes");
                    Assert.AreEqual(UpgradeInfo.Format(line.stat, Expected(line.stat, new[] { up })), line.after, up.name + " depois");
                    Assert.AreNotEqual(line.before, line.after, up.name + " precisa mudar o número");
                }
            }
        }

        [Test]
        public void Antes_e_depois_contam_as_melhorias_ja_acumuladas()
        {
            // Acumula 5 melhorias e confere as outras 15 sobre elas (o antes já carrega as 5).
            var taken = new[] { all[0], all[1], all[8], all[15], all[17] }; // Lâmina, Passo, Alcance, Fúria, Ágil
            foreach (var up in all.Except(taken))
            {
                var lines = UpgradeInfo.Describe(baseTuning, taken, up);
                foreach (var line in lines)
                {
                    Assert.AreEqual(UpgradeInfo.Format(line.stat, Expected(line.stat, taken)), line.before, up.name + " antes acumulado");
                    Assert.AreEqual(UpgradeInfo.Format(line.stat, Expected(line.stat, taken.Concat(new[] { up }))), line.after, up.name + " depois acumulado");
                }
            }
            // Dano depois de Lâmina (x1,2), Fúria (x1,45) e Ágil (x0,9): o antes da Pesado é o dano já acumulado, não o de base.
            var pesado = all.First(u => u.name == "Pesado");
            var dano = UpgradeInfo.Describe(baseTuning, taken, pesado).First(l => l.stat == UpgradeStat.Damage);
            Assert.AreNotEqual(UpgradeInfo.Format(UpgradeStat.Damage, baseTuning.attack.damage), dano.before);
        }

        [Test]
        public void Troca_marca_o_lado_bom_e_o_ruim()
        {
            var furia = all.First(u => u.name == "FuriaDeVidro");
            var lines = UpgradeInfo.Describe(baseTuning, null, furia);
            Assert.IsTrue(lines.First(l => l.stat == UpgradeStat.Damage).better);
            Assert.IsFalse(lines.First(l => l.stat == UpgradeStat.MaxHealth).better);
            var reflexo = all.First(u => u.name == "Reflexo");
            Assert.IsTrue(UpgradeInfo.Describe(baseTuning, null, reflexo)[0].better, "recarga menor é melhor");
        }

        [Test]
        public void Describe_nao_altera_a_base_nem_vaza_copias()
        {
            float damage = baseTuning.attack.damage;
            var before = Resources.FindObjectsOfTypeAll<PlayerTuning>().Length;
            foreach (var up in all) UpgradeInfo.Describe(baseTuning, null, up);
            Assert.AreEqual(damage, baseTuning.attack.damage);
            Assert.AreEqual(before, Resources.FindObjectsOfTypeAll<PlayerTuning>().Length);
        }

        [Test]
        public void As_20_melhorias_tem_icone_desenhado_e_categoria()
        {
            foreach (var up in all)
            {
                var icon = UpgradeIcons.For(up);
                Assert.NotNull(icon, up.name);
                Assert.Greater(UpgradeIcons.LitPixels(icon), 60, up.name + ": ícone quase vazio");
            }
            Assert.AreEqual(UpgradeCategory.Dodge, UpgradeInfo.CategoryOf(all.First(u => u.name == "Reflexo")));
            Assert.AreEqual(UpgradeCategory.Body, UpgradeInfo.CategoryOf(all.First(u => u.name == "PassoLeve")));
            Assert.AreEqual(UpgradeCategory.Attack, UpgradeInfo.CategoryOf(all.First(u => u.name == "LaminaAfiada")));
        }

        [Test]
        public void Efeito_conta_so_o_que_melhora()
        {
            UpgradeEffects.Count(new[] { all.First(u => u.name == "FuriaDeVidro") }, out int a, out int d, out int b);
            Assert.AreEqual((1, 0, 0), (a, d, b), "o −20 de vida da Fúria não conta como efeito de corpo");
            UpgradeEffects.Count(all, out a, out d, out b);
            Assert.Greater(a, 0); Assert.Greater(d, 0); Assert.Greater(b, 0);
            UpgradeEffects.Count(new UpgradeData[0], out a, out d, out b);
            Assert.AreEqual((0, 0, 0), (a, d, b));
        }

        [Test]
        public void Cores_do_efeito_ficam_longe_do_laranja_e_do_vermelho_dos_avisos()
        {
            foreach (var c in new[] { UpgradeInfo.AttackColor, UpgradeInfo.DodgeColor, UpgradeInfo.BodyColor })
            {
                Color.RGBToHSV(c, out float h, out _, out _);
                Assert.IsTrue(h > 0.2f && h < 0.9f, "matiz " + h + " perto do laranja/vermelho");
            }
        }
    }
}
