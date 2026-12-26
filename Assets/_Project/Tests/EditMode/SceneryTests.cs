using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Cenário novo por setor: o do setor 2 tem uma sala só, pedida pelo atalho dela.</summary>
    public sealed class SceneryTests
    {
        [Test]
        public void Cenario2_ComecaNoSetor2()
        {
            Assert.IsTrue(TestStart.Parse(new[] { "x.exe", "-lr-teste", "cenario2" }, out var mode));
            Assert.AreEqual(TestStartMode.Scenery2, mode);
            Assert.IsTrue(TestStart.Parse(new[] { "x.exe", "-lr-teste", "cenario" }, out mode));
            Assert.AreEqual(TestStartMode.Scenery, mode);
        }

        [Test]
        public void Setor2_SoTemASalaDeTeste_SemColisor()
        {
            var kit = Resources.Load<SceneryKit>("CenarioSetor2");
            Assert.IsNotNull(kit);
            Assert.AreEqual(1, kit.rooms.Length);
            Assert.AreEqual("Hidroponia A", kit.For(4).title);
            foreach (var part in new[] { kit.For(4).dressing, kit.doorClosed, kit.doorOpen })
                Assert.IsEmpty(part.GetComponentsInChildren<Collider>(true), part.name);
        }
    }
}
