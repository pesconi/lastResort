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
            Assert.AreEqual(3 + NearPeople, animators.Length, "esposa, menino, menina e quem dorme nas cápsulas de perto");
            foreach (var animator in animators)
            {
                Assert.AreEqual(AnimatorUpdateMode.UnscaledTime, animator.updateMode, animator.name);
                Assert.AreEqual(AnimatorCullingMode.AlwaysAnimate, animator.cullingMode, animator.name);
                Assert.IsNotNull(animator.runtimeAnimatorController, animator.name);
                foreach (var clip in animator.runtimeAnimatorController.animationClips)
                    if (clip.name != "chegada" && clip.name != "queda") Assert.IsTrue(clip.isLooping, clip.name); // gestos de uma vez só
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

        const int NearPeople = 7;

        static FinalShelves Shelves()
        {
            var shelves = Scenery().GetComponentsInChildren<FinalShelves>(true);
            Assert.AreEqual(1, shelves.Length, "a estante do final novo");
            return shelves[0];
        }

        [Test]
        public void TheNewEndingHasSeventyEightCapsulesAndSevenPeopleUpClose()
        {
            var shelves = Shelves();
            Assert.IsFalse(shelves.gameObject.activeSelf, "com -lr-final-antigo o final de antes abre sozinho");
            Assert.AreEqual(78, shelves.Pods.Count);
            int near = 0;
            foreach (var pod in shelves.Pods)
            {
                Assert.IsTrue(pod.column >= 0 && pod.column < FinalTimeline.Columns, "coluna " + pod.column);
                Assert.IsTrue(pod.tier >= 0 && pod.tier < 3, "andar " + pod.tier);
                Assert.IsNotNull(pod.lid);
                if (!pod.near) continue;
                near++;
                Assert.IsNotNull(pod.inside, "cápsula de perto sem ninguém");
                Assert.IsFalse(pod.inside.activeSelf, "ninguém aparece antes do botão");
                Assert.IsFalse(float.IsInfinity(FinalTimeline.OffAt(pod.column)) && pod.dead);
            }
            Assert.AreEqual(NearPeople, near);
            Assert.IsEmpty(shelves.GetComponentsInChildren<Collider>(true), "a estante não pode prender o jogador");
        }

        [Test]
        public void TheExplosionsRunWhileTheGameIsStopped()
        {
            var particles = Shelves().GetComponentsInChildren<ParticleSystem>(true);
            Assert.IsNotEmpty(particles);
            foreach (var system in particles) Assert.IsTrue(system.main.useUnscaledTime, system.name);
        }

        [Test]
        public void TheOldEndingIsAskedByItsOwnArgument()
        {
            Assert.IsTrue(TestStart.Has(new[] { "jogo.exe", "-lr-final-antigo" }, TestStart.OldFinalArgument));
            Assert.IsFalse(TestStart.Has(new[] { "jogo.exe", "-lr-visual-antigo" }, TestStart.OldFinalArgument));
        }

        [Test]
        public void TheLastSceneFollowsItsOrder()
        {
            Assert.Less(FinalTimeline.SwapReveal, FinalTimeline.RevealSeconds);
            Assert.Less(FinalTimeline.Blasts[0].At, FinalTimeline.FallAt, "ela cai por causa do tremor");
            Assert.Less(FinalTimeline.FallAt, FinalTimeline.VoiceAt);
            Assert.Less(FinalTimeline.VoiceAt, FinalTimeline.SilenceAt);
            for (int i = 1; i < FinalTimeline.Blasts.Length; i++)
            {
                Assert.Greater(FinalTimeline.Blasts[i].At, FinalTimeline.SilenceAt, "explosão por cima da Voz");
                Assert.Greater(FinalTimeline.Blasts[i].At, FinalTimeline.Blasts[i - 1].At);
                Assert.Greater(FinalTimeline.Blasts[i].Power, FinalTimeline.Blasts[i - 1].Power, "cada uma mais perto");
                Assert.Less(FinalTimeline.Blasts[i].At, FinalTimeline.EndAt);
            }
        }

        [Test]
        public void TheRowsGoDarkFromTheEndsAndTheFamilyKeepsItsLight()
        {
            for (int column = 0; column < FinalTimeline.Columns; column++)
            {
                int away = Mathf.Abs(column - FinalTimeline.Center);
                if (away <= 1) Assert.AreEqual(1f, FinalTimeline.ColumnPower(column, FinalTimeline.EndAt), "coluna " + column);
                else
                {
                    Assert.Greater(FinalTimeline.OffAt(column), FinalTimeline.SilenceAt);
                    Assert.AreEqual(0f, FinalTimeline.ColumnPower(column, FinalTimeline.EndAt), 0.001f, "coluna " + column);
                    int inner = column < FinalTimeline.Center ? column + 1 : column - 1;
                    Assert.LessOrEqual(FinalTimeline.OffAt(column), FinalTimeline.OffAt(inner), "das pontas para o centro");
                }
            }
        }

        [Test]
        public void NothingBlinksAndTheCameraOnlyComesCloser()
        {
            const float step = 0.02f;
            for (float t = step; t <= FinalTimeline.EndAt + 1f; t += step)
            {
                for (int column = 0; column < FinalTimeline.Columns; column++)
                    Assert.LessOrEqual(FinalTimeline.ColumnPower(column, t), FinalTimeline.ColumnPower(column, t - step), "fileira que reacende");
                Assert.LessOrEqual(FinalTimeline.Dim(t), FinalTimeline.Dim(t - step) + 1e-5f);
                Assert.LessOrEqual(FinalTimeline.CameraSize(t), FinalTimeline.CameraSize(t - step) + 1e-5f);
                Assert.LessOrEqual(FinalTimeline.Flash(t), FinalTimeline.Flash(t - step));
                Assert.That(FinalTimeline.Shake(t), Is.InRange(0f, 1.1f));
            }
            Assert.AreEqual(FinalTimeline.RestSize, FinalTimeline.CameraSize(0f), 0.001f);
            Assert.AreEqual(FinalTimeline.LastSize, FinalTimeline.CameraSize(FinalTimeline.EndAt), 0.001f);
            Assert.AreEqual(0f, FinalTimeline.Shake(FinalTimeline.EndAt), "o tremor para com a última memória");
            for (int blast = 0; blast < FinalTimeline.Blasts.Length; blast++)
            {
                bool falling = false, settling = false;
                for (float t = step; t <= FinalTimeline.EndAt + 2f; t += step)
                {
                    float burn = FinalTimeline.Burn(blast, t) - FinalTimeline.Burn(blast, t - step);
                    if (burn < -1e-5f) settling = true;
                    Assert.IsFalse(settling && burn > 1e-5f, "o fogo da explosão " + blast + " pisca");
                    float change = FinalTimeline.Glow(blast, t) - FinalTimeline.Glow(blast, t - step);
                    if (change < -1e-5f) falling = true;
                    Assert.IsFalse(falling && change > 1e-5f, "a explosão " + blast + " pisca");
                }
                float left = FinalTimeline.Burn(blast, FinalTimeline.Blasts[blast].At + 2f);
                Assert.AreEqual(FinalTimeline.EmberShare * FinalTimeline.Blasts[blast].Power, left, 1e-4f, "o fogo fica");
            }
        }
    }
}
