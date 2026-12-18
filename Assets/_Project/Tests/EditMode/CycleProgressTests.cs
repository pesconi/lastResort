using System.IO;
using LastResort.Core;
using NUnit.Framework;

namespace LastResort.Tests
{
    /// <summary>Fatia 4.1: o ciclo de setores na história, no save (versão 2) e na medição.</summary>
    public sealed class CycleProgressTests
    {
        // Os gatilhos da bíblia para o ciclo inteiro.
        static SectorMemories[] Bible() => new[]
        {
            new SectorMemories { midpoint = 4, boss = 7, advance = new[] { 2, 3, 5, 6 } },
            new SectorMemories { entry = 8, midpoint = 12, boss = 14, advance = new[] { 9, 10, 11, 13 } },
            new SectorMemories { entry = 15, midpoint = 19, advance = new[] { 16, 17, 18, 20 } },
        };

        static StoryProgress Story(int sector = 0, int room = -1) =>
            new StoryProgress(new ProgressData { deepestSector = sector, bestDepth = room }, Bible());

        [Test]
        public void SectorComesBeforeRoomInDepth()
        {
            Assert.IsTrue(new CycleDepth(2, 0) > new CycleDepth(1, 9));
            Assert.IsTrue(new CycleDepth(2, 1) > new CycleDepth(2, 0));
            Assert.IsTrue(CycleDepth.None < new CycleDepth(1, 0));
        }

        [Test]
        public void PlanDrivesTheGenerator()
        {
            var plan = new SectorPlan(2, 3, 4, 5, 5);
            for (int seed = 0; seed < 50; seed++)
            {
                var rooms = SectorGenerator.Generate(seed, plan);
                Assert.AreEqual(5, rooms.Length);
                Assert.AreEqual(0, rooms[0]);
                Assert.AreEqual(4, rooms[4]);
                CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, new[] { rooms[1], rooms[2], rooms[3] });
                CollectionAssert.AreEqual(rooms, SectorGenerator.Generate(seed, plan));
            }
            var first = new SectorPlan(1, 10, 11);
            CollectionAssert.AreEqual(SectorGenerator.GenerateWithBoss(42, 10, 11), SectorGenerator.Generate(42, first), "o setor 1 não muda");
        }

        [Test]
        public void DoorOfNextSector_UnlocksAdvanceAndEntryMemories()
        {
            var story = Story(1, 5);
            var result = story.OnSectorDoor(2);
            Assert.IsTrue(result.Advanced);
            Assert.AreEqual(2, result.AdvanceMemory);
            CollectionAssert.AreEqual(new[] { 2, 8 }, story.Pending());
            Assert.AreEqual(new CycleDepth(2, 0), story.Best);
            Assert.AreEqual(1, story.Data.sectorsCompleted);
            Assert.AreEqual(0, story.Data.attempts, "passar a porta não encerra a tentativa");
        }

        [Test]
        public void OneAdvanceMemoryPerAttempt_DoorOrReprint()
        {
            var story = Story(1, 5);
            story.OnSectorDoor(2);
            var result = story.EndAttempt(new CycleDepth(2, 3), false);
            Assert.AreEqual(0, result.AdvanceMemory);
            Assert.IsTrue(result.Advanced, "a tentativa avançou, e a Voz sabe");
            Assert.AreEqual(VoiceEvent.DeathAdvance, result.Voice);
            Assert.AreEqual(new CycleDepth(2, 3), story.Best);
            Assert.AreEqual(3, story.EndAttempt(new CycleDepth(2, 4), false).AdvanceMemory, "a seguinte libera a próxima");
        }

        [Test]
        public void DoorWithoutGoingFurther_UnlocksNoAdvance()
        {
            var story = Story(3, 2);
            Assert.AreEqual(0, story.OnSectorDoor(2).AdvanceMemory);
            Assert.IsFalse(story.IsUnlocked(2));
            Assert.AreEqual(new CycleDepth(3, 2), story.Best);
        }

        [Test]
        public void FirstAttemptOnlySetsTheMark_EvenAcrossSectors()
        {
            var story = Story();
            Assert.AreEqual(0, story.OnSectorDoor(2).AdvanceMemory);
            var result = story.EndAttempt(new CycleDepth(2, 3), false);
            Assert.IsFalse(result.Advanced);
            Assert.AreEqual(0, result.AdvanceMemory);
            Assert.AreEqual(new CycleDepth(2, 3), story.Best);
        }

        [Test]
        public void LaterAdvanceMemoriesWaitForTheirSector()
        {
            var story = Story(1, 3);
            foreach (int memory in new[] { 2, 3, 5, 6 }) story.Unlock(memory);
            Assert.AreEqual(0, story.EndAttempt(new CycleDepth(1, 4), false).AdvanceMemory);
            Assert.AreEqual(9, story.OnSectorDoor(2).AdvanceMemory);
        }

        [Test]
        public void AbandonedAttemptDoesNotLeakIntoTheNext()
        {
            var story = Story(1, 5);
            story.OnSectorDoor(2);
            story.AbandonAttempt();
            Assert.AreEqual(3, story.EndAttempt(new CycleDepth(2, 1), false).AdvanceMemory);
        }

        [Test]
        public void EachSectorHasItsOwnTriggers()
        {
            var story = Story();
            Assert.IsTrue(story.OnRoomEntered(new CycleDepth(2, 5), 10));
            Assert.IsTrue(story.OnBossDefeated(2));
            CollectionAssert.AreEqual(new[] { 12, 14 }, story.Pending());
            Assert.IsFalse(story.OnBossDefeated(3), "gatilho sem memória");
            Assert.IsFalse(story.OnBossDefeated(9), "setor que não existe");
        }

