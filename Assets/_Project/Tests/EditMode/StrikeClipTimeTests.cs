using LastResort.Core;
using NUnit.Framework;

namespace LastResort.Tests
{
    /// <summary>Encaixe do clipe de golpe nos tempos do dado (Arte A1): o dado manda, o clipe estica.</summary>
    public sealed class StrikeClipTimeTests
    {
        [Test]
        public void EachPhaseCoversItsOwnStretchOfTheClip()
        {
            Assert.AreEqual(0f, StrikeClipTime.Evaluate(AttackPhase.Windup, 0f), 1e-5f);
            Assert.AreEqual(StrikeClipTime.ActiveStart, StrikeClipTime.Evaluate(AttackPhase.Windup, 1f), 1e-5f);
            Assert.AreEqual(StrikeClipTime.ActiveStart, StrikeClipTime.Evaluate(AttackPhase.Active, 0f), 1e-5f);
            Assert.AreEqual(StrikeClipTime.ActiveEnd, StrikeClipTime.Evaluate(AttackPhase.Active, 1f), 1e-5f);
            Assert.AreEqual(1f, StrikeClipTime.Evaluate(AttackPhase.Recovery, 1f), 1e-5f);
            Assert.AreEqual(0f, StrikeClipTime.Evaluate(AttackPhase.Idle, 1f), 1e-5f);
        }

        [TestCase(0.55f, 0.12f, 0.7f)]
        [TestCase(0.1f, 0.05f, 0.2f)]
        [TestCase(1.5f, 0.4f, 2f)]
        public void ClipNeverGoesBackAndNeverStrikesBeforeTheData(float windup, float active, float recovery)
        {
            foreach (int fps in new[] { 30, 60, 144 })
            {
                var timeline = new ActionTimeline();
                timeline.Start(new AttackTiming(windup, active, recovery));
                float last = 0f;
                while (true)
                {
                    timeline.Tick(1f / fps);
                    if (!timeline.IsRunning) break;
                    float t = StrikeClipTime.Evaluate(timeline.Phase, timeline.PhaseProgress);
                    Assert.GreaterOrEqual(t, last);
                    if (timeline.Phase == AttackPhase.Windup) Assert.LessOrEqual(t, StrikeClipTime.ActiveStart);
                    else Assert.GreaterOrEqual(t, StrikeClipTime.ActiveStart);
                    last = t;
                }
            }
        }
    }
}
