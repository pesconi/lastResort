using System.IO;
using LastResort.Core;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Fatia 4.3: o final trágico como máquina de estados e o campo novo do save.</summary>
    public sealed class FinalTests
    {
        static readonly FinalStage[] Order =
        {
            FinalStage.Corridor, FinalStage.WifeMemory, FinalStage.Approach, FinalStage.Reveal,
            FinalStage.FinalMemory, FinalStage.Credits, FinalStage.Done,
        };

        static bool Fire(FinalSequence s, int step)
        {
            switch (step)
            {
                case 0: return s.WifeReached();
                case 1: return s.WifeMemoryClosed();
                case 2: return s.ButtonPressed();
                case 3: return s.RevealFinished();
                case 4: return s.FinalMemoryClosed();
                default: return s.CreditsFinished();
            }
        }

        [Test]
        public void WalksTheStagesInOrder()
        {
            var s = new FinalSequence();
            Assert.AreEqual(FinalStage.Corridor, s.Stage);
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(Fire(s, i), "passo " + i);
                Assert.AreEqual(Order[i + 1], s.Stage);
            }
        }

        [Test]
        public void NeverSkipsAStage()
        {
            // Em cada etapa, só o passo certo funciona; qualquer outro devolve falso e não muda nada.
            for (int at = 0; at < 6; at++)
                for (int step = 0; step < 6; step++)
                {
                    if (step == at) continue;
                    var s = new FinalSequence();
                    for (int i = 0; i < at; i++) Fire(s, i);
                    var before = s.Stage;
                    Assert.IsFalse(Fire(s, step), "etapa " + at + " passo " + step);
                    Assert.AreEqual(before, s.Stage);
                }
        }

        [Test]
        public void ButtonOnlyAfterTheWifeMemory()
        {
            var s = new FinalSequence();
            Assert.IsFalse(s.ButtonPressed());
            s.WifeReached();
            Assert.IsFalse(s.ButtonPressed(), "durante a memória da esposa");
            s.WifeMemoryClosed();
            Assert.IsFalse(s.FilterDown);
            Assert.IsTrue(s.ButtonPressed());
            Assert.IsTrue(s.FilterDown);
        }

        [Test]
        public void NeverGoesBackAndStaysDone()
        {
            var s = new FinalSequence();
            for (int i = 0; i < 6; i++) Fire(s, i);
            Assert.AreEqual(FinalStage.Done, s.Stage);
            for (int i = 0; i < 6; i++) Assert.IsFalse(Fire(s, i));
            Assert.AreEqual(FinalStage.Done, s.Stage);
            Assert.IsTrue(s.FilterDown);
        }

        [Test]
        public void PlayerIsFreeOnlyWhileWalking()
        {
            var s = new FinalSequence();
            Assert.IsTrue(s.PlayerFree);
            s.WifeReached();
            Assert.IsFalse(s.PlayerFree);
            s.WifeMemoryClosed();
            Assert.IsTrue(s.PlayerFree);
            s.ButtonPressed();
            Assert.IsFalse(s.PlayerFree);
        }

        [Test]
        public void TheWifeCanNeverBeHurt() => Assert.IsFalse(FinalSequence.WifeCanBeHurt);

        [Test]
        public void FirstCycleFlagSurvivesTheSaveAndOldSavesReadFalse()
        {
            var progress = new StoryProgress();
            Assert.IsFalse(progress.FirstCycleCompleted);
            int changes = 0;
            progress.Changed += () => changes++;
            progress.CompleteFirstCycle();
            progress.CompleteFirstCycle();
            Assert.IsTrue(progress.FirstCycleCompleted);
            Assert.AreEqual(1, changes, "avisa o salvamento uma vez só");

            string path = Path.Combine(Path.GetTempPath(), "lr-final-" + System.Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ProgressStore.Save(path, progress.Data);
                Assert.IsTrue(ProgressStore.Load(path, out _).firstCycleCompleted);
                // Versões 1 e 2 sem o campo novo seguem válidas.
                foreach (int version in new[] { 1, 2 })
                {
                    File.WriteAllText(path, "{\"version\":" + version + ",\"progress\":{\"attempts\":3,\"unlockedMemories\":[1,4],\"seenMemories\":[1]}}");
                    var old = ProgressStore.Load(path, out var status);
                    Assert.AreEqual(LoadStatus.Loaded, status, "versão " + version);
                    Assert.IsFalse(old.firstCycleCompleted);
                    Assert.AreEqual(3, old.attempts);
                }
            }
            finally
            {
                foreach (var f in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(path) + "*")) File.Delete(f);
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