        // ------------------------------------------------------------------ Save

        const string V1 = "{\"version\":1,\"progress\":{\"unlockedMemories\":[1,2,4,7],\"seenMemories\":[1,2],\"voiceIds\":[\"voz_inicio\",\"voz_morte_a\"],"
                          + "\"voiceCounts\":[1,3],\"bestDepth\":8,\"attempts\":12,\"sectorsCompleted\":2,\"bestClearSeconds\":139.5}}";

        [Test]
        public void Version1_MigratesWithoutLosingAnything()
        {
            var data = ProgressStore.Deserialize(V1);
            Assert.IsNotNull(data);
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 7 }, data.unlockedMemories);
            CollectionAssert.AreEqual(new[] { 1, 2 }, data.seenMemories);
            CollectionAssert.AreEqual(new[] { "voz_inicio", "voz_morte_a" }, data.voiceIds);
            CollectionAssert.AreEqual(new[] { 1, 3 }, data.voiceCounts);
            Assert.AreEqual(1, data.deepestSector);
            Assert.AreEqual(8, data.bestDepth);
            Assert.AreEqual(12, data.attempts);
            Assert.AreEqual(2, data.sectorsCompleted);
            Assert.AreEqual(139.5f, data.bestClearSeconds, 0.001f);
            Assert.AreEqual(0, data.body.currency);
            Assert.IsEmpty(data.body.purchases);

            string v2 = ProgressStore.Serialize(data);
            StringAssert.Contains("\"version\": 2", v2);
            Assert.AreEqual(v2, ProgressStore.Serialize(ProgressStore.Deserialize(v2)), "gravar e ler de novo não muda nada");
        }

        [Test]
        public void Version1_WithoutAnyAttempt_StaysWithoutMark()
        {
            var data = ProgressStore.Deserialize("{\"version\":1,\"progress\":{\"voiceIds\":[\"voz_inicio\"],\"voiceCounts\":[1],\"bestDepth\":-1}}");
            Assert.AreEqual(0, data.deepestSector);
            Assert.IsTrue(new StoryProgress(data).Best.IsNone);
        }

        [Test]
        public void LoadingVersion1_KeepsACopyOfTheOriginal()
        {
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-v1-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string path = Path.Combine(folder, ProgressStore.FileName);
                File.WriteAllText(path, V1);
                var data = ProgressStore.Load(path, out var status);
                Assert.AreEqual(LoadStatus.Loaded, status);
                Assert.IsTrue(ProgressStore.Save(path, data));
                Assert.AreEqual(V1, File.ReadAllText(path + ProgressStore.BackupSuffix + "1"));
                Assert.AreEqual(8, ProgressStore.Load(path, out _).bestDepth);
            }
            finally { Directory.Delete(folder, true); }
        }

        [Test]
        public void Version2_KeepsAll22MemoriesAndTheBodySpace()
        {
            var data = new ProgressData { deepestSector = 3, bestDepth = 4, bestCycleSeconds = 1800f };
            for (int m = 1; m <= StoryProgress.TotalMemories; m++) data.unlockedMemories.Add(m);
            data.unlockedMemories.Add(23);
            data.body.currency = 40;
            data.body.purchases.Add(new BodyPurchase { id = "vida", level = 2 });
            data.body.purchases.Add(new BodyPurchase { id = "vida", level = 1 });
            data.body.purchases.Add(new BodyPurchase { id = "", level = 1 });
            var back = ProgressStore.Deserialize(ProgressStore.Serialize(data));
            Assert.AreEqual(22, back.unlockedMemories.Count);
            Assert.AreEqual(3, back.deepestSector);
            Assert.AreEqual(1800f, back.bestCycleSeconds);
            Assert.AreEqual(40, back.body.currency);
            Assert.AreEqual(1, back.body.purchases.Count);
            Assert.AreEqual(2, back.body.purchases[0].level);
        }

        // ------------------------------------------------------------------ Medição

        [Test]
        public void SummarySplitsBySector_AndOldLinesAreSector1()
        {
            var cycle = new AttemptReport { outcome = AttemptReport.Death, deathCause = "X", deepestSector = 2 };
            cycle.rooms.Add(new RoomReport { sector = 1, index = 1, room = "Doca", seconds = 60f, cleared = true });
            cycle.rooms.Add(new RoomReport { sector = 1, index = 2, room = "Posto", seconds = 40f, cleared = true });
            cycle.rooms.Add(new RoomReport { sector = 2, index = 1, room = "Doca", seconds = 10f });
            const string old = "{\"outcome\":\"setor completo\",\"playSeconds\":30.0,\"rooms\":[{\"index\":1,\"room\":\"Doca\",\"seconds\":30.0,\"cleared\":true}]}";
            var s = AttemptSummary.FromLines(new[] { cycle.ToJsonLine(), old });
            Assert.AreEqual(2, s.Sectors[1].visits);
            Assert.AreEqual(2, s.Sectors[1].clears);
            Assert.AreEqual(65f, s.Sectors[1].AverageClearSeconds, 0.01f);
            Assert.AreEqual(30f, s.Sectors[1].bestClearSeconds, 0.01f);
            Assert.AreEqual(1, s.Sectors[2].deaths);
            Assert.AreEqual(2, s.Rooms["Doca"].visits);
            Assert.AreEqual(1, s.Rooms[AttemptSummary.RoomKey(2, "Doca")].deaths);
            Assert.AreEqual(1, s.Wins);
            Assert.AreEqual(0, s.CycleWins);
            StringAssert.Contains("setor 2: 1 entradas", s.Format());
        }
    }
}
