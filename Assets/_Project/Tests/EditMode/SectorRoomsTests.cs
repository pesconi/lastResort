using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>
    /// As salas à mão de cada setor, conferidas nos dados do jogo (catálogo de setores e prefabs das salas): entrada vazia,
    /// salas de combate, chefão por último, malha de navegação e pontos de inimigo válidos. O sorteio de cada setor também.
    /// </summary>
    public class SectorRoomsTests
    {
        const string CatalogPath = "Assets/_Project/Dados/Setores/CatalogoSetores.asset";

        static SectorCatalog Catalog => AssetDatabase.LoadAssetAtPath<SectorCatalog>(CatalogPath);

        static IEnumerable<TestCaseData> Rooms() =>
            Catalog.sectors.SelectMany(s => s.rooms.Select((_, i) => new TestCaseData(s.number, i).SetName("EachRoomIsPlayable(setor " + s.number + ", sala " + i + ")")));

        [Test]
        public void TheCycleHasThreeSectorsInOrder()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, Catalog.sectors.Select(s => s.number));
            Assert.AreEqual(12, Catalog.First.rooms.Length);
            Assert.AreSame(Catalog.sectors[1], Catalog.After(Catalog.First));
            Assert.IsNull(Catalog.After(Catalog.sectors[2]));
            Assert.AreEqual(SectorMemories.FirstSectorOnly()[0].advance, Catalog.First.memories.advance);
        }

        /// <summary>Um gatilho só pode apontar para memória que existe: liberar uma sem conteúdo deixaria a fila presa nela.</summary>
        [Test]
        public void EveryMemoryTriggerHasContent()
        {
            var memories = AssetDatabase.LoadAssetAtPath<MemoryCatalog>("Assets/_Project/Dados/CatalogoMemorias.asset");
            foreach (var m in Catalog.Memories())
                foreach (int number in m.advance.Concat(new[] { m.entry, m.midpoint, m.boss }).Where(n => n != 0))
                    Assert.IsNotNull(memories.Find(number), "memória " + number);
        }

        [Test]
        public void EachSectorStartsEmptyAndEndsWithTheBoss([Values(1, 2, 3)] int number)
        {
            var sector = Catalog.Find(number);
            Assert.That(sector.rooms, Has.None.Null);
            Assert.That(sector.rooms.Select(r => r.DisplayName), Is.Unique);
            Assert.AreEqual(0, sector.rooms[0].Spawns.Count + sector.rooms[0].BossSpawns.Length);
            var boss = sector.rooms.Last();
            Assert.AreEqual(1, boss.BossSpawns.Length);
            Assert.AreEqual(0, boss.Spawns.Count);
            Assert.Greater(boss.AddSpawns.Length, 0);
            Assert.AreEqual(EnemyRole.Boss, sector.boss.role);
            Assert.That(sector.enemies.Select(e => e.role), Is.SupersetOf(new[] { EnemyRole.Light, EnemyRole.Ranged, EnemyRole.Heavy }));
            Assert.That(EditorBuildSettings.scenes.Any(s => s.enabled && s.path.EndsWith("/" + sector.sceneName + ".unity")), "cena fora do build");
        }

        [Test]
        public void EachSectorDrawsValidSequences([Values(1, 2, 3)] int number)
        {
            var sector = Catalog.Find(number);
            for (int seed = 0; seed < 200; seed++)
            {
                var sequence = SectorGenerator.Generate(seed, sector.Plan);
                Assert.That(sequence.Length, Is.InRange(sector.minRooms, sector.maxRooms));
                Assert.AreEqual(0, sequence[0]);
                Assert.AreEqual(sector.rooms.Length - 1, sequence[sequence.Length - 1]);
                Assert.That(sequence, Is.Unique);
            }
        }

        [TestCaseSource(nameof(Rooms))]
        public void EachRoomIsPlayable(int number, int index)
        {
            var sector = Catalog.Find(number);
            var layout = sector.rooms[index];
            string name = layout.DisplayName;
            if (index > 0 && index < sector.rooms.Length - 1)
            {
                Assert.GreaterOrEqual(layout.Spawns.Count, 2, name + ": sala de combate com menos de 2 inimigos");
                Assert.AreEqual(0, layout.BossSpawns.Length, name + ": chefe fora da sala do chefão");
            }

            var surface = layout.GetComponent("NavMeshSurface");
            Assert.IsNotNull(surface, name + ": sem NavMeshSurface");
            Assert.IsNotNull(new SerializedObject(surface).FindProperty("m_NavMeshData").objectReferenceValue, name + ": malha não gravada");

            var blocks = layout.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bloco")
                .Select(t => new Bounds(t.position, t.lossyScale)).ToArray(); // cubo primitivo de lado 1 (o colisor desligado não tem bounds)
            Assert.That(layout.Spawns.All(s => s.enemy != null), name + ": ponto sem tipo de inimigo");
            var spawns = layout.Spawns.Select(s => s.point).Concat(layout.BossSpawns).ToArray();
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
            var layouts = Catalog.sectors.SelectMany(s => s.rooms).ToArray();
            var strips = layouts.SelectMany(l => l.GetComponentsInChildren<Transform>(true)).Where(t => t.name == "Faixa").ToArray();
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
        }
    }
}
