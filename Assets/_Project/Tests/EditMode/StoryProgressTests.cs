using System.Collections.Generic;
using LastResort.Core;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    public sealed class StoryProgressTests
    {
        [Test]
        public void FirstAttempt_UnlocksOnlyFirstMemory_AndSetsBaseline()
        {
            var story = new StoryProgress();
            var result = story.EndAttempt(new CycleDepth(1, 3), false);
            Assert.IsFalse(result.Advanced);
            Assert.AreEqual(0, result.AdvanceMemory);
            Assert.AreEqual(VoiceEvent.DeathNoAdvance, result.Voice);
            Assert.IsTrue(story.IsUnlocked(1));
            Assert.AreEqual(1, story.Data.unlockedMemories.Count);
            Assert.AreEqual(3, story.Data.bestDepth);
        }

        [Test]
        public void DeathWithoutAdvance_OnlyYieldsVoice()
        {
            var story = new StoryProgress();
            story.EndAttempt(new CycleDepth(1, 4), false);
            story.MarkSeen(1);
            var result = story.EndAttempt(new CycleDepth(1, 4), false);
            Assert.IsFalse(result.Advanced);
            Assert.AreEqual(VoiceEvent.DeathNoAdvance, result.Voice);
            Assert.IsEmpty(story.Pending());
            result = story.EndAttempt(new CycleDepth(1, 2), false);
            Assert.IsFalse(result.Advanced);
            Assert.IsEmpty(story.Pending());
        }

        [Test]
        public void Advance_UnlocksMemoriesInOrder_2_3_5_6()
        {
            var story = new StoryProgress();
            story.EndAttempt(new CycleDepth(1, 1), false);
            var order = new List<int>();
            for (int depth = 2; depth <= 6; depth++)
            {
                var result = story.EndAttempt(new CycleDepth(1, depth), false);
                Assert.IsTrue(result.Advanced);
                Assert.AreEqual(VoiceEvent.DeathAdvance, result.Voice);
                if (result.AdvanceMemory != 0) order.Add(result.AdvanceMemory);
            }
            CollectionAssert.AreEqual(new[] { 2, 3, 5, 6 }, order);
        }

        [Test]
        public void Advance_AfterAllUnlocked_UnlocksNothingMore()
        {
            var story = new StoryProgress();
            story.EndAttempt(new CycleDepth(1, 0), false);
            for (int depth = 1; depth <= 4; depth++) story.EndAttempt(new CycleDepth(1, depth), false);
            var result = story.EndAttempt(new CycleDepth(1, 5), false);
            Assert.IsTrue(result.Advanced);
            Assert.AreEqual(0, result.AdvanceMemory);
        }

        [Test]
        public void CompletedSector_HasNoDeathVoice()
        {
            var story = new StoryProgress();
            story.EndAttempt(new CycleDepth(1, 2), false);
            var result = story.EndAttempt(new CycleDepth(1, 9), true);
            Assert.IsNull(result.Voice);
        }

        [Test]
        public void Midpoint_UnlocksMemory4_OnlyFromHalfTheSector()
        {
            var story = new StoryProgress();
            Assert.AreEqual(5, StoryProgress.MidpointRoom(10));
            Assert.IsFalse(story.OnRoomEntered(new CycleDepth(1, 4), 10));
            Assert.IsFalse(story.IsUnlocked(4));
            Assert.IsTrue(story.OnRoomEntered(new CycleDepth(1, 5), 10));
            Assert.IsTrue(story.IsUnlocked(4));
            Assert.IsFalse(story.OnRoomEntered(new CycleDepth(1, 6), 10));
        }

        [Test]
        public void BossDefeated_UnlocksMemory7()
        {
            var story = new StoryProgress();
            Assert.IsTrue(story.OnBossDefeated(1));
            Assert.IsTrue(story.IsUnlocked(7));
            Assert.IsFalse(story.OnBossDefeated(1));
        }

        [Test]
        public void Pending_IsSortedAndDropsSeen()
        {
            var story = new StoryProgress();
            story.Unlock(7);
            story.Unlock(1);
            story.Unlock(4);
            CollectionAssert.AreEqual(new[] { 1, 4, 7 }, story.Pending());
            Assert.IsTrue(story.MarkSeen(4));
            Assert.IsFalse(story.MarkSeen(4));
            CollectionAssert.AreEqual(new[] { 1, 7 }, story.Pending());
        }

        [Test]
        public void PickVoice_TakesLeastSpoken_TiesByOrder()
        {
            var story = new StoryProgress();
            var ids = new List<string> { "a", "b", "c" };
            Assert.AreEqual(0, story.PickVoice(ids));
            story.RecordVoice("a");
            Assert.AreEqual(1, story.PickVoice(ids));
            story.RecordVoice("b");
            story.RecordVoice("c");
            Assert.AreEqual(0, story.PickVoice(ids));
            Assert.AreEqual(1, story.VoiceCount("a"));
            Assert.AreEqual(-1, story.PickVoice(new List<string>()));
        }

        [Test]
        public void Progress_SurvivesJsonRoundTrip()
        {
            var story = new StoryProgress();
            story.EndAttempt(new CycleDepth(1, 2), false);
            story.EndAttempt(new CycleDepth(1, 5), false);
            story.MarkSeen(1);
            story.RecordVoice("v1");
            var copy = new StoryProgress(JsonUtility.FromJson<ProgressData>(JsonUtility.ToJson(story.Data)));
            Assert.IsTrue(copy.IsUnlocked(2));
            Assert.IsTrue(copy.IsSeen(1));
            Assert.AreEqual(1, copy.VoiceCount("v1"));
            Assert.AreEqual(5, copy.Data.bestDepth);
            Assert.AreEqual(2, copy.Data.attempts);
        }
    }
}
