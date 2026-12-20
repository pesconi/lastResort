using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Soldador (3.7f): números, ciclo da mancha, posição válida e ondas.</summary>
    public sealed class WelderTests
    {
        static T Load<T>(string name) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Dados/" + name + ".asset");

        [Test]
        public void WelderNumbers()
        {
            var w = Load<EnemyTuning>("AjustesSoldador");
            var f = Load<FireTuning>("AjustesFogo");
            Assert.AreEqual(90, w.maxHealth);
            Assert.AreEqual(3f, w.moveSpeed, 0.001f);
            Assert.AreEqual(0.8f, f.warnSeconds, 0.001f);
            Assert.AreEqual(4f, f.burnSeconds, 0.001f);
            Assert.AreEqual(12, f.damage);
            Assert.AreEqual(1.25f, f.radius, 0.001f);
            Assert.AreEqual(2, f.maxPerWelder);
        }

        [Test]
        public void PatchCycleWarnsThenBurnsThenEnds()
        {
            var c = new TrapCycle(0f);
            c.Tick(0.016f, 1e6f, 0.8f, 4f);
            Assert.AreEqual(TrapState.Warn, c.State);
            c.Tick(0.7f, 1e6f, 0.8f, 4f);
            Assert.AreEqual(TrapState.Warn, c.State);
            c.Tick(0.2f, 1e6f, 0.8f, 4f);
            Assert.AreEqual(TrapState.Active, c.State);
            c.Tick(3.7f, 1e6f, 0.8f, 4f);
            Assert.AreEqual(TrapState.Active, c.State);
            c.Tick(0.2f, 1e6f, 0.8f, 4f);
            Assert.AreEqual(TrapState.Idle, c.State); // acabou: a mancha some
            Assert.AreEqual(1, c.Activations);
        }

        // Sala de 20 x 20 (células de 0,5), porta em (0,9), entrada em (0,-9).
        static WalkGrid Room(System.Func<Vector2, bool> extraWall = null) =>
            new WalkGrid(-10f, -10f, 40, 40, 0.5f, p => extraWall == null || !extraWall(p));

        static readonly Vector2 Door = new Vector2(0f, 9f), Entry = new Vector2(0f, -9f);
        static readonly Vector2[] Clear = { Door, Entry };
        static readonly FireShape[] None = new FireShape[0];

        static bool Valid(Vector2 at, WalkGrid grid, params FireShape[] others) =>
            FirePatchRules.IsValid(at, 1.25f, Clear, 2.5f, others, 0.4f, grid, 0.45f, 0.97f);

        [Test]
        public void PatchInTheMiddleIsValid() => Assert.IsTrue(Valid(Vector2.zero, Room()));

        [Test]
        public void PatchOnTheDoorOrTheEntryIsRefused()
        {
            Assert.IsFalse(Valid(Door, Room()));
            Assert.IsFalse(Valid(Entry + new Vector2(1f, 0f), Room()));
            Assert.IsFalse(Valid(Door + new Vector2(0f, -2f), Room())); // borda a menos de 2,5 m da porta
            Assert.IsTrue(Valid(Door + new Vector2(0f, -5f), Room()));
        }

        [Test]
        public void PatchesNeverOverlapEachOther()
        {
            var other = new FireShape(new Vector2(0f, 0f), 1.25f);
            Assert.IsFalse(Valid(new Vector2(2f, 0f), Room(), other));
            Assert.IsTrue(Valid(new Vector2(4f, 0f), Room(), other));
        }

        [Test]
        public void PatchNeverPlugsTheOnlyPassage()
        {
            // Muro de y=-0,5 a 0,5, de ponta a ponta, com uma única passagem de 2 m em x entre -1 e 1.
            var grid = Room(p => Mathf.Abs(p.y) < 0.5f && Mathf.Abs(p.x) > 1f);
            Assert.IsFalse(Valid(new Vector2(0f, 0f), grid), "em cima da passagem");
            Assert.IsFalse(Valid(new Vector2(0f, 1f), grid), "colada na passagem, deixa menos que o corpo do jogador");
            Assert.IsTrue(Valid(new Vector2(0f, 5f), grid), "longe da passagem");
        }

        [Test]
        public void PatchInACornerStillLeavesARoute()
        {
            Assert.IsTrue(Valid(new Vector2(-7.5f, 3f), Room()));
        }

        // ---- ondas ----

        static RoomWaveRules Rules => RoomWaveRules.Default;
        static readonly int[][] Rooms = { new[] { 3, 1, 0 }, new[] { 2, 2, 0 }, new[] { 4, 2, 1 }, new[] { 1, 1, 1 }, new[] { 3, 3, 0 } };

        [Test]
        public void WithoutWelderPlansAreUnchanged()
        {
            foreach (var r in Rooms)
                for (int seed = 1; seed < 60; seed++)
                    for (int index = 1; index <= 10; index++)
                    {
                        var a = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, index, Rules);
                        var b = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, index, Rules, false);
                        Assert.AreEqual(a.Count, b.Count);
                        for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].chasers, b[i].chasers); Assert.AreEqual(0, b[i].welders); }
                    }
        }

        [Test]
        public void WelderTakesASlotNeverAddsOne()
        {
            int rooms = 0, withWelder = 0;
            foreach (var r in Rooms)
                for (int seed = 1; seed < 80; seed++)
                    for (int index = 1; index <= 10; index++)
                    {
                        var plain = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, index, Rules);
                        var plan = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, index, Rules, true);
                        Assert.AreEqual(plain.Count, plan.Count, "o sorteio das ondas não muda");
                        rooms++;
                        bool any = false;
                        for (int i = 0; i < plan.Count; i++)
                        {
                            Assert.LessOrEqual(plan[i].welders, 1, "no máximo 1 por onda");
                            Assert.AreEqual(plain[i].Total, plan[i].Total, "o total da onda não muda");
                            Assert.AreEqual(plain[i].rams, plan[i].rams);
                            Assert.GreaterOrEqual(plan[i].chasers + plan[i].shooters, 1, "a onda não fica só com o Soldador");
                            if (plan[i].welders > 0) { any = true; Assert.GreaterOrEqual(i, 1, "não na primeira onda"); }
                        }
                        if (any) { withWelder++; Assert.GreaterOrEqual(index, Rules.welderMinRoom, "não nas primeiras salas"); }
                    }
            Assert.Greater(withWelder, 0);
            Assert.Less(withWelder, rooms, "não em todas as salas");
        }

        [Test]
        public void ForcedWelderIsInEveryWave()
        {
            var rules = Rules;
            rules.welderForced = true;
            var plan = RoomWavePlanner.Plan(3, 2, 0, 5, 3, rules, true);
            Assert.IsTrue(plan.All(w => w.welders == 1));
        }

        [Test]
        public void WelderRoleExistsInSectors1And2NotIn3()
        {
            var s1 = AssetDatabase.LoadAssetAtPath<SectorDefinition>("Assets/_Project/Dados/Setores/Setor1.asset");
            var s2 = AssetDatabase.LoadAssetAtPath<SectorDefinition>("Assets/_Project/Dados/Setores/Setor2.asset");
            var s3 = AssetDatabase.LoadAssetAtPath<SectorDefinition>("Assets/_Project/Dados/Setores/Setor3.asset");
            Assert.IsTrue(s1.enemies.Any(e => e.role == EnemyRole.Welder));
            Assert.IsTrue(s2.enemies.Any(e => e.role == EnemyRole.Welder), "4.4: o Soldador entra no setor 2");
            Assert.IsFalse(s3.enemies.Any(e => e.role == EnemyRole.Welder));
        }
    }
}
