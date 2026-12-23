using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Style;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>A arma por dados: a lâmina do jogo normal passa por ela sem mudar nada, e os punhos levam corpo, melhorias e sequência.</summary>
    public class WeaponTests
    {
        PlayerTuning blade;
        WeaponData fists, pipe;
        List<UpgradeData> cards;

        [SetUp]
        public void Load()
        {
            blade = AssetDatabase.LoadAssetAtPath<PlayerTuning>("Assets/_Project/Dados/AjustesJogador.asset");
            fists = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Project/Dados/Armas/Punhos.asset");
            pipe = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Project/Dados/Armas/Cano.asset");
            cards = AssetDatabase.FindAssets("t:UpgradeData", new[] { "Assets/_Project/Dados/Melhorias" })
                .Select(g => AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(g))).ToList();
        }

        static readonly UpgradeModifier[] Body =
        {
            new UpgradeModifier(UpgradeStat.Damage, UpgradeOperation.Add, 4f), new UpgradeModifier(UpgradeStat.Reach, UpgradeOperation.Add, 0.2f),
            new UpgradeModifier(UpgradeStat.AttackRecovery, UpgradeOperation.Multiply, 0.94f), new UpgradeModifier(UpgradeStat.Knockback, UpgradeOperation.Multiply, 1.08f),
        };

        static string Json(PlayerTuning t) => JsonUtility.ToJson(t);

        [Test]
        public void TheBladeGoesThroughTheSameDoorUnchanged()
        {
            using var loadout = new WeaponLoadout(blade);
            Assert.AreSame(blade, loadout.Current(0), "sem melhorias a lâmina é o próprio asset");
            Assert.AreEqual((1, blade.weaponName, WeaponIcon.Blade, blade.inputBuffer), (loadout.Count, loadout.Name, loadout.Icon, loadout.AttackBuffer(0)));
            Assert.IsNull(loadout.Clip(0));
            Assert.IsFalse(loadout.LungeOnImpact(0) || loadout.VisualFollowsStrike);
            Assert.AreEqual(1f, loadout.LinkAt(0), "não emenda");
            foreach (var set in cards.Select(c => new List<UpgradeData> { c }).Append(cards))
            {
                loadout.SetBody(Body, 0);
                loadout.SetUpgrades(set);
                var bodyOnly = UpgradeMath.ApplyBodyWithHealth(blade, Body, 0);
                var direct = UpgradeMath.Apply(bodyOnly, set);
                Assert.AreEqual(Json(direct), Json(loadout.Current(0)), set[0].name);
                Object.DestroyImmediate(direct);
                Object.DestroyImmediate(bodyOnly);
            }
        }

        [TestCase("Punhos"), TestCase("Cano")]
        public void EveryUpgradeChangesEveryStrikeAsItChangesTheBlade(string weapon)
        {
            using var loadout = new WeaponLoadout(blade, weapon == "Cano" ? pipe : fists);
            var before = Enumerable.Range(0, loadout.Count).Select(i => loadout.Current(i).attack).ToArray();
            foreach (var card in cards)
            {
                loadout.SetUpgrades(new[] { card });
                for (int i = 0; i < loadout.Count; i++)
                {
                    MeleeAttackData was = before[i], now = loadout.Current(i).attack;
                    foreach (var m in card.modifiers)
                    {
                        string where = card.name + " no " + loadout.Clip(i) + " (" + m.stat + ")";
                        float Want(float v) => m.operation == UpgradeOperation.Multiply ? v * m.value : v + m.value;
                        switch (m.stat)
                        {
                            case UpgradeStat.Damage: Assert.AreEqual(Want(was.damage), now.damage, 0.51f, where); Assert.AreNotEqual(was.damage, now.damage, where); break;
                            case UpgradeStat.Reach: Assert.AreEqual(Want(was.reach), now.reach, 1e-4f, where); break;
                            case UpgradeStat.Radius: Assert.AreEqual(Want(was.radius), now.radius, 1e-4f, where); break;
                            case UpgradeStat.ArcDegrees: Assert.AreEqual(Mathf.Min(360f, Want(was.arcDegrees)), now.arcDegrees, 1e-3f, where); break;
                            case UpgradeStat.AttackWindup: Assert.AreEqual(Want(was.timing.windup), now.timing.windup, 1e-4f, where); break;
                            case UpgradeStat.AttackActive: Assert.AreEqual(Want(was.timing.active), now.timing.active, 1e-4f, where); break;
                            case UpgradeStat.AttackRecovery: Assert.AreEqual(Want(was.timing.recovery), now.timing.recovery, 1e-4f, where); break;
                            case UpgradeStat.Knockback: Assert.AreEqual(Want(was.knockback), now.knockback, 1e-3f, where); break;
                            case UpgradeStat.Lunge: Assert.AreEqual(Want(was.lungeDistance), now.lungeDistance, 1e-4f, where); break;
                        }
                    }
                }
            }
        }

        [Test]
        public void ChangingWeaponsKeepsTheBodyAndNeverTouchesTheAssets()
        {
            string bladeBefore = Json(blade), fistsBefore = JsonUtility.ToJson(fists);
            using var loadout = new WeaponLoadout(blade, fists);
            loadout.SetBody(Body, 400);
            loadout.SetUpgrades(cards);
            loadout.Take(null);
            Assert.AreEqual(blade.attack.damage + 4, loadout.Base(0).attack.damage);
            loadout.Take(fists);
            Assert.AreEqual(3, loadout.Count);
            for (int i = 0; i < 3; i++) Assert.AreEqual(fists.strikes[i].attack.damage + 4, loadout.Base(i).attack.damage, "corpo no golpe " + i);
            loadout.Take(pipe);
            for (int i = 0; i < loadout.Count; i++) Assert.AreEqual(pipe.strikes[i].attack.damage + 4, loadout.Base(i).attack.damage, "corpo no golpe do cano " + i);
            loadout.Take(fists);
            Assert.AreEqual(400, loadout.Base(0).maxHealth);
            Assert.AreEqual("Punhos", loadout.Name);
            Assert.AreEqual(1f, loadout.LinkAt(2), "o último soco vai até o fim");
            Assert.AreEqual(bladeBefore, Json(blade));
            Assert.AreEqual(fistsBefore, JsonUtility.ToJson(fists));
        }

        [Test]
        public void ThePunchesMatchTheDamagePerSecondOfTheBlade()
        {
            float cycle = 0f, damage = 0f;
            for (int i = 0; i < fists.strikes.Length; i++)
            {
                var s = fists.strikes[i];
                cycle += s.attack.timing.windup + s.attack.timing.active + s.attack.timing.recovery * (i + 1 < fists.strikes.Length ? s.linkAt : 1f);
                damage += s.attack.damage;
            }
            float now = blade.attack.damage / (blade.attack.timing.windup + blade.attack.timing.active + blade.attack.timing.recovery);
            Assert.AreEqual(now, damage / cycle, now * 0.1f);
            MeleeAttackData first = fists.strikes[0].attack, last = fists.strikes[2].attack;
            Assert.Greater(last.damage, first.damage);
            Assert.Greater(last.knockback, first.knockback);
            Assert.Greater(last.timing.recovery, first.timing.recovery);
            foreach (var s in fists.strikes) Assert.That(s.attack.reach + s.attack.radius + s.attack.lungeDistance, Is.InRange(1.1f, 1.5f), s.clip);
        }

        [Test]
        public void EveryStrikeHasItsClipAndClockInTheModel()
        {
            var kit = Resources.Load<ArtProofKit>("ProvaArte");
            Assert.AreSame(fists, kit.weapon);
            var controller = (AnimatorController)kit.player.GetComponent<Animator>().runtimeAnimatorController;
            foreach (var s in fists.strikes)
            {
                var state = controller.layers[0].stateMachine.states.Single(x => x.state.name == s.clip).state;
                Assert.IsTrue(state.timeParameterActive);
                Assert.AreEqual(CharacterAnimator.StrikeParameter(s.clip), state.timeParameter);
                Assert.IsTrue(controller.parameters.Any(p => p.name == state.timeParameter), s.clip);
            }
        }
    }
}
