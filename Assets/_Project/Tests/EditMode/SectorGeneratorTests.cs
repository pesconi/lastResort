using System;
using System.Linq;
using LastResort.Core;
using NUnit.Framework;

namespace LastResort.Tests
{
    public sealed class SectorGeneratorTests
    {
        const int Pool = 5;

        [Test]
        public void SameSeed_GivesSameSequence()
        {
            for (int seed = 0; seed < 50; seed++)
                CollectionAssert.AreEqual(SectorGenerator.Generate(seed, Pool), SectorGenerator.Generate(seed, Pool));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentSequences()
        {
            var distinct = Enumerable.Range(0, 50)
                .Select(seed => string.Join(",", SectorGenerator.Generate(seed, Pool)))
                .Distinct().Count();
            Assert.Greater(distinct, 25);
        }

        [Test]
        public void HasEightToTenRooms_AndAllLengthsAppear()
        {
            var lengths = Enumerable.Range(0, 300).Select(seed => SectorGenerator.Generate(seed, Pool).Length).ToArray();
            Assert.That(lengths, Is.All.InRange(8, 10));
            CollectionAssert.IsSubsetOf(new[] { 8, 9, 10 }, lengths.Distinct().ToArray());
        }

        [Test]
        public void CapsuleIsFirst_AndOnlyOnce()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var rooms = SectorGenerator.Generate(seed, Pool);
                Assert.AreEqual(SectorGenerator.Capsule, rooms[0]);
                Assert.AreEqual(1, rooms.Count(r => r == SectorGenerator.Capsule), "seed " + seed);
                Assert.That(rooms.Skip(1), Is.All.InRange(1, Pool));
            }
        }

        [Test]
        public void NeverSameRoomTwiceInARow([Values(2, 3, 5, 12)] int pool)
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var rooms = SectorGenerator.Generate(seed, pool);
                for (int i = 1; i < rooms.Length; i++) Assert.AreNotEqual(rooms[i - 1], rooms[i], "seed " + seed + " pos " + i);
            }
        }

        [Test]
        public void UsesEveryRoomBeforeRepeating()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var first = SectorGenerator.Generate(seed, Pool).Skip(1).Take(Pool).ToArray();
                Assert.AreEqual(Pool, first.Distinct().Count(), "seed " + seed);
            }
        }

        [Test]
        public void SingleRoomPool_StillWorks()
        {
            var rooms = SectorGenerator.Generate(7, 1);
            Assert.That(rooms.Skip(1), Is.All.EqualTo(1));
        }

        [Test]
        public void WithBoss_BossIsLast_AndOnlyThere()
        {
            const int boss = Pool + 1;
            for (int seed = 0; seed < 300; seed++)
            {
                var plain = SectorGenerator.Generate(seed, Pool);
                var rooms = SectorGenerator.GenerateWithBoss(seed, Pool, boss);
                Assert.AreEqual(plain.Length, rooms.Length, "seed " + seed);
                Assert.AreEqual(boss, rooms[rooms.Length - 1], "seed " + seed);
                Assert.AreEqual(1, rooms.Count(r => r == boss), "seed " + seed);
                Assert.AreEqual(SectorGenerator.Capsule, rooms[0]);
                CollectionAssert.AreEqual(plain.Take(plain.Length - 1), rooms.Take(rooms.Length - 1));
            }
        }

        [Test]
        public void WithBoss_BossInsideThePool_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SectorGenerator.GenerateWithBoss(1, Pool, Pool));
            Assert.Throws<ArgumentOutOfRangeException>(() => SectorGenerator.GenerateWithBoss(1, Pool, SectorGenerator.Capsule));
            Assert.Throws<ArgumentOutOfRangeException>(() => SectorGenerator.GenerateWithBoss(1, Pool, -1));
        }

        [Test]
        public void InvalidArguments_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SectorGenerator.Generate(1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => SectorGenerator.Generate(1, 3, 5, 4));
        }
    }
}
