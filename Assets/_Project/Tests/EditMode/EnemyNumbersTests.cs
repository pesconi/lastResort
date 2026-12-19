using LastResort.Combat;
using LastResort.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Números aprovados em 2026-12-19 (3.7f) e projétil rápido em quadros longos.</summary>
    public sealed class EnemyNumbersTests
    {
        static T Load<T>(string name) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Dados/" + name + ".asset");

        [Test]
        public void ChaserIsFasterThanPlayerAndHitsFor25()
        {
            var chaser = Load<EnemyTuning>("AjustesPerseguidor");
            var player = Load<PlayerTuning>("AjustesJogador");
            Assert.AreEqual(6.5f, chaser.moveSpeed, 0.001f);
            Assert.Greater(chaser.moveSpeed, player.moveSpeed);
            Assert.AreEqual(25, chaser.melee.damage);
        }

        [Test]
        public void ShooterNumbers()
        {
            var t = Load<EnemyTuning>("AjustesAtirador");
            Assert.AreEqual(22f, t.projectile.speed, 0.001f);
            Assert.AreEqual(0.6f, t.shotTiming.windup, 0.001f);
            Assert.AreEqual(0.4f, t.shotTiming.recovery, 0.001f);
            Assert.AreEqual(0.5f, t.attackCooldown, 0.001f);
            Assert.AreEqual(5f, t.moveSpeed, 0.001f);
            Assert.AreEqual(25, t.projectile.damage);
        }

        [Test]
        public void RamHitsHardButNeverKillsFullHealth()
        {
            var t = Load<EnemyTuning>("AjustesAriete");
            var player = Load<PlayerTuning>("AjustesJogador");
            Assert.AreEqual(56, t.melee.damage);
            Assert.GreaterOrEqual(t.melee.knockback, 20f);
            Assert.Less(t.melee.damage, player.maxHealth);
            Assert.Greater(Load<FeedbackTuning>("AjustesImpacto").heavyHitStopTaken, Load<FeedbackTuning>("AjustesImpacto").hitStopTaken);
        }

        [Test]
        public void RamKnockbackStaysShortOfAnyRoom()
        {
            var t = Load<EnemyTuning>("AjustesAriete");
            var player = Load<PlayerTuning>("AjustesJogador");
            float distance = t.melee.knockback * t.melee.knockback / (2f * player.knockbackDeceleration);
            Assert.Less(distance, 6f, "o empurrão do Aríete tem de caber numa sala (a parede ainda o para)");
        }

        // ---- projétil rápido, quadros de 30 fps ----

        GameObject root;

        [TearDown]
        public void TearDown() { if (root != null) Object.DestroyImmediate(root); }

        Projectile Spawn(float x, float speed)
        {
            var go = new GameObject("Proj");
            go.transform.SetParent(root.transform);
            var p = go.AddComponent<Projectile>();
            go.GetComponent<SphereCollider>().isTrigger = true;
            go.GetComponent<Rigidbody>().isKinematic = true;
            var data = new ProjectileData { speed = speed, lifetime = 2.5f, radius = 0.25f, damage = 25, knockback = 6f };
            p.Launch(new Vector3(x, 1f, 0f), Vector3.right, Team.Enemy, data, "teste");
            return p;
        }

        static void Fly(Projectile p, int maxFrames = 90)
        {
            for (int i = 0; i < maxFrames && !p.IsReleased; i++) p.Advance(1f / 30f);
        }

        [Test]
        public void FastProjectileDoesNotTunnelThroughAThinWall()
        {
            root = new GameObject("root");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(root.transform);
            wall.transform.position = new Vector3(10f, 1f, 0f);
            wall.transform.localScale = new Vector3(0.1f, 3f, 5f);
            Physics.SyncTransforms();
            var p = Spawn(0f, 22f);
            Fly(p);
            Assert.IsTrue(p.IsReleased);
            Assert.Less(p.transform.position.x, 10f);
        }

        [Test]
        public void FastProjectileHitsThePlayerAtLongFrames()
        {
            root = new GameObject("root");
            var body = new GameObject("Jogador");
            body.transform.SetParent(root.transform);
            body.transform.position = new Vector3(7f, 1f, 0f);
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.radius = 0.4f; capsule.height = 1.8f;
            var c = body.AddComponent<Combatant>();
            c.Initialize(100, 0.5f);
            CombatantRegistry.Register(capsule, c);
            Physics.SyncTransforms();
            var p = Spawn(0f, 22f);
            Fly(p);
            CombatantRegistry.Unregister(capsule);
            Assert.AreEqual(75, c.Health.Current);
            Assert.IsTrue(p.IsReleased);
        }

        [Test]
        public void FastProjectileStopsAtTheFirstThingWhenOrdered()
        {
            root = new GameObject("root");
            var near = GameObject.CreatePrimitive(PrimitiveType.Cube);
            near.transform.SetParent(root.transform);
            near.transform.position = new Vector3(4f, 1f, 0f);
            near.transform.localScale = new Vector3(0.2f, 2f, 2f);
            Physics.SyncTransforms();
            var p = Spawn(0f, 22f);
            Fly(p);
            Assert.Less(p.transform.position.x, 4f);
        }
    }
}
