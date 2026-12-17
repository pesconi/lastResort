using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests.EditMode
{
    public class BulletPatternTests
    {
        const float Radius = 0.22f;
        readonly List<Shot> shots = new List<Shot>();

        [Test]
        public void Fan_HasOneShotPerLine_SpreadEvenly()
        {
            BulletPattern.Build(PatternSpec.Fan(5, 60f), 0.3f, shots);
            Assert.AreEqual(5, shots.Count);
            Assert.AreEqual(-30f, shots[0].angle, 1e-3f);
            Assert.AreEqual(0f, shots[2].angle, 1e-3f);
            Assert.AreEqual(30f, shots[4].angle, 1e-3f);
        }

        [Test]
        public void Ring_LeavesGapSlotsEmpty_AnywhereTheSeedPutsIt()
        {
            var spec = PatternSpec.Ring(16, 3);
            for (int s = 0; s < 16; s++)
            {
                BulletPattern.Build(spec, s / 16f, shots);
                Assert.AreEqual(13, shots.Count);
                Assert.AreEqual(4 * 22.5f * Mathf.Deg2Rad * 4f, BulletPattern.LargestGap(spec, shots, 4f), 1e-3f);
            }
        }

        [Test]
        public void Ring_WithoutGapSlots_StillLeavesOne()
        {
            var spec = PatternSpec.Ring(12, 0);
            BulletPattern.Build(spec, 0f, shots);
            Assert.AreEqual(11, shots.Count);
        }

        [Test]
        public void Cross_PutsShotsInRowsOnEachArm()
        {
            BulletPattern.Build(PatternSpec.Cross(4, 3), 0f, shots);
            Assert.AreEqual(12, shots.Count);
            var angles = new HashSet<float>();
            foreach (var s in shots) angles.Add(Mathf.Round(s.angle));
            Assert.AreEqual(4, angles.Count);
            BulletPattern.Build(PatternSpec.Cross(4, 3), 0.9f, shots);
            Assert.AreEqual(45f, shots[0].angle, 1e-3f, "A semente alta gira a cruz em meio braço");
        }

        [Test]
        public void Curtain_GapIsAtLeastTheConfiguredWidth_WhereverItFalls()
        {
            var spec = PatternSpec.Curtain(13, 14f, 2.4f);
            for (int s = 0; s <= 20; s++)
            {
                BulletPattern.Build(spec, s / 20f, shots);
                Assert.Less(shots.Count, 13, "A cortina tirou faixas para a brecha");
                Assert.GreaterOrEqual(BulletPattern.LargestGap(spec, shots, 4f), 2.4f - 1e-3f);
                foreach (var shot in shots) Assert.AreEqual(0f, shot.angle, "Cortina anda reto para a frente");
            }
        }

        [Test]
        public void ConfiguredPatterns_AlwaysLeaveAGap_InEveryPhase()
        {
            var tuning = ScriptableObject.CreateInstance<BossPatternTuning>();
            for (int phase = 0; phase < 3; phase++)
                foreach (var spec in tuning.Patterns(phase))
                    for (int s = 0; s <= 20; s++)
                    {
                        BulletPattern.Build(spec, s / 20f, shots);
                        Assert.IsTrue(BulletPattern.HasGap(spec, shots, tuning.referenceDistance, tuning.minGapMeters, Radius),
                            "Fase " + (phase + 1) + " " + spec.kind + " semente " + s / 20f + ": brecha " + BulletPattern.LargestGap(spec, shots, tuning.referenceDistance));
                    }
            Object.DestroyImmediate(tuning);
        }

        [Test]
        public void ConfiguredPatterns_GetDenserByPhase()
        {
            var tuning = ScriptableObject.CreateInstance<BossPatternTuning>();
            int previous = 0;
            for (int phase = 0; phase < 3; phase++)
            {
                int densest = 0;
                foreach (var spec in tuning.Patterns(phase))
                {
                    BulletPattern.Build(spec, 0.5f, shots);
                    densest = Mathf.Max(densest, shots.Count * spec.Waves);
                }
                Assert.Greater(densest, previous, "Fase " + (phase + 1));
                previous = densest;
            }
            Assert.GreaterOrEqual(previous, 36, "Fase 3 põe dezenas de projéteis na tela");
            Object.DestroyImmediate(tuning);
        }

        [Test]
        public void GaplessPattern_IsDetected()
        {
            // Anel cheio de 32 posições (brecha de 1 posição) a 4 m: ~0,8 m de vão, pouco para passar.
            var spec = PatternSpec.Ring(32, 1);
            BulletPattern.Build(spec, 0f, shots);
            Assert.IsFalse(BulletPattern.HasGap(spec, shots, 4f, 1.6f, Radius));
        }

        [Test]
        public void WarningLine_StartsWhereTheShotLeaves_AndPointsWhereItGoes()
        {
            var specs = new[] { PatternSpec.Fan(7, 70f), PatternSpec.Ring(16, 3), PatternSpec.Cross(8, 3), PatternSpec.Curtain(10, 12f, 2.6f) };
            var position = new Vector3(3f, 0f, -2f);
            const float Length = 7f;
            foreach (var spec in specs)
                foreach (float yaw in new[] { 0f, 37f, 200f })
                {
                    BulletPattern.Build(spec, 0.4f, shots);
                    foreach (var shot in shots)
                    {
                        BulletPattern.ToWorld(shot, position, yaw, 1.2f, out Vector3 origin, out Vector3 direction);
                        BulletPattern.WarningLine(shot, position, yaw, Length, out Vector3 center, out Quaternion rotation);
                        Vector3 forward = rotation * Vector3.forward;
                        Vector3 lineStart = center - forward * (Length * 0.5f);
                        Assert.Less(Vector3.Angle(forward, direction), 0.05f, spec.kind + " direção");
                        Assert.Less(new Vector2(lineStart.x - origin.x, lineStart.z - origin.z).magnitude, 1e-3f, spec.kind + " origem");
                    }
                }
        }

        [Test]
        public void TrapCycle_WarnsBeforeItHurts_ThenRests()
        {
            var cycle = new TrapCycle(1f);
            var seen = new List<TrapState>();
            for (int i = 0; i < 140; i++)
                if (cycle.Tick(0.05f, idle: 2f, warn: 1f, active: 0.5f)) seen.Add(cycle.State);
            CollectionAssert.AreEqual(new[] { TrapState.Warn, TrapState.Active, TrapState.Idle, TrapState.Warn, TrapState.Active, TrapState.Idle }, seen);
            Assert.AreEqual(2, cycle.Activations);
        }

        [Test]
        public void TrapCycle_FirstIdleDelaysTheFirstWarning()
        {
            var cycle = new TrapCycle(3f);
            for (int i = 0; i < 29; i++) cycle.Tick(0.1f, 2f, 1f, 0.5f);
            Assert.AreEqual(TrapState.Idle, cycle.State);
            cycle.Tick(0.2f, 2f, 1f, 0.5f);
            Assert.AreEqual(TrapState.Warn, cycle.State);
        }

        [Test]
        public void TrapTuning_IdleShrinksByPhase()
        {
            var tuning = ScriptableObject.CreateInstance<TrapTuning>();
            Assert.Greater(tuning.IdleSeconds(0), tuning.IdleSeconds(1));
            Assert.Greater(tuning.IdleSeconds(1), tuning.IdleSeconds(2));
            Assert.AreEqual(tuning.IdleSeconds(2), tuning.IdleSeconds(9));
            Object.DestroyImmediate(tuning);
        }
    }
}
