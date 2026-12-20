using LastResort.Core;
using NUnit.Framework;

namespace LastResort.Tests.EditMode
{
    /// <summary>Mistura de inimigos por setor (4.4): quem pode aparecer onde, totais e tetos.</summary>
    public class WaveMixTests
    {
        static readonly RoomWaveRules Rules = RoomWaveRules.Default;

        static WaveMix Sector1 => new WaveMix { active = true, civilianMinRoom = 6, civilianRoomChance = 0.5f, civilianMaxPerWave = 1 };
        static WaveMix Sector2 => new WaveMix
        {
            active = true, replaceChasers = true, replaceRams = true, shieldMaxPerWave = 2, shieldChance = 0.5f,
            swarmMaxPerWave = 1, swarmChance = 0.5f, swarmSizeMin = 4, swarmSizeMax = 5,
            civilianMinRoom = 1, civilianRoomChance = 0.9f, civilianMaxPerWave = 2,
        };
        static WaveMix Sector3 => new WaveMix { active = true, civilianMinRoom = 1, civilianRoomChance = 1f, civilianMaxPerWave = 4 };

        static readonly int[][] Rooms = { new[] { 3, 1, 0 }, new[] { 2, 2, 1 }, new[] { 4, 2, 0 }, new[] { 1, 1, 1 }, new[] { 5, 1, 1 } };

        [Test]
        public void InactiveMixLeavesThePlanAsItWas()
        {
            for (int seed = 0; seed < 20; seed++)
                foreach (var r in Rooms)
                {
                    var a = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 4, Rules);
                    var b = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 4, Rules, false, default);
                    Assert.AreEqual(a.Count, b.Count);
                    for (int k = 0; k < a.Count; k++) Assert.AreEqual(a[k], b[k]);
                }
        }

        [Test]
        public void MixKeepsTheWaveTotalInEverySector()
        {
            foreach (var mix in new[] { Sector1, Sector2, Sector3 })
                for (int seed = 0; seed < 40; seed++)
                    foreach (var r in Rooms)
                    {
                        var plain = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 7, Rules);
                        var mixed = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 7, Rules, false, mix);
                        Assert.AreEqual(plain.Count, mixed.Count);
                        for (int k = 0; k < plain.Count; k++) Assert.AreEqual(plain[k].Total, mixed[k].Total, "seed " + seed);
                    }
        }

        [Test]
        public void Sector2NeverHasChasersOrRamsAndRespectsCaps()
        {
            bool sawShield = false, sawSwarm = false, sawCivilian = false;
            for (int seed = 0; seed < 60; seed++)
                foreach (var r in Rooms)
                    foreach (var w in RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 3, Rules, true, Sector2))
                    {
                        Assert.AreEqual(0, w.chasers);
                        Assert.AreEqual(0, w.rams);
                        Assert.LessOrEqual(w.swarms, 1);
                        Assert.LessOrEqual(w.civilians, 2);
                        Assert.LessOrEqual(w.welders, 1);
                        sawShield |= w.shields > 0; sawSwarm |= w.swarms > 0; sawCivilian |= w.civilians > 0;
                    }
            Assert.IsTrue(sawShield && sawSwarm && sawCivilian);
        }

        [Test]
        public void SwarmCountsAsTwoSlots()
        {
            var w = new RoomWave(0, 1, 0, 0, 1, 1, 1);
            Assert.AreEqual(1 + 1 + WaveMix.SwarmSlots + 1, w.Total);
            Assert.AreEqual(2, WaveMix.SwarmSlots);
        }

        [Test]
        public void Sector1CivilianOnlyInLateRoomsAndOtherRoomsStayUntouched()
        {
            for (int seed = 0; seed < 60; seed++)
                foreach (var r in Rooms)
                {
                    foreach (var w in RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 3, Rules, false, Sector1))
                        Assert.AreEqual(0, w.civilians);
                    Assert.IsFalse(RoomWavePlanner.TakesOver(Sector1, seed, 3));
                    var late = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 8, Rules, false, Sector1);
                    foreach (var w in late) Assert.LessOrEqual(w.civilians, 1);
                    if (!RoomWavePlanner.TakesOver(Sector1, seed, 8))
                        foreach (var w in late) Assert.AreEqual(0, w.civilians);
                }
        }

        [Test]
        public void Sector3KeepsChasersAndRamsAndAddsManyCivilians()
        {
            int most = 0;
            for (int seed = 0; seed < 40; seed++)
                foreach (var w in RoomWavePlanner.Plan(4, 1, 1, seed, 5, Rules, false, Sector3))
                {
                    Assert.LessOrEqual(w.civilians, 4);
                    Assert.AreEqual(0, w.shields + w.swarms);
                    most = System.Math.Max(most, w.civilians);
                }
            Assert.GreaterOrEqual(most, 3);
        }

        [Test]
        public void MixIsDeterministicBySeed()
        {
            var a = RoomWavePlanner.Plan(3, 2, 1, 9, 4, Rules, true, Sector2);
            var b = RoomWavePlanner.Plan(3, 2, 1, 9, 4, Rules, true, Sector2);
            for (int k = 0; k < a.Count; k++) Assert.AreEqual(a[k], b[k]);
        }
    }
}
