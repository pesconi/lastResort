using System.Collections.Generic;
using System.Linq;
using LastResort.Room;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastResort.Tests
{
    /// <summary>
    /// Fatia 3.5: o conjunto das 12 salas à mão do setor 1, conferido sala por sala na cena gerada
    /// (cápsula vazia, 10 salas de combate, chefão por último, malha de navegação e pontos de inimigo válidos).
    /// </summary>
    public class SectorRoomsTests
    {
        const string ScenePath = "Assets/Scenes/Setor1.unity";
        const int ExpectedRooms = 12;

        Scene scene;
        RoomLayout[] layouts;

        [OneTimeSetUp]
        public void OpenScene()
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var loader = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<RoomLoader>(true)).Single();
            var property = new SerializedObject(loader).FindProperty("layouts");
            layouts = new RoomLayout[property.arraySize];
            for (int i = 0; i < layouts.Length; i++) layouts[i] = (RoomLayout)property.GetArrayElementAtIndex(i).objectReferenceValue;
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        static IEnumerable<int> Indices() => Enumerable.Range(0, ExpectedRooms);

        [Test]
        public void TheSectorHasTwelveUniqueRooms()
        {
            Assert.AreEqual(ExpectedRooms, layouts.Length);
            Assert.That(layouts, Has.None.Null);
            var names = layouts.Select(l => l.DisplayName).ToList();
            Assert.That(names, Is.Unique);
            Assert.That(names, Has.None.Empty);
        }

        [Test]
        public void CapsuleIsFirstAndEmpty()
        {
            Assert.AreEqual(0, EnemyCount(layouts[0]) + layouts[0].BossSpawns.Length);
        }

        [Test]
        public void BossRoomIsLastAndHasOnlyTheBoss()
        {
            var boss = layouts[ExpectedRooms - 1];
            Assert.AreEqual(1, boss.BossSpawns.Length);
            Assert.AreEqual(0, EnemyCount(boss));
        }

        [TestCaseSource(nameof(Indices))]
        public void EachRoomIsPlayable(int index)
        {
            var layout = layouts[index];
            string name = layout.DisplayName;
            if (index > 0 && index < ExpectedRooms - 1)
            {
                Assert.GreaterOrEqual(EnemyCount(layout), 2, name + ": sala de combate com menos de 2 inimigos");
                Assert.AreEqual(0, layout.BossSpawns.Length, name + ": chefe fora da sala do chefão");
            }

            var surface = layout.GetComponent("NavMeshSurface");
            Assert.IsNotNull(surface, name + ": sem NavMeshSurface");
            Assert.IsNotNull(new SerializedObject(surface).FindProperty("m_NavMeshData").objectReferenceValue, name + ": malha não gravada");

            var blocks = layout.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bloco")
                .Select(t => new Bounds(t.position, t.lossyScale)).ToArray(); // cubo primitivo de lado 1 (o colisor desligado não tem bounds)
            var spawns = layout.ChaserSpawns.Concat(layout.ShooterSpawns).Concat(layout.RamSpawns).Concat(layout.BossSpawns).ToArray();
            Assert.That(spawns, Has.None.Null, name + ": ponto de inimigo vazio");
            foreach (var spawn in spawns)
            {
                var p = spawn.position;
                Assert.That(Mathf.Abs(p.x) <= 8.5f && p.z >= -2.5f && p.z <= 8f, name + ": ponto fora da sala " + p);
                Assert.That(Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(0f, 0f, -5f)) > 5f, name + ": inimigo em cima da entrada " + p);
                foreach (var b in blocks)
                {
                    var flat = new Vector3(p.x, b.center.y, p.z);
                    Assert.IsFalse(b.Contains(flat), name + ": ponto dentro de um obstáculo " + p);
                }
            }
        }

        /// <summary>3.7e: a faixa de luz do topo de cada pilar acompanha o pilar; nenhuma flutua numa sala sem pilares.</summary>
        [Test]
        public void PillarStripsFollowTheirPillars()
        {
            var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            var strips = all.Where(t => t.name == "Faixa").ToArray();
            Assert.AreEqual(2, strips.Length, "esperadas 2 faixas (uma por pilar)");
            foreach (var layout in layouts)
            {
                var pillars = layout.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Pilar ")).ToArray();
                var own = strips.Where(t => t.IsChildOf(layout.transform)).ToArray();
                Assert.AreEqual(pillars.Length, own.Length, layout.DisplayName + ": faixas e pilares em número diferente");
                foreach (var strip in own)
                {
                    var pillar = pillars.Single(t => Mathf.Abs(t.position.x - strip.position.x) < 0.01f && Mathf.Abs(t.position.z - strip.position.z) < 0.01f);
                    Assert.That(Mathf.Abs(strip.position.y - pillar.position.y) <= pillar.lossyScale.y * 0.5f + 0.1f, layout.DisplayName + ": faixa fora da altura do pilar");
                }
            }
            Assert.That(strips.All(t => layouts.Any(l => t.IsChildOf(l.transform))), "faixa fora de qualquer sala");
        }

        static int EnemyCount(RoomLayout layout) =>
            layout.ChaserSpawns.Length + layout.ShooterSpawns.Length + layout.RamSpawns.Length;
    }
}
