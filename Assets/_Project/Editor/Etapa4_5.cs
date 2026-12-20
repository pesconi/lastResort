using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Style;
using LastResort.Player;
using LastResort.Core;
using LastResort.Data;
using LastResort.Room;
using LastResort.Diagnostics;
using UnityEditor;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.5: as 12 salas do setor 2 (anéis habitacionais e hidroponia): entrada, 10 salas de combate e a arena do chefão.
    /// Layouts e peças em código (<see cref="PropKit"/>), cor de luz própria (<see cref="SectorLook"/>) e objetos humanos
    /// discretos pelo chão. Só números de sala: os de inimigos, ondas e chefão não mudam.
    /// </summary>
    public static class Etapa4_5
    {
        internal const string MaterialDir = "Assets/_Project/Materiais/Setor2";

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);
        static Vector3 S(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Bloco com tipo de peça: posição do centro no chão e tamanho do colisor.</summary>
        static (string kind, Vector3 pos, Vector3 size) B(string kind, float x, float z, float sx, float sy, float sz) => (kind, V(x, z), S(sx, sy, sz));

        static Etapa3.LayoutSpec Room(string name, (string kind, Vector3 pos, Vector3 size)[] blocks, Vector3[] chasers, Vector3[] shooters, Vector3[] rams,
            (string, Vector3, float)[] items = null) => new Etapa3.LayoutSpec
        {
            name = name,
            blocks = blocks.Select(b => (b.pos, b.size)).ToArray(),
            kinds = blocks.Select(b => b.kind).ToArray(),
            chasers = chasers, shooters = shooters, rams = rams,
            items = items ?? new (string, Vector3, float)[0],
        };

        /// <summary>
        /// Entrada (índice 0), 10 salas de combate e a arena do chefão (última). Nenhuma passagem é única, nenhuma tem beco
        /// sem saída e nenhum ponto de inimigo fica perto da entrada (0, -5); os objetos do chão ficam longe dos pontos.
        /// </summary>
        internal static readonly Etapa3.LayoutSpec[] Specs =
        {
            Room("Eclusa dos anéis",
                new[] { B("bench", -7.6f, 0.5f, 0.6f, 0.5f, 4.5f), B("bench", 7.6f, 0.5f, 0.6f, 0.5f, 4.5f), B("locker", -7.7f, 5.5f, 0.8f, 1.8f, 2.2f), B("locker", 7.7f, 5.5f, 0.8f, 1.8f, 2.2f) },
                new Vector3[0], new Vector3[0], new Vector3[0],
                new (string, Vector3, float)[] { ("shoe", V(-6.2f, -1.5f), 20f), ("mug", V(6.4f, 2.8f), 0f) }),
            Room("Alojamento das fileiras",
                new[] { B("bunk", -5.2f, 2.6f, 3.6f, 1.6f, 1.4f), B("bunk", 5.2f, 2.6f, 3.6f, 1.6f, 1.4f), B("bunk", 0f, 5.4f, 3.6f, 1.6f, 1.4f) },
                new[] { V(-7f, 5.8f), V(7f, 5.8f) }, new[] { V(0f, 7.3f) }, new[] { V(-3.8f, 6.6f), V(3.8f, 6.6f) },
                new (string, Vector3, float)[] { ("shoe", V(-1.2f, 0.4f), 70f), ("cloth", V(2.4f, 1.1f), 0f), ("mug", V(-7.8f, -0.6f), 0f) }),
            Room("Cabines de passagem",
                new[] { B("partition", -2.3f, 1.8f, 0.3f, 1.6f, 5f), B("partition", 2.3f, 1.8f, 0.3f, 1.6f, 5f), B("locker", -8f, 2f, 0.8f, 1.8f, 2.2f), B("locker", 8f, 2f, 0.8f, 1.8f, 2.2f) },
                new[] { V(-5.5f, 6.2f), V(5.5f, 6.2f) }, new[] { V(-6.8f, 6.9f), V(6.8f, 6.9f) }, new[] { V(0f, 6f) },
                new (string, Vector3, float)[] { ("toy", V(-4.6f, 1f), 40f), ("bag", V(5f, -0.5f), 15f) }),
            Room("Refeitório",
                new[] { B("table", -4.6f, 3f, 3f, 0.8f, 1.2f), B("table", 4.6f, 3f, 3f, 0.8f, 1.2f), B("bench", -4.6f, 1.6f, 3f, 0.45f, 0.45f), B("bench", 4.6f, 1.6f, 3f, 0.45f, 0.45f),
                    B("bench", -4.6f, 4.4f, 3f, 0.45f, 0.45f), B("bench", 4.6f, 4.4f, 3f, 0.45f, 0.45f) },
                new[] { V(0f, 6.5f), V(-2.5f, 7f), V(2.5f, 7f) }, new[] { V(-7.3f, 6.5f), V(7.3f, 6.5f) }, new[] { V(0f, 5.2f) },
                new (string, Vector3, float)[] { ("mug", V(-1.4f, 1.2f), 0f), ("mug", V(7.4f, 0.4f), 90f), ("toy", V(0.8f, 3f), 0f) }),
            Room("Hidroponia A",
                new[] { B("planter", -4.5f, 2.4f, 5f, 0.9f, 1.4f), B("planter", 4.5f, 2.4f, 5f, 0.9f, 1.4f) },
                new[] { V(0f, 6.2f), V(-3f, 7.2f), V(3f, 7.2f) }, new[] { V(-6.8f, 6.6f), V(6.8f, 6.6f) }, new[] { V(0f, 4.6f) },
                new (string, Vector3, float)[] { ("bag", V(-8f, 4.8f), 70f), ("shoe", V(1.2f, 0.2f), 0f) }),
            Room("Estufa",
                new[] { B("planter", -5.2f, 1.6f, 4f, 0.9f, 1.4f), B("planter", 0f, 4.4f, 4f, 0.9f, 1.4f), B("planter", 5.2f, 1.6f, 4f, 0.9f, 1.4f) },
                new[] { V(-3f, 6.8f), V(3f, 6.8f) }, new[] { V(-6.5f, 6.5f), V(6.5f, 6.5f) }, new[] { V(0f, 7f) },
                new (string, Vector3, float)[] { ("cloth", V(-1f, 1f), 50f), ("mug", V(8f, 4.5f), 0f) }),
            Room("Cabines de tripulação",
                new[] { B("partition", -4.5f, 2.4f, 0.3f, 1.6f, 3.6f), B("partition", 4.5f, 2.4f, 0.3f, 1.6f, 3.6f), B("partition", -6.9f, 5f, 3f, 1.6f, 0.3f), B("partition", 6.9f, 5f, 3f, 1.6f, 0.3f),
                    B("bunk", -7.4f, 2.2f, 1.4f, 1.5f, 3f), B("bunk", 7.4f, 2.2f, 1.4f, 1.5f, 3f) },
                new[] { V(0f, 6.4f), V(-2f, 7f), V(2f, 7f) }, new[] { V(-6.9f, 6.9f), V(6.9f, 6.9f) }, new[] { V(0f, 4.8f) },
                new (string, Vector3, float)[] { ("shoe", V(-2.2f, 0.4f), 120f), ("toy", V(2.8f, 3.4f), 0f), ("bag", V(-6f, 3.6f), 0f) }),
            Room("Anel do reator",
                new[] { B("tank", 0f, 3.2f, 4.6f, 1.4f, 3f) },
                new[] { V(-6.5f, 6.5f), V(6.5f, 6.5f) }, new[] { V(0f, 7.2f) }, new[] { V(-5f, 5.5f) },
                new (string, Vector3, float)[] { ("mug", V(-3.2f, 0.3f), 0f), ("cloth", V(5.4f, 1.6f), 30f) }),
            Room("Casa de bombas",
                new[] { B("column", -4.6f, 2.2f, 1.2f, 2.2f, 1.2f), B("column", 4.6f, 2.2f, 1.2f, 2.2f, 1.2f), B("column", -4.6f, 5.6f, 1.2f, 2.2f, 1.2f), B("column", 4.6f, 5.6f, 1.2f, 2.2f, 1.2f),
                    B("tank", 0f, 3.8f, 2.6f, 0.9f, 2.6f) },
                new[] { V(-7f, 4.2f), V(7f, 4.2f) }, new[] { V(0f, 7.2f) }, new[] { V(0f, 6.4f) },
                new (string, Vector3, float)[] { ("shoe", V(-1.8f, 0.6f), 10f), ("bag", V(2f, 0f), 200f) }),
            Room("Berçário de mudas",
                new[] { B("planter", -6.2f, 3.2f, 1.4f, 0.9f, 5.2f), B("planter", 6.2f, 3.2f, 1.4f, 0.9f, 5.2f), B("table", 0f, 5f, 2.6f, 0.8f, 1.1f) },
                new[] { V(0f, 7f), V(-3f, 6.5f), V(3f, 6.5f) }, new[] { V(-3.4f, 7.3f), V(3.4f, 7.3f) }, new[] { V(0f, 2.8f) },
                new (string, Vector3, float)[] { ("toy", V(-3f, 1.2f), 80f), ("mug", V(2.4f, 3.9f), 0f) }),
            Room("Enfermaria",
                new[] { B("bunk", -5.8f, 1.4f, 3.2f, 1.6f, 1.4f), B("bunk", -2f, 3.3f, 3.2f, 1.6f, 1.4f), B("bunk", 2f, 5.2f, 3.2f, 1.6f, 1.4f), B("table", 5.8f, 3f, 2.2f, 0.8f, 1.1f) },
                new[] { V(-6f, 6.4f), V(6.2f, 6.8f), V(-2.5f, 6.8f) }, new[] { V(6.5f, 5.5f) }, new[] { V(6f, 0.8f) },
                new (string, Vector3, float)[] { ("cloth", V(0f, 1f), 100f), ("shoe", V(-7.4f, 3.6f), 0f), ("mug", V(4.1f, 2.0f), 0f) }),
            // A arena do chefão (provisória, como o chefão): dois canteiros-coluna como cobertura baixa, espaço para as formações,
            // as placas (fora dos pontos de reforço e dos blocos) e os reforços pelos flancos.
            new Etapa3.LayoutSpec
            {
                name = "Pátio dos anéis (arena)",
                blocks = new[] { (V(-5f, 1.5f), S(1.3f, 1.6f, 1.3f)), (V(5f, 1.5f), S(1.3f, 1.6f, 1.3f)) },
                kinds = new[] { "planter", "planter" },
                bosses = new[] { V(0f, 5.5f) },
                adds = new[] { V(-6.5f, 5f), V(6.5f, 5f), V(-6.5f, -3f), V(6.5f, -3f) },
                items = new (string, Vector3, float)[] { ("shoe", V(-8f, 1f), 40f), ("bag", V(8f, -1f), 100f), ("mug", V(-7.8f, 4f), 0f) },
            },
        };

        /// <summary>Veste os blocos de uma sala do setor 2 com as peças e põe os objetos do chão.</summary>
        internal static void Dress(RoomLayout layout, Etapa3.LayoutSpec spec) => Dress(PropKit.Habitat(MaterialDir), layout, spec);

        /// <summary>O mesmo para qualquer setor: o kit de peças diz a cara dele.</summary>
        internal static void Dress(PropKit kit, RoomLayout layout, Etapa3.LayoutSpec spec)
        {
            var root = new GameObject("Peças").transform;
            root.SetParent(layout.transform, false);
            var blocks = layout.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bloco").ToArray();
            for (int i = 0; i < blocks.Length && spec.kinds != null; i++)
                kit.Dress(root, spec.kinds[i], spec.blocks[i].position, spec.blocks[i].size, blocks[i].GetComponent<Renderer>(), 101 + i * 7 + spec.name.Length);
            foreach (var (kind, position, yaw) in spec.items) kit.Item(root, kind, position, yaw);
        }

        /// <summary>Liga as salas novas ao setor 2 (o asset já existe, vindo da 4.1) e dá a ele a cor de luz própria.</summary>
        internal static SectorDefinition Configure(SectorDefinition sector, RoomLayout[] rooms)
        {
            sector.rooms = rooms;
            sector.minRooms = SectorGenerator.DefaultMinRooms;
            sector.maxRooms = SectorGenerator.DefaultMaxRooms;
            sector.look = new SectorLook
            {
                enabled = true,
                ambient = new Color(0.09f, 0.09f, 0.06f),
                fog = new Color(0.04f, 0.04f, 0.025f),
                lightColor = new Color(1f, 0.84f, 0.52f),
                lightMix = 0.65f,
                glowTint = new Color(1.15f, 0.95f, 0.45f),
                surfaceTint = new Color(1.25f, 1.1f, 0.82f),
                colorFilter = new Color(1.04f, 1.03f, 0.82f),
                shadowTone = new Color(0.46f, 0.5f, 0.3f),
                saturation = -12f,
            };
            EditorUtility.SetDirty(sector);
            return sector;
        }

        internal static string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-5";

        static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = point + Vector3.up * 0.05f;
            body.enabled = true;
        }

        /// <summary>
        /// Capturas (setor 2 pelo atalho de teste, pasta temporária): cada uma das 12 salas, com inimigos nas de combate (mistura
        /// de Corredor, Civil, Escudeiro, Atirador) e o chefão na arena, vistas pela câmera do jogo com a luz do setor.
        /// </summary>
        public static void Capturas() =>
            RunCapturas("Capturas4_5", CaptureDir, TestStartMode.Sector2, (role, k) =>
                role == EnemyRole.Light ? (k % 2 == 0 ? EnemyRole.Swarm : EnemyRole.Civilian) : role == EnemyRole.Heavy ? EnemyRole.Shield : role);

        /// <summary>Capturas das salas de um setor; <paramref name="pickRole"/> diz o que nasce em cada ponto (índice na sala).</summary>
        internal static void RunCapturas(string tag, string captureDir, TestStartMode mode, System.Func<EnemyRole, int, EnemyRole> pickRole)
        {
            Directory.CreateDirectory(captureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f, roomAt = -1f;
            int room = -1;
            bool inGame = false, done = false, prepared = false, captured = false;
            float since = 0f;
            GameObject current = null;
            Transform roomParent = null;
            var spawned = new List<EnemyBrain>();

            SmokeRunner.Run(Etapa3_5.MenuScenePath, tag, int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 240f) { errors.Add("Tempo esgotado na sala " + room); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (!inGame)
                {
                    if (menu == null || frame < 3) return;
                    TestStart.Activate(mode, folder);
                    menu.StartTestIfPending();
                    inGame = true;
                    since = now;
                    return;
                }
                if (director == null || player == null || loader == null || now - since < 1.5f) return;
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                if (!prepared)
                {
                    Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining();
                    var waves = Object.FindAnyObjectByType<RoomWaves>();
                    if (waves != null) waves.enabled = false;
                    foreach (var e in Object.FindObjectsByType<EnemyBrain>()) Object.Destroy(e.gameObject);
                    player.Combatant.Health.Reset(100000);
                    current = loader.Current.gameObject;
                    roomParent = loader.Current.transform.parent;
                    prepared = true;
                    return;
                }
                var sector = loader.Sector;
                if (room >= 0 && !captured)
                {
                    if (now - roomAt < 2.6f) return;
                    Capture((room + 1).ToString("00") + "_" + Slug(sector.rooms[room].DisplayName) + ".png");
                    captured = true;
                    roomAt = now;
                    return;
                }
                if (room >= 0 && now - roomAt < 0.8f) return; // a captura sai no fim do quadro
                room++;
                if (room >= sector.rooms.Length) { Finish(errors); return; }
                foreach (var e in spawned) if (e != null) Object.Destroy(e.gameObject);
                spawned.Clear();
                if (current != null) Object.Destroy(current);
                var layout = Object.Instantiate(sector.rooms[room], roomParent);
                current = layout.gameObject;
                Teleport(player, new Vector3(0f, 0f, -5f));
                int n = 0;
                foreach (var spawn in layout.Spawns) Add(spawn.enemy.role, spawn.point.position, n++);
                foreach (var point in layout.BossSpawns) Add(EnemyRole.Boss, point.position, 0);
                roomAt = now;
                captured = false;

                void Add(EnemyRole role, Vector3 at, int k)
                {
                    var pick = role == EnemyRole.Boss ? role : pickRole(role, k);
                    var template = pick == EnemyRole.Boss ? Object.FindObjectsByType<BossEnemy>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault() : loader.PickTemplate(pick, 0);
                    if (template == null) { errors.Add("Sem molde para " + pick); return; }
                    var e = Object.Instantiate(template, at, Quaternion.Euler(0f, 180f, 0f));
                    e.gameObject.SetActive(true);
                    director.Register(e);
                    spawned.Add(e);
                }
            }, null);

            static string Slug(string s) => new string(s.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()).Trim('_');

            void Capture(string name)
            {
                var window = EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.position = new Rect(0, 0, 1920, 1110);
                window.Repaint();
                ScreenCapture.CaptureScreenshot(Path.Combine(captureDir, name));
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[" + tag + "] Capturas em " + captureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[" + tag + "] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>
        /// Fumaça da 4.5 (sem <c>-quit</c>): o piloto automático atravessa o setor 2 inteiro, até ter passado pelas 12 salas e
        /// pelo chefão, vai ao setor 3 e confere as memórias 12 e 14. O que ela confere está em <see cref="RunSectorSmoke"/>.
        /// </summary>
        public static void SmokeTest() =>
            RunSectorSmoke("Etapa4_5", 2, TestStartMode.Sector2, () => RunState.Sector == 3, new[] { 12, 14 }, "o setor 3");

        /// <summary>
        /// O piloto atravessa o setor em tentativas novas (sementes diferentes) até ter passado pelas 12 salas e saído dele; a
        /// cada sala confere que todo inimigo nasce na malha, tem caminho até o jogador e que o jogador tem caminho até a porta.
        /// Falha com aviso de NavMesh, sala sem caminho ou tempo esgotado. <paramref name="left"/> diz se a porta do chefão
        /// foi atravessada, e <paramref name="memories"/> o que já deve ter saído então.
        /// </summary>
        internal static void RunSectorSmoke(string tag, int number, TestStartMode mode, System.Func<bool> left, int[] memories, string after)
        {
            const float Timeout = 520f;
            const int MaxAttempts = 8;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-" + tag + "-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f;
            bool done = false, attached = false;
            int attempts = 0, navWarnings = 0, crossed = 0;
            string checkedKey = "";
            var seen = new HashSet<string>();
            var errorsSeen = new List<string>();
            AutoPlay bot = null;
            Application.LogCallback hook = (text, stack, type) =>
            {
                if (type == LogType.Warning && (text.Contains("fora da NavMesh") || text.Contains("FORA DA NAVMESH"))) navWarnings++;
            };
            Application.logMessageReceived += hook;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, tag, int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado: " + seen.Count + "/12 salas em " + attempts + " tentativas");
                    Finish(errors);
                    return;
                }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var loader = Object.FindAnyObjectByType<RoomLoader>();
                if (!attached)
                {
                    if (menu == null || frame < 3) return;
                    Persistence.FolderOverride = folder;
                    TestStart.Activate(mode, folder);
                    menu.StartTestIfPending();
                    bot = AutoPlay.Attach(8f);
                    attached = true;
                    attempts = 1;
                    return;
                }
                if (menu != null) return; // entre uma tentativa e outra o AutoPlay mantém o menu andando
                if (director == null || player == null || loader == null) return;

                if (left())
                {
                    crossed++;
                    foreach (int memory in memories)
                        if (!StoryState.Progress.IsUnlocked(memory)) errors.Add("Memória " + memory + " (setor " + number + ") não saiu");
                    if (seen.Count >= 12 || attempts >= MaxAttempts) { Finish(errors); return; }
                    attempts++;
                    Time.timeScale = 1f;
                    TestStart.Activate(mode, folder);
                    SceneManager.LoadScene(Etapa3_5.MenuScenePath.Replace("Assets/Scenes/", "").Replace(".unity", ""));
                    return;
                }
                if (RunState.Sector != number) return;
                string name = loader.Current != null ? loader.Current.DisplayName : "";
                if (name.Length == 0) return;
                seen.Add(name);
                string key = attempts + "/" + RunState.Index + "/" + name;
                if (director.Status == RoomDirector.Outcome.Fighting && key != checkedKey)
                {
                    checkedKey = key;
                    var layout = loader.Current;
                    foreach (var e in Object.FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                    {
                        var agent = e.GetComponent<NavMeshAgent>();
                        if (!agent.isOnNavMesh) { errors.Add(name + ": " + e.name + " fora da malha"); continue; }
                        var path = new NavMeshPath();
                        if (!NavMesh.CalculatePath(e.transform.position, player.transform.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                            errors.Add(name + ": " + e.name + " sem caminho até o jogador (preso)");
                    }
                    if (director.Exit != null)
                    {
                        var path = new NavMeshPath();
                        var door = director.Exit.PassPoint;
                        if (!NavMesh.CalculatePath(player.transform.position, door, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                            errors.Add(name + ": sem caminho do jogador até a porta");
                    }
                    if (layout == null) errors.Add("sala sem layout");
                }
            }, errors => { });

            void Finish(List<string> errors)
            {
                done = true;
                Application.logMessageReceived -= hook;
                Time.timeScale = 1f;
                if (navWarnings > 0) errors.Add("Avisos de NavMesh: " + navWarnings);
                if (seen.Count < 12) errors.Add("Só " + seen.Count + "/12 salas vistas (" + string.Join(", ", seen) + ")");
                if (crossed == 0) errors.Add("Nunca passou do setor " + number + " para " + after);
                Debug.Log("[" + tag + "] Salas vistas: " + seen.Count + "/12 em " + attempts + " tentativas; passagens para " + after + ": " + crossed + "; erros: " + errors.Count);
                foreach (var e in errors.Distinct()) Debug.Log("[" + tag + "] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
