using System.IO;
using LastResort.Core;
using LastResort.Combat;
using LastResort.Room;
using NUnit.Framework;
using UnityEditor;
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

        // ---- Corredor novo (D-ARTE-10): camada por cima do antigo, escolhida ao abrir ----

        const string CorridorPath = "Assets/_Project/Salas/Final/Corredor.prefab";

        static FinalScenery Scenery()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CorridorPath);
            Assert.IsNotNull(prefab, CorridorPath);
            var scenery = prefab.GetComponentInChildren<FinalScenery>(true);
            Assert.IsNotNull(scenery, "o corredor não tem o cenário novo");
            return scenery;
        }

        static Transform Part(string name)
        {
            foreach (var t in Scenery().GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            Assert.Fail("Falta a peça " + name);
            return null;
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [Test]
        public void TheNewCorridorSleepsInThePrefabAndNobodyThereCanBeHurt()
        {
            Assert.IsFalse(Scenery().gameObject.activeSelf, "com -lr-visual-antigo o corredor antigo abre sozinho");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CorridorPath);
            Assert.IsEmpty(prefab.GetComponentsInChildren<Combatant>(true));
        }

        [Test]
        public void TheCapsulesNeverCoverTheButtonNorHoldThePlayer()
        {
            var button = Part("Botao").position;
            // Câmera fixa a 45 graus: o que fica entre ela e o botão está na direção (-1, -1) do chão.
            var toCamera = new Vector2(-1f, -1f).normalized;
            foreach (var name in new[] { "Capsula (Menino)", "Capsula (Menina)" })
            {
                var at = Part(name).position;
                Assert.Greater(Flat(at, button), 2.6f, name + ": sem espaço para andar em volta do botão");
                var offset = new Vector2(at.x - button.x, at.z - button.z);
                float side = Mathf.Abs(offset.x * toCamera.y - offset.y * toCamera.x);
                Assert.Greater(side, 1.2f, name + " fica na frente do botão");
            }
            Assert.Greater(Flat(Part("Capsula (Menino)").position, Part("Capsula (Menina)").position), 3f, "o jogador não passa entre as cápsulas");
        }

        [Test]
        public void TheBloodStaysAwayFromTheFamily()
        {
            foreach (var stain in new[] { "Mancha A", "Mancha B", "Pingos" })
                foreach (var person in new[] { "Esposa", "Capsula (Menino)", "Capsula (Menina)" })
                    Assert.Greater(Flat(Part(stain).position, Part(person).position), 2f, stain + " perto de " + person);
        }

        [Test]
        public void TheFamilyBreathesWhileTheGameIsStopped()
        {
            var animators = Scenery().GetComponentsInChildren<Animator>(true);
            Assert.AreEqual(3, animators.Length, "esposa, menino e menina");
            foreach (var animator in animators)
            {
                Assert.AreEqual(AnimatorUpdateMode.UnscaledTime, animator.updateMode, animator.name);
                Assert.AreEqual(AnimatorCullingMode.AlwaysAnimate, animator.cullingMode, animator.name);
                Assert.IsNotNull(animator.runtimeAnimatorController, animator.name);
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                    if (clip.name != "chegada") Assert.IsTrue(clip.isLooping, clip.name); // a chegada é um gesto só
            }
        }

        [Test]
        public void TheMockOnlyExistsInItsOwnTestShortcut()
        {
            foreach (TestStartMode mode in System.Enum.GetValues(typeof(TestStartMode)))
            {
                Assert.IsFalse(FinalMock.EnabledFor(false, mode), "jogo normal, " + mode);
                Assert.AreEqual(mode == TestStartMode.FinalMock, FinalMock.EnabledFor(true, mode), mode.ToString());
            }
            Assert.IsTrue(TestStart.Parse(new[] { "jogo.exe", "-lr-teste", "maquete" }, out var asked));
            Assert.AreEqual(TestStartMode.FinalMock, asked);
            Assert.IsTrue(TestStart.Parse(new[] { "jogo.exe", "-lr-teste", "final" }, out asked));
            Assert.AreEqual(TestStartMode.Final, asked);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CorridorPath);
            Assert.IsEmpty(prefab.GetComponentsInChildren<FinalMock>(true), "a maquete não pode morar no corredor");
        }

        [Test]
        public void TheMockRowsClimbBehindAndSinkInFront()
        {
            Assert.AreEqual(78, FinalMock.Total);
            foreach (float tilt in FinalMock.Tilts)
                for (int tier = 0; tier < FinalMock.Tiers; tier++)
                {
                    Vector2 back = FinalMock.Foot(false, tier, tilt), front = FinalMock.Foot(true, tier, tilt), head = FinalMock.Head(true, tier, tilt);
                    Assert.Greater(back.x, 3.4f, "atrás, fora do caminho");
                    Assert.Greater(back.y, 0f);
                    Assert.Less(head.x, -3.4f, "na frente, fora do caminho");
                    Assert.Less(head.y, 0f, "na frente, sempre abaixo do piso");
                    if (tier == 0) continue;
                    Assert.Greater(back.y, FinalMock.Foot(false, tier - 1, tilt).y);
                    Assert.Less(front.y, FinalMock.Foot(true, tier - 1, tilt).y);
                }
        }
    }
}
