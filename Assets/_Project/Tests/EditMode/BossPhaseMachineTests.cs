using System;
using LastResort.Core;
using NUnit.Framework;

namespace LastResort.Tests
{
    public sealed class BossPhaseMachineTests
    {
        static BossPhaseMachine Three() => new BossPhaseMachine(new[] { 0.66f, 0.33f });

        [Test]
        public void StartsInFirstPhase()
        {
            var m = Three();
            Assert.AreEqual(0, m.Phase);
            Assert.AreEqual(3, m.PhaseCount);
            Assert.IsFalse(m.IsLastPhase);
        }

        [Test]
        public void PhaseFor_FollowsThresholds()
        {
            var m = Three();
            Assert.AreEqual(0, m.PhaseFor(1f));
            Assert.AreEqual(0, m.PhaseFor(0.67f));
            Assert.AreEqual(1, m.PhaseFor(0.66f));
            Assert.AreEqual(1, m.PhaseFor(0.4f));
            Assert.AreEqual(2, m.PhaseFor(0.33f));
            Assert.AreEqual(2, m.PhaseFor(0f));
        }

        [Test]
        public void TryAdvance_OnlyWhenHealthAsks()
        {
            var m = Three();
            Assert.IsFalse(m.TryAdvance(0.9f));
            Assert.IsTrue(m.TryAdvance(0.5f));
            Assert.AreEqual(1, m.Phase);
            Assert.IsFalse(m.TryAdvance(0.5f));
            Assert.IsTrue(m.TryAdvance(0.1f));
            Assert.AreEqual(2, m.Phase);
            Assert.IsTrue(m.IsLastPhase);
            Assert.IsFalse(m.TryAdvance(0f));
        }

        [Test]
        public void BigHit_AdvancesOnePhasePerCall()
        {
            var m = Three();
            Assert.IsTrue(m.ShouldAdvance(0.1f));
            Assert.IsTrue(m.TryAdvance(0.1f));
            Assert.AreEqual(1, m.Phase);
            Assert.IsTrue(m.TryAdvance(0.1f));
            Assert.AreEqual(2, m.Phase);
        }

        [Test]
        public void NeverGoesBack()
        {
            var m = Three();
            m.TryAdvance(0.5f);
            Assert.IsFalse(m.TryAdvance(1f));
            Assert.AreEqual(1, m.Phase);
        }

        [Test]
        public void Threshold_OutOfRangeIsZero()
        {
            var m = Three();
            Assert.AreEqual(0.66f, m.Threshold(0));
            Assert.AreEqual(0.33f, m.Threshold(1));
            Assert.AreEqual(0f, m.Threshold(2));
            Assert.AreEqual(0f, m.Threshold(-1));
        }

        [Test]
        public void NoThresholds_IsSinglePhase()
        {
            var m = new BossPhaseMachine(new float[0]);
            Assert.AreEqual(1, m.PhaseCount);
            Assert.IsTrue(m.IsLastPhase);
            Assert.IsFalse(m.TryAdvance(0f));
        }

        [Test]
        public void InvalidThresholds_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new BossPhaseMachine(null));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhaseMachine(new[] { 1f }));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BossPhaseMachine(new[] { 0.5f, 0f }));
            Assert.Throws<ArgumentException>(() => new BossPhaseMachine(new[] { 0.3f, 0.6f }));
            Assert.Throws<ArgumentException>(() => new BossPhaseMachine(new[] { 0.5f, 0.5f }));
        }
    }
}
