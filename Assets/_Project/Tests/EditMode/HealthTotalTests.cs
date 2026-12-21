using System.Collections.Generic;
using System.Reflection;
using LastResort.Combat;
using LastResort.Data;
using LastResort.Hud;
using LastResort.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastResort.Tests
{
    /// <summary>
    /// Fatia 4.10b: o total de vida da HUD tem uma fonte só (<c>Combatant.Health.Max</c>) e ela não muda sozinha: a vida de
    /// teste (400) entra na base e as melhorias, o pacto e o corpo somam por cima, sem a atual passar do máximo.
    /// </summary>
    public class HealthTotalTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Clean()
        {
            LogAssert.ignoreFailingMessages = false;
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        UpgradeData Upgrade(params UpgradeModifier[] mods)
        {
            var u = ScriptableObject.CreateInstance<UpgradeData>();
            u.modifiers = mods;
            created.Add(u);
            return u;
        }

        static UpgradeModifier AddHealth(float v) => new UpgradeModifier(UpgradeStat.MaxHealth, UpgradeOperation.Add, v);

        PlayerController Player(out PlayerTuning asset)
        {
            // O jogador troca cópias com Destroy, que em EditMode só avisa no log (o jogo roda em PlayMode); o teste olha os números.
            LogAssert.ignoreFailingMessages = true;
            asset = ScriptableObject.CreateInstance<PlayerTuning>();
            created.Add(asset);
            var go = new GameObject("jogador-teste");
            created.Add(go);
            var player = go.AddComponent<PlayerController>();
            typeof(PlayerController).GetField("tuning", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(player, asset);
            // Em EditMode o Unity não chama Awake sozinho: chama-se o mesmo que o jogo chama ao criar o jogador.
            typeof(PlayerController).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(player, null);
            return player;
        }

        [Test]
        public void TestHealthSurvivesPickingAnUpgrade_RegressionOfTheShiftingTotal()
        {
            var player = Player(out var asset);
            player.SetBaseHealth(400);
            Assert.AreEqual(400, player.Combatant.Health.Max);
            Assert.AreEqual(400, player.Combatant.Health.Current);

            // Antes do conserto: escolher uma melhoria refazia o máximo a partir do asset (100 + 10 = 110) e a HUD mostrava "/ 110".
            player.ApplyUpgrades(new List<UpgradeData> { Upgrade(AddHealth(10f)) });
            Assert.AreEqual(410, player.Combatant.Health.Max, "o 400 de teste é a base; a melhoria soma por cima");
            Assert.AreEqual(410, player.Combatant.Health.Current, "ganho de máximo entra também na atual");
            Assert.AreEqual(HudText.HealthMax(410), HudText.HealthMax(player.Combatant.Health.Max), "a HUD lê esse mesmo valor");
        }

        [Test]
        public void BodyUpgradesAndPactStackOnTheTestBase_AndTheFloorHolds()
        {
            var player = Player(out var asset);
            player.ApplyBody(new[] { AddHealth(20f) });
            player.SetBaseHealth(400);
            Assert.AreEqual(420, player.Combatant.Health.Max);

            player.ApplyUpgrades(new List<UpgradeData> { Upgrade(AddHealth(-30f)) }); // pacto
            Assert.AreEqual(390, player.Combatant.Health.Max);

            player.ApplyUpgrades(new List<UpgradeData> { Upgrade(AddHealth(-100000f)) });
            Assert.AreEqual(asset.upgradeHealthFloor, player.Combatant.Health.Max, "piso de 50 da tentativa");
        }

        [Test]
        public void CurrentNeverExceedsMax_WhenAPactLowersTheMax()
        {
            var player = Player(out _);
            player.SetBaseHealth(400);
            player.ApplyUpgrades(new List<UpgradeData> { Upgrade(AddHealth(-350f)) });
            var h = player.Combatant.Health;
            Assert.AreEqual(50, h.Max);
            Assert.LessOrEqual(h.Current, h.Max);
            h.SetCurrent(9999);
            Assert.AreEqual(h.Max, h.Current);
        }

        [Test]
        public void WithoutTestShortcutTheMaxIsTheAssetPlusUpgrades()
        {
            var player = Player(out var asset);
            Assert.AreEqual(asset.maxHealth, player.Combatant.Health.Max);
            player.ApplyUpgrades(new List<UpgradeData> { Upgrade(AddHealth(10f)) });
            Assert.AreEqual(asset.maxHealth + 10, player.Combatant.Health.Max);
            player.SetBaseHealth(0); // volta ao asset
            Assert.AreEqual(asset.maxHealth + 10, player.Combatant.Health.Max);
        }

        [Test]
        public void ApplyBodyWithHealth_NullWithoutBodyOrOverride_AndKeepsBodyGainOnTop()
        {
            var asset = ScriptableObject.CreateInstance<PlayerTuning>();
            created.Add(asset);
            Assert.IsNull(UpgradeMath.ApplyBodyWithHealth(asset, null, 0));
            var t = UpgradeMath.ApplyBodyWithHealth(asset, new[] { AddHealth(15f) }, 400);
            created.Add(t);
            Assert.AreEqual(415, t.maxHealth);
        }
    }
}
