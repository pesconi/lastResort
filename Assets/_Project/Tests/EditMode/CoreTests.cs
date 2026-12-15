using LastResort.Core;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    public sealed class CooldownTests
    {
        [Test]
        public void StartsReady_AndRecoversAfterDuration()
        {
            var c = new Cooldown();
            Assert.IsTrue(c.IsReady);
            c.Trigger(1f);
            Assert.IsFalse(c.IsReady);
            c.Tick(0.4f);
            Assert.AreEqual(0.4f, c.Progress, 1e-4f);
            c.Tick(0.7f);
            Assert.IsTrue(c.IsReady);
            Assert.AreEqual(0f, c.Remaining);
        }

        [Test]
        public void NegativeDurationIsZero()
        {
            var c = new Cooldown();
            c.Trigger(-3f);
            Assert.IsTrue(c.IsReady);
            Assert.AreEqual(1f, c.Progress);
        }
    }

    public sealed class HealthTests
    {
        [Test]
        public void DamageIsClampedAndDeathIsFinal()
        {
            var h = new Health(100);
            Assert.AreEqual(30, h.Apply(30));
            Assert.AreEqual(70, h.Current);
            Assert.AreEqual(70, h.Apply(500));
            Assert.IsTrue(h.IsDead);
            Assert.AreEqual(0, h.Apply(10));
        }

        [Test]
        public void InvalidValuesAreIgnored()
        {
            var h = new Health(0);
            Assert.AreEqual(1, h.Max);
            Assert.AreEqual(0, h.Apply(-5));
            Assert.AreEqual(1, h.Current);
        }
    }

    public sealed class ActionTimelineTests
    {
        static readonly AttackTiming Timing = new AttackTiming(0.5f, 0.1f, 0.4f);

        [Test]
        public void WalksThroughPhasesInOrder()
        {
            var t = new ActionTimeline();
            t.Start(Timing);
            Assert.AreEqual(AttackPhase.Windup, t.Phase);
            Assert.AreEqual(PhaseEvents.None, t.Tick(0.3f));
            Assert.AreEqual(PhaseEvents.EnteredActive, t.Tick(0.25f));
            Assert.AreEqual(AttackPhase.Active, t.Phase);
            Assert.AreEqual(PhaseEvents.EnteredRecovery, t.Tick(0.1f));
            Assert.AreEqual(PhaseEvents.Finished, t.Tick(0.5f));
            Assert.IsFalse(t.IsRunning);
        }

        [Test]
        public void LongFrameNeverLosesTheActivePhase()
        {
            var t = new ActionTimeline();
            t.Start(Timing);
            var events = t.Tick(0.65f);
            Assert.IsTrue((events & PhaseEvents.EnteredActive) != 0);
            Assert.IsTrue((events & PhaseEvents.EnteredRecovery) != 0);
            Assert.AreEqual(AttackPhase.Recovery, t.Phase);
        }

        [Test]
        public void ZeroLengthAttackFinishesInOneTick()
        {
            var t = new ActionTimeline();
            t.Start(new AttackTiming(0f, 0f, 0f));
            var events = t.Tick(0.01f);
            Assert.AreEqual(PhaseEvents.EnteredActive | PhaseEvents.EnteredRecovery | PhaseEvents.Finished, events);
        }

        [Test]
        public void CancelStopsTheAttack()
        {
            var t = new ActionTimeline();
            t.Start(Timing);
            t.Cancel();
            Assert.AreEqual(PhaseEvents.None, t.Tick(5f));
            Assert.AreEqual(AttackPhase.Idle, t.Phase);
        }

        [Test]
        public void ProgressCarriesLeftoverTime()
        {
            var t = new ActionTimeline();
            t.Start(Timing);
            t.Tick(0.55f); // 0.05 dentro do impacto de 0.1
            Assert.AreEqual(0.5f, t.PhaseProgress, 1e-3f);
        }
    }

    public sealed class DodgeStateTests
    {
        [Test]
        public void InvulnerableOnlyAtStart_CooldownAfterEnd()
        {
            var d = new DodgeState();
            Assert.IsTrue(d.TryStart(0.25f, 0.2f, 0.6f));
            Assert.IsTrue(d.IsInvulnerable);
            Assert.IsFalse(d.TryStart(0.25f, 0.2f, 0.6f));
            d.Tick(0.21f);
            Assert.IsTrue(d.IsDodging);
            Assert.IsFalse(d.IsInvulnerable);
            d.Tick(0.05f);
            Assert.IsFalse(d.IsDodging);
            Assert.IsFalse(d.IsReady);
            d.Tick(0.59f);
            Assert.IsFalse(d.IsReady);
            d.Tick(0.02f);
            Assert.IsTrue(d.IsReady);
        }

        [Test]
        public void EndingEarlyStartsCooldown()
        {
            var d = new DodgeState();
            d.TryStart(1f, 0.5f, 0.3f);
            d.End();
            Assert.IsFalse(d.IsDodging);
            Assert.AreEqual(0f, d.ReadyProgress, 1e-4f);
        }
    }

    public sealed class KnockbackMotionTests
    {
        [Test]
        public void TravelsExpectedDistanceAndStops()
        {
            var k = new KnockbackMotion();
            k.Apply(new Vector3(1f, 5f, 0f), 10f); // altura ignorada
            float total = 0f;
            for (int i = 0; i < 200; i++) total += k.Tick(0.01f, 40f).x;
            // v² / (2a) = 100 / 80
            Assert.AreEqual(1.25f, total, 0.01f);
            Assert.IsFalse(k.IsMoving);
        }

        [Test]
        public void ZeroDirectionDoesNothing()
        {
            var k = new KnockbackMotion();
            k.Apply(Vector3.up, 10f);
            Assert.IsFalse(k.IsMoving);
            Assert.AreEqual(Vector3.zero, k.Tick(0.1f, 10f));
        }
    }

    public sealed class CombatMathTests
    {
        [Test]
        public void CameraRelativeFollowsCameraYaw()
        {
            Vector3 camForward = Quaternion.Euler(30f, 45f, 0f) * Vector3.forward;
            Vector3 up = CombatMath.CameraRelative(Vector2.up, camForward);
            Assert.AreEqual(0f, Vector3.Angle(up, new Vector3(1f, 0f, 1f)), 0.01f);
            Vector3 right = CombatMath.CameraRelative(Vector2.right, camForward);
            Assert.AreEqual(0f, Vector3.Angle(right, new Vector3(1f, 0f, -1f)), 0.01f);
        }

        [Test]
        public void DiagonalInputIsNotFaster()
        {
            Vector3 v = CombatMath.CameraRelative(new Vector2(1f, 1f), Vector3.forward);
            Assert.AreEqual(1f, v.magnitude, 1e-4f);
        }

        [Test]
        public void ArcCheck()
        {
            Assert.IsTrue(CombatMath.IsInsideArc(Vector3.forward, new Vector3(0.5f, 0f, 1f), 120f));
            Assert.IsFalse(CombatMath.IsInsideArc(Vector3.forward, Vector3.right, 120f));
            Assert.IsTrue(CombatMath.IsInsideArc(Vector3.forward, Vector3.zero, 10f));
            Assert.IsFalse(CombatMath.IsInsideArc(Vector3.zero, Vector3.forward, 360f));
        }

        [Test]
        public void FlattenRemovesHeight()
        {
            Assert.AreEqual(Vector3.zero, CombatMath.Flatten(Vector3.up));
            Assert.AreEqual(Vector3.right, CombatMath.Flatten(new Vector3(3f, 9f, 0f)));
        }
    }
}
