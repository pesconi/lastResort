using LastResort.Core;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Setas na borda da tela para o perigo fora do quadro (Arte A2a).</summary>
    public class EdgeMarkTests
    {
        static readonly Vector2 Half = new Vector2(11.5f, 6.5f);

        [Test]
        public void ShotFromOutsideIsMarkedWhereItEnters()
        {
            Assert.IsTrue(EdgeMarkModel.Enters(new Vector2(13.5f, 2f), new Vector2(-10f, 0f), Half, out var entry));
            Assert.AreEqual(11.5f, entry.x, 1e-3f);
            Assert.AreEqual(2f, entry.y, 1e-3f);
        }

        [TestCase(0f, 0f, 10f, 0f, TestName = "já está na tela")]
        [TestCase(13f, 0f, 10f, 0f, TestName = "vai embora")]
        [TestCase(13f, 0f, 0f, 10f, TestName = "passa ao largo")]
        [TestCase(30f, 0f, -10f, 0f, TestName = "ainda está longe")]
        [TestCase(13f, 0f, 0f, 0f, TestName = "parado do lado de fora")]
        public void OtherShotsAreNotMarked(float x, float y, float vx, float vy) =>
            Assert.IsFalse(EdgeMarkModel.Enters(new Vector2(x, y), new Vector2(vx, vy), Half, out _));

        [Test]
        public void ArrowBacksAwayFromAHudPanel()
        {
            var bossBar = new Rect(552f, 968f, 816f, 104f);
            var moved = EdgeMarkModel.ClearOf(new Vector2(900f, 1055f), 40f, 90f, bossBar);
            Assert.AreEqual(new Vector2(900f, 948f), moved);
            Assert.AreEqual(new Vector2(100f, 1055f), EdgeMarkModel.ClearOf(new Vector2(100f, 1055f), 40f, 90f, bossBar), "longe do painel, fica na borda");
        }

        [Test]
        public void MarkStaysInsideTheFrameAndPointsOut()
        {
            foreach (var (threat, angle) in new[] { (new Vector2(14f, 1f), 0f), (new Vector2(-14f, 1f), 180f), (new Vector2(0f, 9f), 90f), (new Vector2(0f, -9f), -90f) })
            {
                var mark = EdgeMarkModel.Clamp(threat, Half, 0.3f);
                Assert.IsFalse(EdgeMarkModel.IsOutside(mark, Half - Vector2.one * 0.299f));
                Assert.AreEqual(angle, EdgeMarkModel.Outward(mark, Half));
            }
        }
    }
}
