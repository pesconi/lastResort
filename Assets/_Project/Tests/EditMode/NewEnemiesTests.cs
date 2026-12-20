using LastResort.Combat;
using LastResort.Core;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests.EditMode
{
    /// <summary>Escudeiro, bando de Corredor e hesitação do Civil (4.4).</summary>
    public class NewEnemiesTests
    {
        const float Arc = 120f;
        static readonly Vector3 Fwd = Vector3.forward;

        [Test]
        public void ShieldBlocksFromTheFront()
        {
            // o golpe vem de quem está à frente: empurra para trás (-forward)
            Assert.IsTrue(ShieldGuard.Blocks(Fwd, Vector3.back, Arc, false));
            Assert.IsTrue(ShieldGuard.Blocks(Fwd, Quaternion.Euler(0, 55, 0) * Vector3.back, Arc, false));
        }

        [Test]
        public void ShieldDoesNotBlockFromTheSideOrBehind()
        {
            Assert.IsFalse(ShieldGuard.Blocks(Fwd, Vector3.left, Arc, false));
            Assert.IsFalse(ShieldGuard.Blocks(Fwd, Vector3.right, Arc, false));
            Assert.IsFalse(ShieldGuard.Blocks(Fwd, Vector3.forward, Arc, false)); // por trás
            Assert.IsFalse(ShieldGuard.Blocks(Fwd, Quaternion.Euler(0, 65, 0) * Vector3.back, Arc, false));
        }

        [Test]
        public void OpenGuardAndNoArcBlockNothing()
        {
            Assert.IsFalse(ShieldGuard.Blocks(Fwd, Vector3.back, Arc, true));
            Assert.IsFalse(ShieldGuard.Blocks(Fwd, Vector3.back, 0f, false));
            Assert.IsFalse(ShieldGuard.Blocks(Fwd, Vector3.zero, Arc, false));
        }

        sealed class Always : IHitGuard { public bool Blocks(in HitInfo hit) => true; }

        [Test]
        public void BlockedHitDealsNoDamageAndRaisesEvent()
        {
            var go = new GameObject("t");
            try
            {
                var c = go.AddComponent<Combatant>();
                c.Initialize(100, 0f);
                int blocked = 0, damaged = 0;
                c.Blocked += _ => blocked++;
                c.Damaged += _ => damaged++;
                var hit = new HitInfo(Team.Enemy, 50, Vector3.back, 5f);
                c.Guard = new Always();
                Assert.IsTrue(c.ReceiveHit(hit));
                Assert.AreEqual(100, c.Health.Current);
                Assert.AreEqual(1, blocked); Assert.AreEqual(0, damaged);
                c.Guard = null;
                Assert.IsTrue(c.ReceiveHit(hit));
                Assert.AreEqual(50, c.Health.Current);
                Assert.AreEqual(1, damaged);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void SwarmAllowsAtMostTwoAttackersAndFreesSlots()
        {
            var g = new SwarmGroup(2);
            for (int i = 0; i < 5; i++) g.Join();
            Assert.IsTrue(g.TryAcquire()); Assert.IsTrue(g.TryAcquire());
            Assert.IsFalse(g.TryAcquire());
            Assert.AreEqual(2, g.Attacking);
            g.Release();
            Assert.IsTrue(g.TryAcquire());
            g.Release(); g.Release(); g.Release();
            Assert.AreEqual(0, g.Attacking);
            Assert.AreEqual(5, g.Members);
        }

        [Test]
        public void SwarmSizeSlotsAreTwo()
        {
            var w = new RoomWave(0, 0, 0, 0, 0, 1, 0);
            Assert.AreEqual(2, w.Total);
        }

        [Test]
        public void HesitationRespectsChanceAndShare()
        {
            Assert.AreEqual(HesitationKind.None, Hesitation.Roll(0.1f, 0.1f, 0f, 0.5f));
            Assert.AreEqual(HesitationKind.None, Hesitation.Roll(0.9f, 0.1f, 0.5f, 0.5f));
            Assert.AreEqual(HesitationKind.Retreat, Hesitation.Roll(0.1f, 0.2f, 0.5f, 0.5f));
            Assert.AreEqual(HesitationKind.Pause, Hesitation.Roll(0.1f, 0.8f, 0.5f, 0.5f));
        }
    }
}
