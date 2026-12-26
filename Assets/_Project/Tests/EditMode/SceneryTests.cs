using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Cenário novo por setor: o do setor 2 cobre as doze salas, só nos atalhos dele.</summary>
    public sealed class SceneryTests
    {
        [Test]
        public void Cenario2_ComecaNoSetor2()
        {
            Assert.IsTrue(TestStart.Parse(new[] { "x.exe", "-lr-teste", "cenario2" }, out var mode));
            Assert.AreEqual(TestStartMode.Scenery2, mode);
            Assert.IsTrue(TestStart.Parse(new[] { "x.exe", "-lr-teste", "cenario-chefao2" }, out mode));
            Assert.AreEqual(TestStartMode.SceneryBoss2, mode);
            Assert.IsTrue(TestStart.Parse(new[] { "x.exe", "-lr-teste", "cenario" }, out mode));
            Assert.AreEqual(TestStartMode.Scenery, mode);
        }

        [Test]
        public void Setor2_TemAsDozeSalas_SemColisor_ESoNoAtalho()
        {
            var kit = Resources.Load<SceneryKit>("CenarioSetor2");
            Assert.IsNotNull(kit);
            Assert.AreEqual(12, kit.rooms.Length);
            Assert.IsNull(Room.SceneryProof.KitOf(2), "fora do atalho o setor 2 segue com o cenário de hoje");
            Assert.AreEqual("Hidroponia A", kit.For(4).title);
            var parts = new System.Collections.Generic.List<GameObject> { kit.doorClosed, kit.doorOpen };
            for (int room = 0; room < 12; room++) parts.Add(kit.For(room).dressing);
            foreach (var part in parts)
                Assert.IsEmpty(part.GetComponentsInChildren<Collider>(true), part.name);
        }
    }
}
