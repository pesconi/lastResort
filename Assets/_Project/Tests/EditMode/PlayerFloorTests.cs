using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Tests
{
    /// <summary>
    /// O jogador fica no chão da sala: separação dos corpos no plano, rede de segurança, corpo sem degrau, malhas só no chão e
    /// nenhum canto onde ele cabe e os inimigos não chegam. O empurrão de verdade contra as paredes está em
    /// <c>CorrecaoParede.SmokeTest</c>.
    /// </summary>
    public class PlayerFloorTests
    {
        const string CatalogPath = "Assets/_Project/Dados/Setores/CatalogoSetores.asset";

        static IEnumerable<TestCaseData> Rooms() => AssetDatabase.LoadAssetAtPath<SectorCatalog>(CatalogPath).sectors
            .SelectMany(s => s.rooms.Select((_, i) => new TestCaseData(s.number, i).SetName("EnemiesReachThePlayerEverywhere(setor " + s.number + ", sala " + i + ")")));

        [Test]
        public void SeparationIsHorizontalAndEndsWithTheGap()
        {
            foreach (float offset in new[] { 0f, 0.0001f, 0.003f, 0.1f, 0.45f, 0.8f })
            {
                var self = new Vector3(8.5f, 0.05f, 1f);
                var other = self + new Vector3(-offset, 0.9f, 0f);
                var push = BodySeparation.Push(self, 0.4f, other, 0.45f, 0.04f, Vector3.back);
                Assert.AreEqual(0f, push.y, "separação para cima a " + offset);
                Vector3 apart = self + push - other;
                apart.y = 0f;
                Assert.AreEqual(0.89f, apart.magnitude, 0.002f, "a " + offset);
            }
            Assert.AreEqual(Vector3.zero, BodySeparation.Push(Vector3.zero, 0.4f, new Vector3(0.86f, 0f, 0f), 0.45f, 0.04f, Vector3.back));
        }

        [Test]
        public void FloorGuardReturnsToTheLastFloorPoint()
        {
            const float Dt = 1f / 60f;
            var guard = new FloorGuard(new Vector3(0f, 0.05f, 0f));
            var floor = new Vector3(8.4f, 0.05f, 2f);
            Assert.IsFalse(guard.ShouldReturn(floor, true, Dt));

            // Um salto curto não conta; ficar em cima de um bloco conta, depois da paciência.
            var top = floor + Vector3.up * 0.7f;
            Assert.IsFalse(guard.ShouldReturn(top, true, Dt));
            Assert.IsFalse(guard.ShouldReturn(floor, true, Dt));
            float held = 0f;
            while (!guard.ShouldReturn(top, true, Dt)) { held += Dt; Assert.Less(held, 0.5f); }
            Assert.AreEqual(FloorGuard.PatienceSeconds, held, 0.03f);
            Assert.AreEqual(floor, guard.LastValid);

            // Cair para fora devolve na hora, e o ponto no ar nunca vira o ponto válido.
            Assert.IsFalse(guard.ShouldReturn(floor + Vector3.down * 0.1f, false, Dt));
            Assert.AreEqual(floor, guard.LastValid);
            Assert.IsTrue(guard.ShouldReturn(new Vector3(10f, -0.4f, 2f), false, Dt));
            Assert.AreEqual(floor, guard.LastValid);
        }

        [Test]
        public void PlayerHasNoStepInAnyScene([Values("Setor1", "Combate", "Estilo")] string scene)
        {
            string text = System.IO.File.ReadAllText("Assets/Scenes/" + scene + ".unity");
            var steps = Regex.Matches(text, @"m_StepOffset: (\S+)").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            CollectionAssert.AreEqual(new[] { "0" }, steps, "com degrau, a base redonda do corpo sobe em blocos baixos");
        }

        /// <summary>A malha não sobe em bloco nem parede, e não há canto a mais de <see cref="Reach"/> dela onde o jogador caiba.</summary>
        [TestCaseSource(nameof(Rooms))]
        public void EnemiesReachThePlayerEverywhere(int sector, int index)
        {
            const float Reach = 1.6f; // o golpe mais curto parte de 2,2 m
            const float Cell = 0.15f, Half = 9f, Body = 0.44f;
            var prefab = AssetDatabase.LoadAssetAtPath<SectorCatalog>(CatalogPath).Find(sector).rooms[index];
            NavMesh.RemoveAllNavMeshData();
            var room = Object.Instantiate(prefab);
            var handle = NavMesh.AddNavMeshData(room.GetComponent<NavMeshSurface>().navMeshData);
            try
            {
                Assert.Less(NavMesh.CalculateTriangulation().vertices.Max(v => v.y), 0.3f, "malha em cima de bloco ou parede");

                Physics.SyncTransforms();
                var solids = room.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.bounds.max.y > 0.1f).ToArray();
                int side = Mathf.RoundToInt(2f * Half / Cell) + 1;
                Vector3 At(int i) => new Vector3(i % side * Cell - Half, 0f, i / side * Cell - Half);
                bool Fits(Vector3 p) => Mathf.Abs(p.x) <= Half - Body && Mathf.Abs(p.z) <= Half - Body && solids.All(c =>
                {
                    var q = p + Vector3.up * 0.5f;
                    var near = c.ClosestPoint(q) - q;
                    near.y = 0f;
                    return near.magnitude >= Body;
                });
                var fits = Enumerable.Range(0, side * side).Select(i => Fits(At(i))).ToArray();

                // Só o que ele alcança a pé a partir da malha.
                var open = new Queue<int>();
                var seen = new bool[fits.Length];
                bool Near(Vector3 p, float distance) => NavMesh.SamplePosition(p + Vector3.up * 0.08f, out _, distance, NavMesh.AllAreas);
                for (int i = 0; i < fits.Length; i++) if (fits[i] && Near(At(i), 0.2f)) { seen[i] = true; open.Enqueue(i); }
                // Alcançar = ter malha perto e ligada à da entrada (ilha solta não conta).
                var path = new NavMeshPath();
                bool Reached(Vector3 p) => NavMesh.SamplePosition(p + Vector3.up * 0.08f, out var hit, Reach, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(new Vector3(0f, 0.08f, -5f), hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                var hidden = new List<string>();
                while (open.Count > 0)
                {
                    int i = open.Dequeue();
                    if (!Reached(At(i))) hidden.Add(At(i).ToString("F1"));
                    foreach (int n in new[] { i - 1, i + 1, i - side, i + side })
                        if (n >= 0 && n < fits.Length && fits[n] && !seen[n]) { seen[n] = true; open.Enqueue(n); }
                }
                if (prefab.Spawns.Count + prefab.BossSpawns.Length == 0) return; // sala de entrada: não há inimigo a alcançar
                Assert.IsEmpty(hidden.Distinct(), "o jogador cabe e os inimigos não alcançam");
            }
            finally
            {
                handle.Remove();
                Object.DestroyImmediate(room.gameObject);
            }
        }
    }
}
