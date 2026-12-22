using LastResort.Core;
using LastResort.Data;
using LastResort.Style;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>A mancha do protagonista: vai de 0 a 1, zera ao recomeçar e não depende do filtro.</summary>
    public sealed class StainLevelTests
    {
        static readonly float[] Steps = { 0f, 0.33f, 0.66f, 1f };

        [Test]
        public void GrowsFromCleanToMaximumAndStops()
        {
            var stain = new StainLevel();
            stain.Enter(1);
            Assert.AreEqual(0f, stain.Value);
            float last = 0f;
            for (int i = 0; i < 40; i++)
            {
                stain.AddKill(40);
                Assert.GreaterOrEqual(stain.Value, last);
                last = stain.Value;
            }
            Assert.AreEqual(1f, stain.Value, 0.001f);
            stain.AddKill(40);
            Assert.LessOrEqual(stain.Value, 1f);
        }

        [Test]
        public void LastsBetweenRoomsAndClearsOnANewRun()
        {
            var stain = new StainLevel();
            stain.Enter(1);
            stain.AddKill(10);
            Assert.IsFalse(stain.Enter(1), "a sala seguinte da mesma tentativa não limpa a roupa");
            Assert.AreEqual(0.1f, stain.Value, 0.001f);
            Assert.IsTrue(stain.Enter(2));
            Assert.AreEqual(0f, stain.Value);
        }

        [Test]
        public void TestKeyWalksTheStepsAndReturnsToClean()
        {
            var stain = new StainLevel();
            foreach (float step in new[] { 0.33f, 0.66f, 1f, 0f })
            {
                stain.Cycle(Steps);
                Assert.AreEqual(step, stain.Value, 0.001f);
            }
            stain.Set(0.5f);
            stain.Cycle(Steps);
            Assert.AreEqual(0.66f, stain.Value, 0.001f, "do meio do caminho vai para o degrau seguinte");
        }

        [Test]
        public void TheFilterChangesTheLookButNotTheStain()
        {
            var go = new GameObject("heroi");
            try
            {
                var look = go.AddComponent<PersonLook>();
                look.SetStain(0.66f, true);
                look.SetStainFilter(1f, true);
                Assert.AreEqual(0.66f, look.Stain);
                Assert.AreEqual(1f, look.StainFilter);
                look.SetStainFilter(0f, true);
                Assert.AreEqual(0.66f, look.Stain, "tirar o filtro troca névoa por sangue, no mesmo lugar e na mesma quantidade");
                Assert.AreEqual(0f, look.StainFilter);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheProofAssetHasUsableNumbers()
        {
            var kit = Resources.Load<ArtProofKit>("ProvaArte");
            Assert.IsNotNull(kit.stain, "falta Dados/AjustesMancha no conjunto da prova");
            Assert.Greater(kit.stain.killsToMax, 0);
            Assert.AreEqual(0f, kit.stain.testSteps[0]);
            Assert.AreEqual(1f, kit.stain.testSteps[kit.stain.testSteps.Length - 1]);
            for (int i = 1; i < kit.stain.testSteps.Length; i++) Assert.Greater(kit.stain.testSteps[i], kit.stain.testSteps[i - 1]);
        }
    }
}
