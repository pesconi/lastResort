using System.IO;
using LastResort.Core;
using NUnit.Framework;

namespace LastResort.Tests
{
    /// <summary>Progresso em disco (fatia 3.5): ida e volta, arquivo ausente, corrompido, de versão futura e editado à mão.</summary>
    public sealed class ProgressStoreTests
    {
        string folder;
        string path;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "LastResortTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, ProgressStore.FileName);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        static ProgressData Sample()
        {
            var story = new StoryProgress();
            story.EndAttempt(new CycleDepth(1, 3), false);
            story.EndAttempt(new CycleDepth(1, 5), false);
            story.MarkSeen(1);
            story.RecordVoice("voz_a");
            story.RecordVoice("voz_a");
            story.RecordVoice("voz_b");
            story.EndAttempt(new CycleDepth(1, 9), true);
            story.RecordClearTime(1234.5f);
            return story.Data;
        }

        [Test]
        public void SaveThenLoad_RoundTripsEveryField()
        {
            var data = Sample();
            Assert.IsTrue(ProgressStore.Save(path, data));
            var loaded = ProgressStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Loaded, status);
            CollectionAssert.AreEqual(data.unlockedMemories, loaded.unlockedMemories);
            CollectionAssert.AreEqual(data.seenMemories, loaded.seenMemories);
            CollectionAssert.AreEqual(data.voiceIds, loaded.voiceIds);
            CollectionAssert.AreEqual(data.voiceCounts, loaded.voiceCounts);
            Assert.AreEqual(9, loaded.bestDepth);
            Assert.AreEqual(3, loaded.attempts);
            Assert.AreEqual(1, loaded.sectorsCompleted);
            Assert.AreEqual(1234.5f, loaded.bestClearSeconds, 0.001f);
        }

        [Test]
        public void SavedFile_CarriesFormatVersion()
        {
            ProgressStore.Save(path, Sample());
            StringAssert.Contains("\"version\": " + ProgressStore.CurrentVersion, File.ReadAllText(path));
        }

        [Test]
        public void Save_OverwritesExistingFile_WithoutLeavingTemp()
        {
            ProgressStore.Save(path, new ProgressData());
            Assert.IsTrue(ProgressStore.Save(path, Sample()));
            Assert.AreEqual(3, ProgressStore.Load(path, out _).attempts);
            Assert.IsFalse(File.Exists(path + ".tmp"));
        }

        [Test]
        public void MissingFile_GivesFreshProgress()
        {
            var loaded = ProgressStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Missing, status);
            Assert.AreEqual(-1, loaded.bestDepth);
            Assert.AreEqual(0, loaded.attempts);
            Assert.IsEmpty(loaded.unlockedMemories);
        }

        [TestCase("{ isto não é json")]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("null")]
        [TestCase("{\"version\": 1}")]
        [TestCase("\u0000\u0001\u0002lixo binário")]
        public void CorruptedFile_GivesFreshProgress_AndKeepsBackup(string content)
        {
            File.WriteAllText(path, content);
            var loaded = ProgressStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Corrupted, status);
            Assert.AreEqual(0, loaded.attempts);
            Assert.IsEmpty(loaded.unlockedMemories);
            Assert.IsTrue(File.Exists(path + ProgressStore.CorruptSuffix));
        }

        [Test]
        public void TruncatedFile_IsTreatedAsCorrupted()
        {
            ProgressStore.Save(path, Sample());
            string full = File.ReadAllText(path);
            File.WriteAllText(path, full.Substring(0, full.Length / 2));
            ProgressStore.Load(path, out var status);
            Assert.AreEqual(LoadStatus.Corrupted, status);
        }

        [Test]
        public void FutureVersion_IsNotTrusted()
        {
            string json = ProgressStore.Serialize(Sample()).Replace("\"version\": " + ProgressStore.CurrentVersion, "\"version\": 99");
            Assert.IsNull(ProgressStore.Deserialize(json));
        }

        [Test]
        public void HandEditedFile_IsSanitized()
        {
            const string json = "{\"version\":1,\"progress\":{\"unlockedMemories\":[1,1,9,-2,4],\"seenMemories\":[4,7],"
                + "\"voiceIds\":[\"a\",\"b\",\"c\"],\"voiceCounts\":[2,-5],\"bestDepth\":-40,\"attempts\":-3}}";
            var data = ProgressStore.Deserialize(json);
            Assert.IsNotNull(data);
            CollectionAssert.AreEqual(new[] { 1, 4 }, data.unlockedMemories);
            CollectionAssert.AreEqual(new[] { 4 }, data.seenMemories);
            CollectionAssert.AreEqual(new[] { "a", "b" }, data.voiceIds);
            CollectionAssert.AreEqual(new[] { 2, 0 }, data.voiceCounts);
            Assert.AreEqual(-1, data.bestDepth);
            Assert.AreEqual(0, data.attempts);
        }

        [Test]
        public void OldFileWithoutNewFields_LoadsWithDefaults()
        {
            const string json = "{\"version\":1,\"progress\":{\"unlockedMemories\":[1],\"seenMemories\":[],\"voiceIds\":[],\"voiceCounts\":[],\"bestDepth\":2,\"attempts\":1}}";
            var data = ProgressStore.Deserialize(json);
            Assert.AreEqual(2, data.bestDepth);
            Assert.AreEqual(0, data.sectorsCompleted);
            Assert.AreEqual(0f, data.bestClearSeconds);
        }

        [Test]
        public void Changed_FiresOnEveryRecordedChange()
        {
            var story = new StoryProgress();
            int changes = 0;
            story.Changed += () => changes++;
            story.EndAttempt(new CycleDepth(1, 2), false);   // tentativa + memória 1
            story.MarkSeen(1);
            story.MarkSeen(1);            // repetida: nada muda
            story.RecordVoice("x");
            Assert.GreaterOrEqual(changes, 3);
            int before = changes;
            story.MarkSeen(1);
            Assert.AreEqual(before, changes);
        }

        [Test]
        public void RecordClearTime_KeepsOnlyTheFastest()
        {
            var story = new StoryProgress();
            Assert.IsTrue(story.RecordClearTime(900f));
            Assert.IsFalse(story.RecordClearTime(1000f));
            Assert.IsTrue(story.RecordClearTime(800f));
            Assert.AreEqual(800f, story.Data.bestClearSeconds);
        }

        [Test]
        public void AttemptReport_AppendsOneJsonLinePerAttempt()
        {
            string reportPath = Path.Combine(folder, "medicao", "tentativas.jsonl");
            var report = new AttemptReport { seed = 7, outcome = AttemptReport.Death, deathCause = "Perseguidor", damageTaken = 120 };
            report.rooms.Add(new RoomReport { index = 0, room = "Cápsula", seconds = 3f });
            Assert.IsTrue(report.AppendTo(reportPath));
            Assert.IsTrue(report.AppendTo(reportPath));
            var lines = File.ReadAllLines(reportPath);
            Assert.AreEqual(2, lines.Length);
            var back = UnityEngine.JsonUtility.FromJson<AttemptReport>(lines[0]);
            Assert.AreEqual("Perseguidor", back.deathCause);
            Assert.AreEqual(120, back.damageTaken);
            Assert.AreEqual("Cápsula", back.rooms[0].room);
        }
    }
}
