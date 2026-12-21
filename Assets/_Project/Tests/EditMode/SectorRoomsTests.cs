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

        // ---- Setores 2 (4.5) e 3 (4.8): 12 salas, cada uma com mais de um caminho ao redor dos obstáculos ----------------

        const float Cell = 0.25f, Half = 8.8f;

        static IEnumerable<TestCaseData> DressedRooms(string test) =>
            new[] { 2, 3 }.SelectMany(s => Enumerable.Range(0, 12).Select(i => new TestCaseData(s, i).SetName(test + "(setor " + s + ", sala " + i + ")")));
        static IEnumerable<TestCaseData> RouteRooms() => DressedRooms("RoomHasMoreThanOneRoute");
        static IEnumerable<TestCaseData> PropRooms() => DressedRooms("PropsAreVisualOnlyAndClear");

        [Test]
        public void SectorHasTwelveUniqueRoomsWithItsOwnLook([Values(2, 3)] int number)
        {
            var sector = Catalog.Find(number);
            Assert.AreEqual(12, sector.rooms.Length);
            Assert.That(sector.rooms.Select(r => r.DisplayName), Is.Unique);
            // Sorteio de salas medido na 4.10: o setor 3 sorteia 11 a 12; o setor 2 segue com o padrão (8 a 10).
            Assert.AreEqual(number == 3 ? 11 : SectorGenerator.DefaultMinRooms, sector.minRooms);
            Assert.AreEqual(number == 3 ? 12 : SectorGenerator.DefaultMaxRooms, sector.maxRooms);
            Assert.IsTrue(sector.look.enabled, "setor sem cor própria");
            Assert.IsFalse(Catalog.Find(1).look.enabled, "o setor 1 não muda");
            Assert.AreNotEqual(Catalog.Find(2).look.lightColor, Catalog.Find(3).look.lightColor);
            // O sorteio passa pelas 12 salas em algum conjunto de sementes.
            var visited = new HashSet<int>();
            for (int seed = 0; seed < 50; seed++) foreach (int room in SectorGenerator.Generate(seed, sector.Plan)) visited.Add(room);
            Assert.AreEqual(12, visited.Count);
        }

        /// <summary>O setor 3 não tem Atirador: nenhuma sala dele tem ponto de um, e todas dão vaga para Guarda e Civis.</summary>
        [Test]
        public void Sector3RoomsSuitItsMix()
        {
            var sector = Catalog.Find(3);
            foreach (var layout in sector.rooms.Skip(1).Take(10))
            {
                var roles = layout.Spawns.Select(s => s.enemy.role).ToArray();
                Assert.That(roles, Has.None.EqualTo(EnemyRole.Ranged), layout.DisplayName);
                Assert.GreaterOrEqual(roles.Count(r => r == EnemyRole.Light), 4, layout.DisplayName + ": poucas vagas de Perseguidor");
                Assert.That(roles.Count(r => r == EnemyRole.Heavy), Is.InRange(1, 2), layout.DisplayName + ": Aríetes");
                Assert.LessOrEqual(roles.Length, 6, layout.DisplayName + ": onda maior que o teto");
            }
        }

        /// <summary>As peças são só visuais (sem colisor) e os objetos do chão ficam longe de pontos de inimigo, da entrada e da porta.</summary>
        [TestCaseSource(nameof(PropRooms))]
        public void PropsAreVisualOnlyAndClear(int number, int index)
        {
            var layout = Catalog.Find(number).rooms[index];
            var props = layout.transform.Find("Peças");
            Assert.IsNotNull(props, layout.DisplayName + ": sem peças");
            Assert.AreEqual(0, props.GetComponentsInChildren<Collider>(true).Length, layout.DisplayName + ": peça com colisor");
            var points = layout.Spawns.Select(s => s.point.position).Concat(layout.BossSpawns.Select(t => t.position)).Concat(layout.AddSpawns.Select(t => t.position))
                .Concat(new[] { new Vector3(0f, 0f, -5f), new Vector3(0f, 0f, 8.2f) }).ToArray();
            var blocks = layout.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bloco").Select(t => new Bounds(t.position, t.lossyScale)).ToArray();
            foreach (var item in props.Cast<Transform>().Where(t => t.name.StartsWith("Objeto ")))
            {
                var p = item.position;
                foreach (var point in points) Assert.Greater(Vector2.Distance(new Vector2(p.x, p.z), new Vector2(point.x, point.z)), 1.2f, layout.DisplayName + ": objeto perto de " + point);
                foreach (var b in blocks) Assert.IsFalse(new Bounds(b.center, b.size + new Vector3(0.4f, 10f, 0.4f)).Contains(p), layout.DisplayName + ": objeto sobre um bloco");
                foreach (var r in item.GetComponentsInChildren<Renderer>()) Assert.IsInstanceOf<MeshRenderer>(r);
            }
        }

        /// <summary>
        /// Malha de passagem a 25 cm com os obstáculos engordados pela folga de um corpo (0,5 m): a entrada alcança todos os pontos
        /// de inimigo e a porta, e continua alcançando depois de fechar qualquer disco de 1 m de raio fora da entrada e da porta,
        /// ou seja, nenhuma passagem única bloqueável e nenhum canto sem saída.
        /// </summary>
        [TestCaseSource(nameof(RouteRooms))]
        public void RoomHasMoreThanOneRoute(int number, int index)
        {
            var layout = Catalog.Find(number).rooms[index];
            var blocks = layout.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bloco")
                .Select(t => new Bounds(t.position, t.lossyScale + new Vector3(1f, 0f, 1f) * 1.0f)).ToArray(); // + 2 x 0,5 m
            int n = Mathf.RoundToInt(2f * Half / Cell) + 1;
            Vector2 Pos(int i, int j) => new Vector2(-Half + i * Cell, -Half + j * Cell);
            bool Walkable(Vector2 p) => !blocks.Any(b => p.x > b.min.x && p.x < b.max.x && p.y > b.min.z && p.y < b.max.z);
            (int, int) Cellof(Vector3 p) => (Mathf.RoundToInt((p.x + Half) / Cell), Mathf.RoundToInt((p.z + Half) / Cell));

            var goals = layout.Spawns.Select(s => s.point.position).Concat(layout.BossSpawns.Select(t => t.position))
                .Concat(layout.AddSpawns.Select(t => t.position)).Concat(new[] { new Vector3(0f, 0f, 8.2f) }).ToList();
            var entry = new Vector3(0f, 0f, -5f);

            bool AllReachable(Vector2? holeCenter)
            {
                bool Free(int i, int j)
                {
                    if (i < 0 || j < 0 || i >= n || j >= n) return false;
                    var p = Pos(i, j);
                    return Walkable(p) && (holeCenter == null || Vector2.Distance(p, holeCenter.Value) > 1f);
                }
                var seen = new bool[n, n];
                var queue = new Queue<(int, int)>();
                var (si, sj) = Cellof(entry);
                queue.Enqueue((si, sj));
                seen[si, sj] = true;
                while (queue.Count > 0)
                {
                    var (i, j) = queue.Dequeue();
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int a = i + di, b = j + dj;
                        if (!Free(a, b) || seen[a, b]) continue;
                        seen[a, b] = true;
                        queue.Enqueue((a, b));
                    }
                }
                foreach (var g in goals)
                {
                    if (holeCenter != null && Vector2.Distance(new Vector2(g.x, g.z), holeCenter.Value) <= 1.3f) continue; // o disco cobre o próprio ponto
                    var (gi, gj) = Cellof(g);
                    if (!seen[gi, gj]) return false;
                }
                return true;
            }

            Assert.IsTrue(AllReachable(null), layout.DisplayName + ": ponto inalcançável a partir da entrada");
            for (float x = -7f; x <= 7f; x += 1f)
                for (float z = -3f; z <= 7f; z += 1f)
                {
                    var c = new Vector2(x, z);
                    if (Vector2.Distance(c, new Vector2(entry.x, entry.z)) < 2.5f || Vector2.Distance(c, new Vector2(0f, 8.2f)) < 2.5f) continue;
                    Assert.IsTrue(AllReachable(c), layout.DisplayName + ": passagem única perto de (" + x + ", " + z + ")");
                }
        }
    }
}
