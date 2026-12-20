using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEditor;

namespace LastResort.Tests
{
    /// <summary>Fatia 4.2: as 22 memórias nos dados do jogo, os gatilhos da bíblia e a Voz dos setores 2 e 3.</summary>
    public sealed class MemoriesTests
    {
        const string DataDir = "Assets/_Project/Dados/";
        // O progresso real do dono (cópia): 2 memórias vistas, 3 tentativas, até a sala 4 do setor 1.
        const string OwnerSave = "{\"version\":1,\"progress\":{\"unlockedMemories\":[1,2],\"seenMemories\":[1,2],\"voiceIds\":[\"voz_inicio\",\"voz_morte_a\"],\"voiceCounts\":[1,1],\"bestDepth\":4,\"attempts\":3,\"sectorsCompleted\":0,\"bestClearSeconds\":0.0}}";

        static SectorCatalog Campaign => AssetDatabase.LoadAssetAtPath<SectorCatalog>(DataDir + "Setores/CatalogoSetores.asset");
        static MemoryCatalog Memories => AssetDatabase.LoadAssetAtPath<MemoryCatalog>(DataDir + "CatalogoMemorias.asset");
        static StoryProgress Story(ProgressData data = null) => new StoryProgress(data, Campaign.Memories());

        [Test]
        public void TheCatalogHasAll22Memories_WithProvisionalTextAndArt()
        {
            for (int n = 1; n <= StoryProgress.TotalMemories; n++)
            {
                var m = Memories.Find(n);
                Assert.IsNotNull(m, "memória " + n);
                Assert.IsNotNull(m.illustration, "ilustração da " + n);
                Assert.IsNotEmpty(m.narration, "narração da " + n);
                Assert.IsTrue(m.illustrationIsPlaceholder, "ilustração provisória da " + n);
                if (n >= 2 && n <= 7) Assert.IsTrue(m.narrationIsPlaceholder, "texto provisório da " + n);
                if (n >= 8) Assert.IsFalse(m.narrationIsPlaceholder, "texto aprovado da " + n);
            }
            Assert.AreEqual(22, Memories.memories.Select(m => m.number).Distinct().Count());
        }

        [Test]
        public void TriggersCoverMemories1To20Once_And21And22Wait()
        {
            var all = new List<int> { StoryProgress.FirstReprintMemory };
            foreach (var m in Campaign.Memories())
                all.AddRange(m.advance.Concat(new[] { m.entry, m.midpoint, m.boss }).Where(n => n != 0));
            CollectionAssert.AreEquivalent(Enumerable.Range(1, 20), all);
            Assert.AreEqual(21, StoryProgress.WifeMemory);
            Assert.AreEqual(22, StoryProgress.FinalMemory);
        }

        [Test]
        public void BibleTriggersPerSector()
        {
            var sectors = Campaign.Memories();
            Assert.AreEqual(8, sectors[1].entry);
            Assert.AreEqual(12, sectors[1].midpoint);
            Assert.AreEqual(14, sectors[1].boss);
            CollectionAssert.AreEqual(new[] { 9, 10, 11, 13 }, sectors[1].advance);
            Assert.AreEqual(15, sectors[2].entry);
            Assert.AreEqual(19, sectors[2].midpoint);
            Assert.AreEqual(0, sectors[2].boss, "o fim do setor 3 é da fatia 4.3");
            CollectionAssert.AreEqual(new[] { 16, 17, 18, 20 }, sectors[2].advance);
        }

        /// <summary>Uma tentativa que sempre vai um pouco mais longe: todas as memórias saem, cada uma uma vez, na ordem de avanço.</summary>
        [Test]
        public void EveryMemoryIsReleasedOnce_AdvanceInOrder()
        {
            var story = Story();
            var advance = new List<int>();

            story.EndAttempt(new CycleDepth(1, 2), false); // primeira tentativa: só a marca e a memória 1
            int[] sizes = { 12, 12, 12 };
            for (int sector = 1; sector <= 3; sector++)
            {
                for (int room = 1; room < sizes[sector - 1]; room++)
                {
                    int adv = story.EndAttempt(new CycleDepth(sector, room), false).AdvanceMemory;
                    if (adv != 0) advance.Add(adv);
                    story.OnRoomEntered(new CycleDepth(sector, room), sizes[sector - 1]);
                }
                story.OnBossDefeated(sector);
                if (sector < 3) { var door = story.OnSectorDoor(sector + 1); if (door.AdvanceMemory != 0) advance.Add(door.AdvanceMemory); }
            }
            // Gatilhos de memória sem repetir.
            CollectionAssert.AllItemsAreUnique(story.Data.unlockedMemories);
            Assert.AreEqual(20, story.Data.unlockedMemories.Count);
            CollectionAssert.AreEqual(new[] { 2, 3, 5, 6, 9, 10, 11, 13, 16, 17, 18, 20 }, advance, "avanço na ordem da bíblia");
            CollectionAssert.IsSupersetOf(story.Data.unlockedMemories, new[] { 4, 7, 8, 12, 14, 15, 19 });
            CollectionAssert.DoesNotContain(story.Data.unlockedMemories, 21);
            CollectionAssert.DoesNotContain(story.Data.unlockedMemories, 22);
        }

