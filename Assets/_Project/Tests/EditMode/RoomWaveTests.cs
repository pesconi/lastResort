using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests.EditMode
{
    /// <summary>Fatia 3.7b: ondas das salas de combate (quantidade, ordem, +1 nas salas vazias, limites).</summary>
    public sealed class RoomWaveTests
    {
        static readonly RoomWaveRules Rules = RoomWaveRules.Default;

        // As 10 salas de combate do setor 1: perseguidores, atiradores, aríetes.
        static readonly int[][] Rooms =
        {
            new[] { 1, 1, 0 }, new[] { 2, 1, 0 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 1, 2, 1 },
            new[] { 2, 1, 1 }, new[] { 1, 3, 0 }, new[] { 3, 1, 0 }, new[] { 0, 1, 2 }, new[] { 2, 2, 1 },
        };

        static List<RoomWave> Plan(int[] r, int seed = 1, int index = 1) => RoomWavePlanner.Plan(r[0], r[1], r[2], seed, index, Rules);

        [Test]
        public void EveryRoomHasTwoOrThreeWaves([NUnit.Framework.Range(0, 40)] int seed)
        {
            foreach (var room in Rooms)
            {
                int n = Plan(room, seed).Count;
                Assert.That(n, Is.InRange(2, 3), "sala " + string.Join(",", room) + " semente " + seed);
            }
        }

        [Test]
        public void BothWaveCountsAppearAcrossSeeds()
        {
            var counts = Enumerable.Range(0, 200).Select(s => Plan(Rooms[0], s).Count).Distinct().OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { 2, 3 }, counts);
        }

        [Test]
        public void SamePlanForSameSeedAndRoom()
        {
            var a = Plan(Rooms[4], 77, 5);
            var b = Plan(Rooms[4], 77, 5);
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].chasers, b[i].chasers);
                Assert.AreEqual(a[i].shooters, b[i].shooters);
                Assert.AreEqual(a[i].rams, b[i].rams);
            }
        }

        [Test]
        public void FirstWaveIsTheRoomAsItIs_PlusOneOnlyInSparseRooms()
        {
            foreach (var room in Rooms)
            {
                int baseTotal = room.Sum();
                var first = Plan(room)[0];
                Assert.AreEqual(baseTotal <= Rules.sparseMaxEnemies ? baseTotal + 1 : baseTotal, first.Total, "sala " + string.Join(",", room));
                Assert.AreEqual(room[2], first.rams, "o +1 nunca é aríete");
                Assert.GreaterOrEqual(first.chasers, room[0]);
                Assert.GreaterOrEqual(first.shooters, room[1]);
            }
        }

        [Test]
        public void SparseExtraIsAShooterWhenChasersLead()
        {
            var first = RoomWavePlanner.Plan(1, 1, 0, 3, 1, Rules)[0]; // 1c 1s: chasers >= shooters
            Assert.AreEqual(1, first.chasers);
            Assert.AreEqual(2, first.shooters);
        }

        [Test]
        public void LaterWavesRespectSizeAndRamLimits([NUnit.Framework.Range(0, 30)] int seed)
        {
            foreach (var room in Rooms)
            {
                var plan = Plan(room, seed);
                for (int k = 1; k < plan.Count; k++)
                {
                    Assert.That(plan[k].Total, Is.InRange(Rules.minWaveSize, Rules.maxPerWave));
                    Assert.LessOrEqual(plan[k].rams, Rules.maxRamsPerWave);
                    if (room[2] == 0) Assert.AreEqual(0, plan[k].rams, "sem aríete na sala, sem aríete na onda");
                }
            }
        }

        [Test]
        public void LaterWavesHaveAtLeastAsManyShootersAsTheRoomShare()
        {
            var plan = Plan(new[] { 3, 1, 0 }); // sala de perseguidores: ondas seguintes ganham atiradores
            Assert.GreaterOrEqual(plan[1].shooters, 1);
        }

        [Test]
        public void RoomsWithoutEnemiesHaveNoWaves()
        {
            Assert.IsEmpty(RoomWavePlanner.Plan(0, 0, 0, 1, 0, Rules)); // cápsula
            Assert.IsEmpty(RoomWavePlanner.Plan(0, 0, 0, 1, 11, Rules)); // chefão (reforços são das ondas do chefão)
        }

        [Test]
        public void WavesAddUpToMoreThanTheOriginalRoom()
        {
            // Meta: sala mais densa. Toda sala passa a ter pelo menos 2x os inimigos da original.
            foreach (var room in Rooms)
                Assert.GreaterOrEqual(Plan(room).Sum(w => w.Total), room.Sum() * 2, "sala " + string.Join(",", room));
        }

        [Test]
        public void TuningDefaultsMatchPlannerDefaults()
        {
            var tuning = ScriptableObject.CreateInstance<RoomWaveTuning>();
            var rules = tuning.Rules();
            Assert.AreEqual(2, rules.minWaves);
            Assert.AreEqual(3, rules.maxWaves);
            Assert.AreEqual(Rules.maxPerWave, rules.maxPerWave);
            Assert.Greater(tuning.waveDelay, 0f);
            Object.DestroyImmediate(tuning);
        }
    }
}
