using LastResort.Core;
using LastResort.Hud;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>O cano que voa do chão até a mão, os tempos da recusa e o lugar do aviso na tela.</summary>
    public sealed class QuickPickTests
    {
        [Test]
        public void PipeFliesToTheHandInTheAgreedTime()
        {
            Assert.That(WeaponFlight.Seconds, Is.InRange(0.10f, 0.15f));
            Assert.That(WeaponFlight.Arrived(0f), Is.False);
            Assert.That(WeaponFlight.Arrived(WeaponFlight.Seconds), Is.True);
            Vector3 floor = new Vector3(3f, 0.05f, -2f), hand = new Vector3(3.4f, 0.9f, -1.6f);
            Assert.That(Vector3.Distance(WeaponFlight.Position(floor, hand, 0f), floor), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(WeaponFlight.Position(floor, hand, 1f), hand), Is.LessThan(0.001f));
        }

        [TestCase(1f / 30f)]
        [TestCase(1f / 60f)]
        [TestCase(1f / 144f)]
        public void PipeIsSeenOnTheWayAtAnyFrameRate(float frame)
        {
            Vector3 floor = Vector3.zero, hand = new Vector3(0.4f, 0.9f, 0.3f), last = floor;
            int seen = 0;
            for (float age = frame; !WeaponFlight.Arrived(age); age += frame)
            {
                Vector3 now = WeaponFlight.Position(floor, hand, WeaponFlight.Progress(age));
                Assert.That(now.y, Is.GreaterThan(last.y));
                last = now;
                seen++;
            }
            Assert.That(seen, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void WeaponReadsBeforeItAccusesAndThenPushesTheHandAway()
        {
            Assert.That(RefusalBeat.Scan(0f), Is.LessThan(0f), "Não lê antes de a mão chegar");
            Assert.That(RefusalBeat.Scan((RefusalBeat.TouchAt + RefusalBeat.AccuseAt) / 2f), Is.EqualTo(0.5f).Within(0.01f));
            Assert.That(RefusalBeat.Scan(RefusalBeat.AccuseAt), Is.LessThan(0f), "Parou de ler ao acusar");
            Assert.That(RefusalBeat.Push(RefusalBeat.AccuseAt), Is.EqualTo(0f));
            Assert.That(RefusalBeat.Push(RefusalBeat.Seconds), Is.EqualTo(1f));
            Assert.That(RefusalBeat.ArmWeight(RefusalBeat.AccuseAt), Is.GreaterThan(0.95f));
            Assert.That(RefusalBeat.ArmWeight(RefusalBeat.Seconds), Is.LessThan(0.05f));
        }

        [TestCase(1920f, 1080f)]
        [TestCase(1920f, 1200f)]
        [TestCase(1440f, 1080f)]
        [TestCase(2520f, 1080f)]
        public void NoticeStaysOnScreenAndOffTheWeapon(float width, float height)
        {
            var canvas = new Vector2(width, height);
            for (int x = 0; x <= 10; x++)
                for (int y = 0; y <= 10; y++)
                    foreach (Vector2 beside in new[] { new Vector2(90f, 0f), new Vector2(-90f, 0f), new Vector2(0f, 90f), new Vector2(0f, -90f) })
                    {
                        var weapon = new Vector2(Mathf.Lerp(40f, width - 40f, x / 10f), Mathf.Lerp(40f, height - 40f, y / 10f));
                        var area = RefusalSpot.Candidate(canvas, weapon, RefusalSpot.Choose(canvas, weapon, weapon + beside, _ => true, -1));
                        Assert.That(area.xMin >= 0f && area.yMin >= 0f && area.xMax <= width && area.yMax <= height, $"Fora da tela com a arma em {weapon}: {area}");
                        Assert.That(area.Overlaps(RefusalSpot.WeaponArea(weapon)), Is.False, $"Em cima da arma em {weapon}: {area}");
                    }
        }

        /// <summary>Num canto da sala o chão acaba dos dois lados da arma: o aviso prefere o vazio a cobrir quem joga.</summary>
        [Test]
        public void NoticeInACornerNeverCoversThePlayer()
        {
            var canvas = new Vector2(1920f, 1080f);
            var weapon = new Vector2(960f, 540f);
            foreach (float sideX in new[] { 1f, -1f })
                foreach (float sideY in new[] { 1f, -1f })
                    foreach (Vector2 step in new[] { new Vector2(0f, 90f), new Vector2(60f, 60f), new Vector2(110f, 40f), new Vector2(110f, 0f) })
                    {
                        var self = weapon + new Vector2(step.x * sideX, step.y * sideY);
                        bool OnFloor(Vector2 p) => (p.x - weapon.x) * sideX > -60f && (p.y - weapon.y) * sideY > -60f;
                        var area = RefusalSpot.Candidate(canvas, weapon, RefusalSpot.Choose(canvas, weapon, self, OnFloor, -1));
                        Assert.That(area.Overlaps(RefusalSpot.BodyArea(self)), Is.False, $"Em cima do jogador em {self}: {area}");
                        Assert.That(area.Overlaps(RefusalSpot.WeaponArea(weapon)), Is.False, $"Em cima da arma: {area}");
                    }
        }

        [Test]
        public void NoticePrefersTheFloorToTheWallLight()
        {
            var canvas = new Vector2(1920f, 1080f);
            foreach (float floorEdge in new[] { 500f, 580f, 1000f })
                foreach (bool above in new[] { true, false })
                {
                    var weapon = new Vector2(960f, 540f);
                    bool OnFloor(Vector2 p) => above ? p.y > Mathf.Min(floorEdge, 500f) : p.y < Mathf.Max(floorEdge, 580f);
                    var area = RefusalSpot.Candidate(canvas, weapon, RefusalSpot.Choose(canvas, weapon, weapon, OnFloor, -1));
                    foreach (var corner in new[] { area.min, area.max, new Vector2(area.xMin, area.yMax), new Vector2(area.xMax, area.yMin) })
                        Assert.That(OnFloor(corner), Is.True, $"Canto do aviso fora do chão: {area}");
                }
        }
    }
}
