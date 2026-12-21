using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Jogador preso na parede (2026-12-21): nas 36 salas, a 60 quadros por segundo de jogo e velocidade normal, joga o protagonista
    /// contra cada parede e bloco (empurrão de Aríete, esquiva, avanço do golpe) e depois o deixa espremido nos cantos por Aríetes e
    /// pelo chefão do setor. Falha se ele ou um inimigo sair do chão ou da sala.
    /// <c>-executeMethod LastResort.EditorTools.CorrecaoParede.SmokeTest</c> (sem <c>-quit</c>).
    /// <c>-lr-sala "S,I;S,I"</c> roda só essas salas; <c>-lr-fps N</c> muda o passo; <c>-lr-segundos N</c>, o tempo em cada canto.
    /// </summary>
    public static class CorrecaoParede
    {
        const string Tag = "CorrecaoParede";
        const string CatalogPath = "Assets/_Project/Dados/Setores/CatalogoSetores.asset";
        const float RoomHalf = 9f, RamKnockback = 20f, MaxHeight = 0.12f, EscapeSeconds = 3f;
        static float SqueezeSeconds => Arg("-lr-segundos") is string s ? float.Parse(s) : 3f;

        /// <summary>Pontos onde o defeito foi visto na medida dos chefões (Arte A2a, parte 2).</summary>
        static readonly Vector3[] Seen =
        {
            new Vector3(8.32f, 0f, 8.5f), new Vector3(8.5f, 0f, 7.44f), new Vector3(-4.58f, 0f, 8.5f), new Vector3(5.27f, 0f, -8.5f), new Vector3(-7f, 0f, -1.07f),
        };

        static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        public static void SmokeTest()
        {
            AudioListener.volume = 0f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-parede-" + System.Guid.NewGuid().ToString("N"));
            Persistence.FolderOverride = folder;
            float start = -1f;
            bool started = false, done = false;
            int last = -1;
            IEnumerator run = null;
            SmokeRunner.Run(Etapa3_5.MenuScenePath, Tag, int.MaxValue, (frame, errors) =>
            {
                if (done || Time.frameCount == last) return;
                last = Time.frameCount;
                if (start < 0f) start = Time.realtimeSinceStartup;
                if (!started)
                {
                    var menu = Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(TestStartMode.Sector2, folder);
                    menu.StartTestIfPending();
                    started = true;
                    return;
                }
                if (run == null)
                {
                    if (Object.FindAnyObjectByType<PlayerController>() == null || Object.FindAnyObjectByType<RoomLoader>() == null) return;
                    var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                    if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                    if (Time.realtimeSinceStartup - start < 3f) return;
                    run = new Probe().Run(errors);
                }
                bool more = false;
                if (Time.realtimeSinceStartup - start > 900f) errors.Add("Tempo esgotado");
                else more = run.MoveNext();
                if (more) return;
                done = true;
                Debug.Log("[" + Tag + "] " + (Time.realtimeSinceStartup - start).ToString("F0") + " s");
                Debug.Log("[" + Tag + "] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[" + Tag + "] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }, null);
        }

        /// <summary>
        /// Refaz as malhas de navegação das salas com o degrau atual do projeto (<c>agentClimb</c>), sem trocar os assets de lugar nem de
        /// GUID, e mostra a área no chão e em cima de blocos, antes e depois.
        /// <c>-executeMethod LastResort.EditorTools.CorrecaoParede.RefazerMalhas</c> (com <c>-quit</c>).
        /// </summary>
        public static void RefazerMalhas()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Etapa3.ScenePath);
            var catalog = AssetDatabase.LoadAssetAtPath<SectorCatalog>(CatalogPath);
            var rooms = catalog.sectors.SelectMany(s => s.rooms).ToList();
            foreach (var prefab in rooms)
            {
                var room = Object.Instantiate(prefab);
                var surface = room.GetComponent<NavMeshSurface>();
                var asset = surface.navMeshData;
                string path = AssetDatabase.GetAssetPath(asset);
                string before = Areas(asset);
                Physics.SyncTransforms();
                Etapa3.BuildFloorMesh(surface);
                var built = surface.navMeshData;
                surface.RemoveData();
                built.name = asset.name;
                EditorUtility.CopySerialized(built, asset);
                EditorUtility.SetDirty(asset);
                Debug.Log("[" + Tag + "] " + path.Substring(path.IndexOf("Salas")) + ": antes " + before + ", depois " + Areas(asset));
                Object.DestroyImmediate(room.gameObject);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Área andável (m²) no chão e acima dele.</summary>
        internal static string Areas(NavMeshData data)
        {
            NavMesh.RemoveAllNavMeshData();
            var handle = NavMesh.AddNavMeshData(data);
            var tri = NavMesh.CalculateTriangulation();
            float floor = 0f, above = 0f;
            for (int i = 0; i < tri.indices.Length; i += 3)
            {
                Vector3 a = tri.vertices[tri.indices[i]], b = tri.vertices[tri.indices[i + 1]], c = tri.vertices[tri.indices[i + 2]];
                float area = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                if (Mathf.Max(a.y, b.y, c.y) > 0.3f) above += area; else floor += area;
            }
            handle.Remove();
            return floor.ToString("F1") + " + " + above.ToString("F1") + " em cima";
        }

        sealed class Probe
        {
            PlayerController player;
            PlayerInputReader input;
            readonly List<EnemyBrain> enemies = new List<EnemyBrain>();
            readonly List<string> found = new List<string>();
            string where, action;
            int episodes, enemyEpisodes, frames, lost;
            bool up;
            float highest, closest = 99f, slowestEscape;
            int inside, frozen;
            readonly HashSet<EnemyBrain> badEnemies = new HashSet<EnemyBrain>();

            public IEnumerator Run(List<string> errors)
            {
                player = Object.FindAnyObjectByType<PlayerController>();
                input = player.GetComponent<PlayerInputReader>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var parent = loader.Current.transform.parent;
                foreach (var w in Object.FindObjectsByType<RoomWaves>()) w.enabled = false;
                foreach (var w in Object.FindObjectsByType<BossWaves>()) w.enabled = false;
                foreach (var d in Object.FindObjectsByType<RoomDirector>()) d.enabled = false;
                foreach (var f in Object.FindObjectsByType<LastResort.Feedback.CombatFeedback>()) f.enabled = false; // sem o congelamento de impacto, medido em tempo real
                Time.timeScale = 1f;
                foreach (var exit in Object.FindObjectsByType<RoomExit>()) exit.enabled = false;
                foreach (var e in Object.FindObjectsByType<EnemyBrain>()) Object.Destroy(e.gameObject);
                GameObject current = loader.Current.gameObject;
                var templates = Templates(loader);
                string only = Arg("-lr-sala"), fps = Arg("-lr-fps");
                Time.captureDeltaTime = 1f / (fps != null ? int.Parse(fps) : 60);
                Random.InitState(7);

                var catalog = AssetDatabase.LoadAssetAtPath<SectorCatalog>(CatalogPath);
                foreach (var sector in catalog.sectors)
                    for (int room = 0; room < sector.rooms.Length; room++)
                    {
                        if (only != null && !only.Split(';').Contains(sector.number + "," + room)) continue;
                        int before = episodes, beforeEnemies = enemyEpisodes;
                        Object.Destroy(current);
                        yield return null;
                        var layout = Object.Instantiate(sector.rooms[room], parent);
                        current = layout.gameObject;
                        yield return null;
                        where = "setor " + sector.number + " sala " + room + " (" + layout.DisplayName + ")";
                        noEnemies = layout.Spawns.Count + layout.BossSpawns.Length == 0;
                        foreach (var step in Walls(layout)) yield return step;
                        foreach (var step in Overlaps(layout, templates, sector.boss)) yield return step;
                        foreach (var step in Squeeze(layout, templates, sector.boss)) yield return step;
                        Debug.Log("[" + Tag + "] " + where + ": jogador " + (episodes - before) + ", inimigos " + (enemyEpisodes - beforeEnemies));
                    }
                Time.captureDeltaTime = 0f;
                if (player.FloorReturns > 0) errors.Add("a rede de segurança agiu " + player.FloorReturns + " vezes");
                if (frozen > 0) errors.Add("jogo parado em " + frozen + " quadros: a medida não vale");
                Debug.Log("[" + Tag + "] " + frames + " quadros; jogador fora do chão ou da sala: " + episodes + " vezes, fora da malha por 1 s: " + lost
                    + ", altura máxima " + highest.ToString("F2") + " m; inimigos fora: " + enemyEpisodes
                    + "; inimigo mais perto: " + closest.ToString("F2") + " m, " + inside + " quadros com um corpo dentro do outro; saída mais lenta do canto: "
                    + slowestEscape.ToString("F2") + " s");
                errors.AddRange(found.Take(60));
            }

            static Dictionary<EnemyDefinition, EnemyBrain> Templates(RoomLoader loader)
            {
                var map = new Dictionary<EnemyDefinition, EnemyBrain>();
                var list = new SerializedObject(loader).FindProperty("templates");
                for (int i = 0; i < list.arraySize; i++)
                {
                    var item = list.GetArrayElementAtIndex(i);
                    if (item.FindPropertyRelative("definition").objectReferenceValue is EnemyDefinition d)
                        map[d] = (EnemyBrain)item.FindPropertyRelative("template").objectReferenceValue;
                }
                return map;
            }

            void Teleport(Vector3 point)
            {
                var body = player.GetComponent<CharacterController>();
                body.enabled = false;
                player.transform.position = new Vector3(point.x, 0.05f, point.z);
                body.enabled = true;
                up = false;
            }

            void Walk(Vector3 direction)
            {
                Vector3 forward = CombatMath.Flatten(Camera.main.transform.forward), right = Vector3.Cross(Vector3.up, forward);
                input.Script(new Vector2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward)), Vector2.zero);
            }

            void Knock(Combatant target, Team from, Vector3 direction)
            {
                target.Health.Reset(100000);
                target.ReceiveHit(new HitInfo(from, 1, direction, RamKnockback, "teste"));
            }

            /// <summary>Sem inimigos: em cada ponto junto de uma parede ou bloco, empurrão, esquiva e golpe contra ele, de frente e de lado.</summary>
            IEnumerable Walls(RoomLayout layout)
            {
                int k = 0;
                foreach (var (point, into) in Faces(layout))
                {
                    if (!NavMesh.SamplePosition(point, out var hit, 0.35f, NavMesh.AllAreas) || hit.position.y > 0.3f) continue;
                    Vector3 direction = Quaternion.Euler(0f, (k++ % 3 - 1) * 40f, 0f) * into;
                    action = "empurrão";
                    Teleport(hit.position);
                    Walk(direction);
                    yield return null;
                    Knock(player.Combatant, Team.Enemy, direction);
                    for (int i = 0; i < 26; i++) { Check(); yield return null; }
                    action = "esquiva";
                    input.ScriptDodge();
                    for (int i = 0; i < 20; i++) { Check(); yield return null; }
                    action = "golpe";
                    input.ScriptAttack();
                    for (int i = 0; i < 24; i++) { Check(); yield return null; }
                }
            }

            /// <summary>
            /// O corpo de um inimigo por dentro do corpo do jogador (Aríete que atravessa quem está intocável, esquiva que termina dentro
            /// de alguém), do quase centrado ao de raspão, junto de cada parede: a separação não pode jogar o jogador para cima.
            /// </summary>
            IEnumerable Overlaps(RoomLayout layout, Dictionary<EnemyDefinition, EnemyBrain> templates, EnemyDefinition boss)
            {
                var solids = new List<GameObject>();
                foreach (var template in new[] { templates.First(t => t.Key.role == EnemyRole.Heavy).Value, templates[boss] })
                {
                    var e = Object.Instantiate(template, new Vector3(0f, -50f, 0f), Quaternion.identity);
                    e.enabled = false;
                    e.GetComponent<NavMeshAgent>().enabled = false;
                    e.gameObject.SetActive(true);
                    solids.Add(e.gameObject);
                }
                var offsets = new[] { 0f, 0.0001f, 0.003f, 0.03f, 0.1f, 0.25f, 0.45f };
                int k = 0;
                foreach (var (point, into) in Faces(layout))
                {
                    if (!NavMesh.SamplePosition(point, out var hit, 0.35f, NavMesh.AllAreas) || hit.position.y > 0.3f) continue;
                    var solid = solids[k % solids.Count];
                    float offset = offsets[k % offsets.Length];
                    Vector3 direction = Quaternion.Euler(0f, k * 67f, 0f) * into;
                    k++;
                    action = "corpo dentro do corpo a " + offset + " m";
                    solid.transform.position = new Vector3(0f, -50f, 0f);
                    Teleport(hit.position);
                    Walk(into);
                    for (int i = 0; i < 4; i++) yield return null;
                    for (int i = 0; i < 6; i++)
                    {
                        var p = player.transform.position - direction * offset;
                        solid.transform.position = new Vector3(p.x, 0f, p.z);
                        Physics.SyncTransforms();
                        yield return null;
                        Check();
                    }
                }
                foreach (var s in solids) Object.Destroy(s);
                Walk(Vector3.zero);
                yield return null;
            }

            static IEnumerable<(Vector3, Vector3)> Faces(RoomLayout layout)
            {
                const float Near = 0.6f;
                for (float a = -8.4f; a <= 8.41f; a += 2.8f)
                {
                    yield return (new Vector3(a, 0f, RoomHalf - Near), Vector3.forward);
                    yield return (new Vector3(a, 0f, Near - RoomHalf), Vector3.back);
                    yield return (new Vector3(RoomHalf - Near, 0f, a), Vector3.right);
                    yield return (new Vector3(Near - RoomHalf, 0f, a), Vector3.left);
                }
                foreach (var box in layout.GetComponentsInChildren<Collider>())
                {
                    if (box.isTrigger) continue;
                    var b = box.bounds;
                    foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                    {
                        var p = b.center + Vector3.Scale(side, b.extents + Vector3.one * Near);
                        p.y = 0f;
                        yield return (p, -side);
                    }
                }
            }

            /// <summary>Com inimigos: o jogador anda contra cada canto e ponto conhecido enquanto dois Aríetes, um Perseguidor e o chefão o apertam.</summary>
            IEnumerable Squeeze(RoomLayout layout, Dictionary<EnemyDefinition, EnemyBrain> templates, EnemyDefinition boss)
            {
                foreach (var role in new[] { EnemyRole.Heavy, EnemyRole.Heavy, EnemyRole.Light, EnemyRole.Boss })
                {
                    var pair = role == EnemyRole.Boss ? templates.First(t => t.Key == boss) : templates.First(t => t.Key.role == role);
                    float a = enemies.Count * 1.7f;
                    NavMesh.SamplePosition(new Vector3(Mathf.Sin(a) * 3f, 0f, Mathf.Cos(a) * 3f), out var at, 3f, NavMesh.AllAreas);
                    var e = Object.Instantiate(pair.Value, at.position, Quaternion.identity);
                    e.gameObject.SetActive(true);
                    e.SetTarget(player.Combatant);
                    e.Combatant.Health.Reset(100000);
                    enemies.Add(e);
                }
                Teleport(Vector3.zero);
                const float C = 8.55f;
                var goals = new List<Vector3> { new Vector3(C, 0f, C), new Vector3(C, 0f, -C), new Vector3(-C, 0f, -C), new Vector3(-C, 0f, C) };
                goals.AddRange(Seen);
                int n = 0;
                foreach (var goal in goals)
                {
                    // Metade imortal (como na medida dos chefões: só o corpo dos inimigos empurra), metade levando os golpes.
                    player.Combatant.GodMode = n++ % 2 == 0;
                    action = "espremido em " + goal.ToString("F1") + (player.Combatant.GodMode ? " imortal" : " com golpes");
                    if (NavMesh.SamplePosition(goal, out var near, 1.5f, NavMesh.AllAreas) && near.position.y < 0.3f) Teleport(near.position);
                    int count = Mathf.RoundToInt(SqueezeSeconds / Time.captureDeltaTime);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 to = CombatMath.Flatten(goal * 1.3f - player.transform.position);
                        Walk(to);
                        if (!player.Combatant.GodMode) player.Combatant.Health.Reset(100000);
                        if (i % 70 == 69)
                        {
                            // Inimigos empurrados contra a parede, um por vez.
                            var e = enemies[i / 70 % enemies.Count];
                            if (e != null) Knock(e.Combatant, Team.Player, CombatMath.Flatten(e.transform.position));
                        }
                        Check();
                        yield return null;
                    }

                    // Cercado no canto, ele tem de conseguir sair: esquiva para o meio e, a cada segundo, tenta outro lado (pode haver um bloco no caminho).
                    action = "saindo de " + goal.ToString("F1");
                    Vector3 from = player.transform.position;
                    int limit = Mathf.RoundToInt(EscapeSeconds / Time.captureDeltaTime), used = 0;
                    while (used < limit && (player.transform.position - from).magnitude < 2f)
                    {
                        Walk(Quaternion.Euler(0f, new[] { 0f, 70f, -70f }[Mathf.Min(2, (int)(used * Time.captureDeltaTime))], 0f) * CombatMath.Flatten(-from));
                        if (!player.Combatant.GodMode) player.Combatant.Health.Reset(100000);
                        if (used++ % 20 == 0) input.ScriptDodge();
                        Check();
                        yield return null;
                    }
                    slowestEscape = Mathf.Max(slowestEscape, used * Time.captureDeltaTime);
                    if (used >= limit) found.Add(where + ", " + action + ": preso, não saiu em " + EscapeSeconds + " s");
                }
                player.Combatant.GodMode = false;
                foreach (var e in enemies) if (e != null) Object.Destroy(e.gameObject);
                enemies.Clear();
                badEnemies.Clear();
                foreach (var b in Object.FindObjectsByType<EnemyBrain>()) Object.Destroy(b.gameObject);
                foreach (var p in Object.FindObjectsByType<Projectile>()) p.gameObject.SetActive(false);
                yield return null;
            }

            static bool Outside(Vector3 p) => Mathf.Abs(p.x) > RoomHalf || Mathf.Abs(p.z) > RoomHalf || p.y < -0.2f;

            float offMesh;
            bool noEnemies; // sala de entrada

            /// <summary>
            /// Na malha até 1,6 m no plano: num canto ou entre um móvel e a parede o jogador fica além da borda dela, mas ao alcance de
            /// todos (o golpe mais curto parte de 2,2 m).
            /// </summary>
            static bool OnMesh(Vector3 p) => NavMesh.SamplePosition(new Vector3(p.x, 0.08f, p.z), out var hit, 1.6f, NavMesh.AllAreas) && hit.position.y < 0.3f && p.y < MaxHeight;

            void Check()
            {
                frames++;
                if (Time.deltaTime <= 0f) frozen++;
                Vector3 p = player.transform.position;
                highest = Mathf.Max(highest, p.y);
                bool bad = p.y > MaxHeight || Outside(p);
                if (bad && !up)
                {
                    episodes++;
                    string near = string.Join(", ", enemies.Where(e => e != null).OrderBy(e => (e.transform.position - p).sqrMagnitude).Take(2)
                        .Select(e => e.name + " a " + Vector3.Distance(e.transform.position, p).ToString("F2")));
                    found.Add(where + ", " + action + ": jogador em " + p.ToString("F2") + "; " + near);
                }
                up = bad;
                offMesh = noEnemies || OnMesh(p) ? 0f : offMesh + Time.deltaTime;
                if (offMesh > 1f)
                {
                    lost++;
                    found.Add(where + ", " + action + ": jogador fora da malha por 1 s em " + p.ToString("F2"));
                    Teleport(Vector3.zero);
                    offMesh = 0f;
                }
                foreach (var e in enemies)
                {
                    if (e == null) continue;
                    var q = e.transform.position;
                    float gap = new Vector2(q.x - p.x, q.z - p.z).magnitude;
                    closest = Mathf.Min(closest, gap);
                    if (gap < 0.6f) inside++;
                    bool airborne = e is GuardEnemy;
                    if (!Outside(q) && (airborne || q.y < 0.3f)) { badEnemies.Remove(e); continue; }
                    if (!badEnemies.Add(e)) continue;
                    enemyEpisodes++;
                    found.Add(where + ", " + action + ": inimigo " + e.name + " em " + q.ToString("F2"));
                }
            }
        }
    }
}
