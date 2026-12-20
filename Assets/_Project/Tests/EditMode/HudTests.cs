using System.Collections.Generic;
using LastResort.Data;
using LastResort.Hud;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>A HUD nova (fatia 4.3a): textos e valores, posições sem sobreposição, dano recente e falha do final.</summary>
    public class HudTests
    {
        static readonly Vector2Int[] Screens =
        {
            new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080),
        };

        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (var o in created) Object.DestroyImmediate(o);
            created.Clear();
        }

        UpgradeData Upgrade(string name)
        {
            var upgrade = ScriptableObject.CreateInstance<UpgradeData>();
            upgrade.displayName = name;
            created.Add(upgrade);
            return upgrade;
        }

        [Test]
        public void HealthShowsExactCurrentAndMaximum()
        {
            Assert.AreEqual("62", HudText.HealthCurrent(62));
            Assert.AreEqual("0", HudText.HealthCurrent(-3));
            Assert.AreEqual("/ 100", HudText.HealthMax(100));
            Assert.AreEqual("/ 400", HudText.HealthMax(400));
        }

        [Test]
        public void DodgeSaysReadyOnlyWhenRecharged()
        {
            Assert.AreEqual("", HudText.Dodge(0.99f));
            Assert.AreEqual("pronta", HudText.Dodge(1f));
        }

        [Test]
        public void SectorAndBossTexts()
        {
            Assert.AreEqual("SETOR 3 · NÚCLEO", HudText.SectorTitle(3, "Núcleo"));
            Assert.AreEqual("SETOR 2", HudText.SectorTitle(2, ""));
            Assert.AreEqual("SOMBRA ALTA", HudText.BossName("Sombra alta (provisório)"));
            Assert.AreEqual("CHEFE DE SEGURANÇA", HudText.BossName("Chefe de segurança"));
            Assert.AreEqual("CHEFÃO", HudText.BossName(null));
            Assert.AreEqual("Salas limpas: 4    Mortes: 2", HudText.PauseStats(4, 2));
        }

        [Test]
        public void RepeatedUpgradesStackInPickOrder()
        {
            var blade = Upgrade("Lâmina");
            var shield = Upgrade("Escudo");
            var stacks = HudText.Stack(new[] { blade, shield, blade, null, blade });
            Assert.AreEqual(2, stacks.Count);
            Assert.AreSame(blade, stacks[0].Upgrade);
            Assert.AreEqual("III", stacks[0].Badge, "o nível no lugar do ×n (4.3c)");
            Assert.AreSame(shield, stacks[1].Upgrade);
            Assert.AreEqual("", stacks[1].Badge);
            Assert.AreEqual(0, HudText.Stack(null).Count);
        }

        [Test]
        public void PipsFollowTheAttempt()
        {
            // Entrada + 3 salas + chefão.
            CollectionAssert.AreEqual(new[] { RoomPip.Pending, RoomPip.Pending, RoomPip.Pending, RoomPip.Pending }, HudText.Pips(5, 0, true));
            CollectionAssert.AreEqual(new[] { RoomPip.Done, RoomPip.Current, RoomPip.Pending, RoomPip.Pending }, HudText.Pips(5, 2, false));
            CollectionAssert.AreEqual(new[] { RoomPip.Done, RoomPip.Done, RoomPip.Pending, RoomPip.Pending }, HudText.Pips(5, 2, true));
            CollectionAssert.AreEqual(new[] { RoomPip.Done, RoomPip.Done, RoomPip.Done, RoomPip.Current }, HudText.Pips(5, 4, false));
        }

        [Test]
        public void NothingOverlapsOnAnyScreen()
        {
            foreach (var screen in Screens)
                foreach (int upgrades in new[] { 0, 1, 8, 20, 30 })
                {
                    var canvas = HudLayout.CanvasSize(screen.x, screen.y);
                    var areas = new List<(string, Rect)>
                    {
                        ("vida", HudLayout.Health(canvas)), ("arma", HudLayout.Weapon(canvas)), ("setor", HudLayout.Sector(canvas)),
                        ("chefao", HudLayout.Boss(canvas)), ("aviso", HudLayout.Banner(canvas)), ("apoio", HudLayout.SubBanner(canvas)),
                        ("voz", HudLayout.Voice(canvas)),
                    };
                    var column = HudLayout.Upgrades(canvas);
                    int i = 0;
                    foreach (var tile in HudLayout.UpgradeTiles(canvas, upgrades))
                        areas.Add(("melhoria " + i++, new Rect(column.x + tile.x, column.y + tile.y, tile.width, tile.height)));
                    string where = screen.x + "x" + screen.y + " com " + upgrades + " melhorias: ";
                    for (int a = 0; a < areas.Count; a++)
                    {
                        var (name, rect) = areas[a];
                        Assert.IsTrue(rect.xMin >= 0 && rect.yMin >= 0 && rect.xMax <= canvas.x + 0.01f && rect.yMax <= canvas.y + 0.01f, where + name + " saiu da tela: " + rect);
                        for (int b = a + 1; b < areas.Count; b++)
                            Assert.IsFalse(rect.Overlaps(areas[b].Item2), where + name + " cobre " + areas[b].Item1);
                    }
                }
        }

        [Test]
        public void TheMiddleOfTheFightStaysFree()
        {
            foreach (var screen in Screens)
            {
                var canvas = HudLayout.CanvasSize(screen.x, screen.y);
                var middle = new Rect(canvas.x * 0.2f, canvas.y * 0.25f, canvas.x * 0.6f, canvas.y * 0.55f);
                foreach (var area in new[] { HudLayout.Health(canvas), HudLayout.Weapon(canvas), HudLayout.Sector(canvas), HudLayout.Boss(canvas), HudLayout.Voice(canvas), HudLayout.Upgrades(canvas) })
                    Assert.IsFalse(area.Overlaps(middle), screen + ": " + area + " cobre o meio da tela");
            }
        }

        [Test]
        public void ScaleFollowsTheShortSide()
        {
            Assert.AreEqual(2f / 3f, HudLayout.Scale(1280, 720), 0.001f);
            Assert.AreEqual(1f, HudLayout.Scale(2560, 1080), 0.001f);
            Assert.AreEqual(2560f, HudLayout.CanvasSize(2560, 1080).x, 0.1f);
            var screen = HudLayout.ToScreen(new Rect(30, 60, 90, 120), 1280, 720);
            Assert.AreEqual(20f, screen.x, 0.01f);
            Assert.AreEqual(80f, screen.height, 0.01f);
        }

        [Test]
        public void DamageTrailHoldsThenDrainsToTheHealth()
        {
            var trail = new DamageTrail();
            trail.Reset(1f);
            trail.Tick(0.7f, 0.1f);
            Assert.AreEqual(1f, trail.Value, 0.001f, "logo depois do golpe o trecho claro fica onde a vida estava");
            trail.Tick(0.6f, 0.1f);
            Assert.AreEqual(1f, trail.Value, 0.001f, "golpe seguido soma no mesmo trecho");
            for (int i = 0; i < 6; i++) trail.Tick(0.6f, 0.1f);
            Assert.Less(trail.Value, 1f);
            Assert.Greater(trail.Value, 0.6f);
            for (int i = 0; i < 30; i++) trail.Tick(0.6f, 0.1f);
            Assert.AreEqual(0.6f, trail.Value, 0.001f);
            trail.Tick(1f, 0.1f);
            Assert.AreEqual(1f, trail.Value, 0.001f, "vida cheia de novo (outro chefão) zera o trecho");
        }

        [Test]
        public void FailureFlickersAndEndsInvisible()
        {
            HudFailure.At(0f, out float alpha, out float offset);
            Assert.AreEqual(1f, alpha);
            Assert.AreEqual(0f, offset);
            bool shook = false, dimmed = false;
            for (float t = 0.01f; t < HudFailure.Seconds; t += 0.02f)
            {
                HudFailure.At(t, out alpha, out offset);
                shook |= Mathf.Abs(offset) > 4f;
                dimmed |= alpha < 0.2f;
            }
            Assert.IsTrue(shook && dimmed, "a falha treme e pisca");
            HudFailure.At(HudFailure.Seconds, out alpha, out _);
            Assert.AreEqual(0f, alpha);
            Assert.IsTrue(HudFailure.Finished(HudFailure.Seconds));
        }

        [Test]
        public void WeaponHasItsNameFromTheTuning()
        {
            var tuning = ScriptableObject.CreateInstance<PlayerTuning>();
            created.Add(tuning);
            Assert.AreEqual("Lâmina", tuning.weaponName);
        }
    }
}