        [Test]
        public void EachMemoryAppearsOnlyOnce_NothingRepeats()
        {
            var story = Story();
            Assert.IsTrue(story.OnSectorDoor(2).AdvanceMemory == 0);
            Assert.IsFalse(story.Unlock(8), "a 8 já saiu pela porta");
            story.OnSectorDoor(2);
            story.OnSectorDoor(2);
            Assert.AreEqual(1, story.Data.unlockedMemories.Count(n => n == 8));
            Assert.IsTrue(story.MarkSeen(8));
            Assert.IsFalse(story.MarkSeen(8));
            CollectionAssert.DoesNotContain(story.Pending(), 8);
        }

        [Test]
        public void EntryMidpointAndBossTriggers_AlsoWithTwelveRooms()
        {
            var story = Story();
            story.OnSectorDoor(2);
            CollectionAssert.AreEqual(new[] { 8 }, story.Pending());
            Assert.IsFalse(story.OnRoomEntered(new CycleDepth(2, 5), 12), "antes da metade");
            Assert.IsTrue(story.OnRoomEntered(new CycleDepth(2, 6), 12), "a metade de 12 salas é a sala 6");
            Assert.IsFalse(story.OnRoomEntered(new CycleDepth(2, 7), 12), "só uma vez");
            Assert.IsTrue(story.IsUnlocked(12));
            Assert.IsTrue(story.OnBossDefeated(2));
            Assert.IsFalse(story.OnBossDefeated(2));
            story.OnSectorDoor(3);
            CollectionAssert.AreEqual(new[] { 8, 12, 14, 15 }, story.Pending(), "ordem de número: 14 antes da 15");
            Assert.IsTrue(story.OnRoomEntered(new CycleDepth(3, 6), 12));
            Assert.IsTrue(story.IsUnlocked(19));
            Assert.IsFalse(story.OnBossDefeated(3), "o chefão 3 não libera memória nesta fatia");
            Assert.IsFalse(story.IsUnlocked(21));
        }

        [Test]
        public void OwnerProgress_NothingLostNothingReappearsAsNew()
        {
            var data = ProgressStore.Deserialize(OwnerSave);
            var before = new List<int>(data.seenMemories);
            var story = Story(data);
            CollectionAssert.AreEqual(before, story.Data.seenMemories);
            CollectionAssert.IsEmpty(story.Pending(), "o que ele já viu não volta como nova");
            Assert.AreEqual(3, story.Data.attempts);
            Assert.IsTrue(story.IsSeen(1) && story.IsSeen(2));
            // Reabrir a mesma memória não a libera de novo.
            Assert.IsFalse(story.Unlock(1));
            Assert.IsFalse(story.Unlock(2));
            // As novas chegam depois das velhas e sem repetir.
            Assert.AreEqual(3, story.EndAttempt(new CycleDepth(1, 6), false).AdvanceMemory);
            CollectionAssert.AreEqual(new[] { 3 }, story.Pending());
        }

        [Test]
        public void MemoriesWithoutContentCannotBeSeen_21And22ExistForTheNextSlice()
        {
            var story = Story();
            Assert.IsNotNull(Memories.Find(StoryProgress.WifeMemory));
            Assert.IsNotNull(Memories.Find(StoryProgress.FinalMemory));
            Assert.IsFalse(story.IsUnlocked(21) || story.IsUnlocked(22));
            Assert.IsTrue(story.Unlock(21), "a 4.3 libera pelo código");
            Assert.IsFalse(story.Unlock(21));
        }

        [Test]
        public void VoiceOfSectors2And3_HasEveryMomentAndTheNoiseGrows()
        {
            var sectors = Campaign.sectors;
            foreach (int number in new[] { 2, 3 })
            {
                var voice = sectors[number - 1].voice;
                Assert.IsNotNull(voice, "Voz do setor " + number);
                foreach (var ev in new[] { VoiceEvent.SectorEntry, VoiceEvent.BossIntro, VoiceEvent.BossDefeated, VoiceEvent.EnemyNoise })
                    Assert.IsNotEmpty(voice.ForEvent(ev), "setor " + number + " sem " + ev);
                Assert.IsTrue(voice.lines.Where(l => l.voiceEvent != VoiceEvent.BossCall).All(l => !l.textIsPlaceholder), "textos aprovados em 2026-12-19 (o chamado do chefão 2 é provisório, 4.6)");
                Assert.AreEqual(voice.lines.Length, voice.lines.Select(l => l.id).Distinct().Count());
            }
            var words = sectors[1].voice.ForEvent(VoiceEvent.EnemyNoise);
            Assert.IsTrue(words.All(l => !l.text.Trim('…').Contains(' ')), "setor 2: palavras soltas");
            var phrases = sectors[2].voice.ForEvent(VoiceEvent.EnemyNoise);
            Assert.IsTrue(phrases.All(l => l.text.Contains(' ') && l.text.EndsWith(".")), "setor 3: frases inteiras");
            Assert.IsEmpty(sectors[0].voice.ForEvent(VoiceEvent.EnemyNoise), "no setor 1 só há ruído sem palavras");
            StringAssert.Contains("interferência do inimigo", sectors[2].voice.ForEvent(VoiceEvent.SectorEntry)[0].text.ToLowerInvariant());
        }

        [Test]
        public void Sector3MemoriesAreDisputedByTheVoice()
        {
            for (int n = 15; n <= 20; n++)
            {
                var line = Memories.Find(n).doubtLine;
                Assert.IsNotNull(line, "memória " + n);
                StringAssert.Contains("não confie", line.text.ToLowerInvariant());
            }
            for (int n = 1; n <= 14; n++) Assert.IsNull(Memories.Find(n).doubtLine, "memória " + n);
            Assert.IsNull(Memories.Find(21).doubtLine);
        }
    }
}
