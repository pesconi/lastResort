using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.1 (ligação entre setores): os tipos de inimigo, os setores e o catálogo deles como assets em
    /// <c>Dados/Setores</c>. Os setores 2 e 3 são provisórios (salas cinza, inimigos e chefão do setor 1); as fatias 4.4 a 4.9
    /// trocam o conteúdo nos dados, sem mexer no carregador. Asset que já existe não é sobrescrito: vale o que está nele.
    /// </summary>
    public static class Etapa4_1
    {
        public const string RoomsDir = "Assets/_Project/Salas";
        public const string SectorsDir = "Assets/_Project/Dados/Setores";
        public const string CatalogPath = SectorsDir + "/CatalogoSetores.asset";
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-1";

        internal struct EnemyTypes
        {
            public EnemyDefinition chaser, shooter, ram, boss, welder, shield, runner, civilian, duelist, guard;
        }

        internal static EnemyTypes EnsureEnemies() => new EnemyTypes
        {
            chaser = EnsureEnemy("Perseguidor", "Perseguidor", EnemyRole.Light),
            shooter = EnsureEnemy("Atirador", "Atirador", EnemyRole.Ranged),
            ram = EnsureEnemy("Ariete", "Aríete", EnemyRole.Heavy),
            boss = EnsureEnemy("ChefeSeguranca", "Chefe de segurança", EnemyRole.Boss),
            welder = EnsureEnemy("Soldador", "Soldador", EnemyRole.Welder),
            shield = EnsureEnemy("Escudeiro", "Escudeiro", EnemyRole.Shield),
            runner = EnsureEnemy("Corredor", "Corredor", EnemyRole.Swarm),
            civilian = EnsureEnemy("CivilArmado", "Civil armado", EnemyRole.Civilian),
            duelist = EnsureEnemy("Colega", "Colega (chefão 2)", EnemyRole.Boss),
            guard = EnsureEnemy("Guarda", "Guarda pesado", EnemyRole.Guard),
        };

        static EnemyDefinition EnsureEnemy(string file, string displayName, EnemyRole role) =>
            Ensure<EnemyDefinition>("Inimigo_" + file, e =>
            {
                e.displayName = displayName;
                e.role = role;
            });

        /// <summary>Cria o que faltar dos três setores e do catálogo. As salas (prefabs) são refeitas sempre, no mesmo lugar.</summary>
        internal static SectorCatalog EnsureCampaign(EnemyTypes types, RoomLayout[] sector1, Func<int, Etapa3.LayoutSpec[], RoomLayout[]> build)
        {
            var enemies = new[] { types.chaser, types.shooter, types.ram };
            var first = Ensure<SectorDefinition>("Setor1", s =>
            {
                s.number = 1;
                s.rooms = sector1;
                s.enemies = enemies;
                s.boss = types.boss;
                s.bossName = "Chefe de segurança";
                s.memories = new SectorMemories { midpoint = StoryProgress.MidpointMemory, boss = StoryProgress.BossMemory, advance = new[] { 2, 3, 5, 6 } };
                s.voice = Etapa3_4.EnsureStory().voice;
            });
            var rooms2 = build(2, Etapa4_5.Specs);
            var second = Etapa4_6.Configure(Etapa4_5.Configure(Provisional(2, rooms2), rooms2), types);
            var third = Provisional(3, build(3, GreySpecs(3)));
            Etapa4_2.WireSectors(second, third); // memórias 8 a 22 e Voz (fatia 4.2)
            Etapa4_6.MarkCallsProvisional(second);
            return Ensure<SectorCatalog>("CatalogoSetores", c => c.sectors = new[] { first, second, third });

            // Sem memórias nem falas: os números 8 a 22 e a Voz entram na fatia 4.2, quando existirem no catálogo.
            SectorDefinition Provisional(int number, RoomLayout[] rooms) => Ensure<SectorDefinition>("Setor" + number, s =>
            {
                s.number = number;
                s.rooms = rooms;
                s.minRooms = s.maxRooms = rooms.Length;
                s.enemies = enemies;
                s.boss = types.boss;
                s.bossName = "Chefão do setor " + number + " (provisório)";
            });
        }

        /// <summary>Entrada vazia, três salas cinza e a arena do chefão 1 com outro nome.</summary>
        static Etapa3.LayoutSpec[] GreySpecs(int sector)
        {
            string suffix = " do setor " + sector + " (provisória)";
            bool second = sector == 2;
            var arena = Etapa3.Specs[Etapa3.Specs.Length - 1];
            return new[]
            {
                new Etapa3.LayoutSpec { name = "Entrada" + suffix },
                new Etapa3.LayoutSpec
                {
                    name = "Sala A" + suffix,
                    blocks = second
                        ? new[] { (new Vector3(-3.5f, 0f, 1f), new Vector3(2f, 1.4f, 4f)), (new Vector3(3.5f, 0f, 1f), new Vector3(2f, 1.4f, 4f)) }
                        : new[] { (new Vector3(0f, 0f, 2f), new Vector3(6f, 1.4f, 1f)) },
                    chasers = new[] { new Vector3(-6f, 0f, 6f), new Vector3(6f, 0f, 6f) },
                    shooters = new[] { new Vector3(0f, 0f, 6.5f) },
                },
                new Etapa3.LayoutSpec
                {
                    name = "Sala B" + suffix,
                    blocks = second
                        ? new[] { (new Vector3(0f, 0f, 2f), new Vector3(2.5f, 1.4f, 2.5f)) }
                        : new[] { (new Vector3(-4f, 0f, 3f), new Vector3(1.5f, 2f, 1.5f)), (new Vector3(4f, 0f, 0f), new Vector3(1.5f, 2f, 1.5f)) },
                    shooters = new[] { new Vector3(-6f, 0f, 6f), new Vector3(6f, 0f, 6f) },
                    rams = new[] { new Vector3(0f, 0f, 6.5f) },
                },
                new Etapa3.LayoutSpec
                {
                    name = "Sala C" + suffix,
                    blocks = second
                        ? new[] { (new Vector3(-5f, 0f, 2f), new Vector3(4f, 0.8f, 0.8f)), (new Vector3(5f, 0f, 2f), new Vector3(4f, 0.8f, 0.8f)) }
                        : new[]
                        {
                            (new Vector3(-5f, 0f, 1f), new Vector3(1.2f, 1.6f, 1.2f)), (new Vector3(0f, 0f, 3f), new Vector3(1.2f, 1.6f, 1.2f)),
                            (new Vector3(5f, 0f, 1f), new Vector3(1.2f, 1.6f, 1.2f)),
                        },
                    chasers = new[] { new Vector3(-6f, 0f, 5f), new Vector3(6f, 0f, 5f) },
                    shooters = new[] { new Vector3(-3f, 0f, 7f) },
                    rams = new[] { new Vector3(3f, 0f, 7f) },
                },
                new Etapa3.LayoutSpec { name = "Arena" + suffix, blocks = arena.blocks, bosses = arena.bosses, adds = arena.adds },
            };
        }

        static T Ensure<T>(string file, Action<T> init) where T : ScriptableObject
        {
            string path = SectorsDir + "/" + file + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Etapa3.EnsureFolder(SectorsDir);
            asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        [MenuItem("LastResort/Etapa 4.1 - Recriar cena dos setores e menu")]
        public static void CreateAll() => Etapa3_5.CreateAll();

        // ================================================================== Fumaça

        internal const string OldSaveArg = "-lr-save";
        internal const string OldSave = "{\"version\":1,\"progress\":{\"unlockedMemories\":[1,2],\"seenMemories\":[1,2],"
            + "\"voiceIds\":[\"voz_inicio\",\"voz_morte_a\"],\"voiceCounts\":[1,3],\"bestDepth\":4,\"attempts\":3,\"sectorsCompleted\":0,\"bestClearSeconds\":0.0}}";

        [Serializable]
        internal sealed class SaveFile
        {
            public int version;
            public ProgressData progress;
        }

        enum Step { Menu, FirstAttempt, Died, SecondAttempt, Restarted }

        /// <summary>
        /// Sem -quit. Continua de um save versão 1 (o da linha de comando, <c>-lr-save arquivo</c>, ou um embutido) e confere que
        /// nada se perdeu. Atravessa os setores 1 a 3 conferindo em cada porta a vida, as melhorias e a tentativa; morre no
        /// setor 3 e tem de voltar à cápsula do setor 1. Depois vence o ciclo e recomeça pela tela de fim. Pasta temporária.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 400f;
            const int CarriedHealth = 37;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + Guid.NewGuid().ToString("N"));
            var args = Environment.GetCommandLineArgs();
            int arg = Array.IndexOf(args, OldSaveArg);
            string oldSave = arg >= 0 && arg + 1 < args.Length ? File.ReadAllText(args[arg + 1]) : OldSave;
            var old = JsonUtility.FromJson<SaveFile>(oldSave).progress;

            var step = Step.Menu;
            float start = -1f, roomStart = 0f;
            int sector = 1, runs = 0, upgradesAtDoor = 0;
            bool done = false, left = false;
            RoomDirector seen = null;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa4_1", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado (" + step + ", " + RunState.Depth + ")"); Finish(errors); return; }

                if (step == Step.Menu)
                {
                    var menu = Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3) return;
                    Directory.CreateDirectory(folder);
                    Persistence.FolderOverride = folder;
                    File.WriteAllText(Persistence.ProgressPath, oldSave);
                    menu.Refresh();
                    menu.ContinueSaved();
                    CheckMigration(errors, old, oldSave);
                    step = Step.FirstAttempt;
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (director != seen)
                {
                    seen = director;
                    roomStart = now;
                    left = false;
                }
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) { upgrades.Choose(0); return; }
                if (left || now - roomStart < 0.5f) return;

                if (step == Step.Died || step == Step.Restarted)
                {
                    if (RunState.Runs != runs + 1 || !RunState.IsCapsule) errors.Add("A tentativa nova começou em " + RunState.Depth);
                    if (!director.Sector || director.Sector.number != 1) errors.Add("A cápsula carregou outro setor");
                    if (RunState.Upgrades.Count != 0) errors.Add("As melhorias passaram para a tentativa nova");
                    if (player.Combatant.Health.Fraction < 1f) errors.Add("A tentativa nova não começou com a vida cheia");
                    CheckSave(errors, old, step == Step.Died ? 2 : 5, step == Step.Died ? 1 : 2);
                    if (step == Step.Restarted) { Finish(errors); return; }
                    step = Step.SecondAttempt;
                    sector = 1;
                    return;
                }

                if (director.Status == RoomDirector.Outcome.PlayerDied) return;
                if (RunState.InFinal && !director.IsFinal) return;
                if (director.IsFinal)
                {
                    if (AttemptLog.Last == null || AttemptLog.Last.outcome != AttemptReport.CycleComplete) errors.Add("O ciclo vencido não ficou na medição");
                    step = Step.Restarted;
                    director.RestartCycle();
                    left = true;
                    return;
                }

                // Porta do chefão atravessada: mesma tentativa, setor seguinte, vida e melhorias levadas.
                if (RunState.Sector != sector)
                {
                    Debug.Log("[Etapa4_1] Setor " + sector + " -> " + RunState.Depth + "; vida " + player.Combatant.Health.Current + "; melhorias " + RunState.Upgrades.Count);
                    if (RunState.Sector != sector + 1 || RunState.Index != 0) errors.Add("A porta do setor " + sector + " levou a " + RunState.Depth);
                    if (RunState.Runs != runs) errors.Add("A porta do setor " + sector + " começou outra tentativa");
                    if (RunState.Upgrades.Count != upgradesAtDoor || upgradesAtDoor == 0) errors.Add("Melhorias na porta: " + upgradesAtDoor + "; depois: " + RunState.Upgrades.Count);
                    if (player.Combatant.Health.Current != CarriedHealth) errors.Add("Vida levada: " + player.Combatant.Health.Current + " (esperada " + CarriedHealth + ")");
                    if (Object.FindAnyObjectByType<ObjectiveBeacon>().IsShowing) errors.Add("A seta da cápsula apareceu na entrada do setor " + RunState.Sector);
                    sector = RunState.Sector;
                }

                if (step == Step.FirstAttempt && RunState.Sector == 3 && RunState.Index == 1)
                {
                    runs = RunState.Runs;
                    step = Step.Died;
                    left = true; // a tentativa nova já foi sorteada, mas a cena só recarrega depois do aviso de morte
                    player.Combatant.ExternalInvulnerable = false;
                    player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                    if (!player.IsDead) errors.Add("O jogador não morreu");
                    var report = AttemptLog.Last;
                    if (report == null || report.deepestSector != 3 || report.deepestRoom != 1 || report.rooms.Last().sector != 3 || report.rooms[0].sector != 1)
                        errors.Add("Medição da morte no setor 3: " + (report != null ? report.ToJsonLine() : "nenhuma"));
                    return;
                }

                player.Combatant.ExternalInvulnerable = true;
                if (RunState.Index > 0) Etapa3_4.KillAll();
                if (director.Status != RoomDirector.Outcome.Cleared || (RunState.Index > 0 && now - roomStart < 1f)) return;
                if (RunState.IsBossRoom)
                {
                    player.Combatant.Health.SetCurrent(CarriedHealth);
                    upgradesAtDoor = RunState.Upgrades.Count;
                    runs = RunState.Runs;
                    left = director.NextSector != null; // no último setor a cena fica: quem assume é a tela de fim
                }
                else left = true;
                Etapa3_4.Teleport(player, director.Exit.PassPoint);
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_1] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_1] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>Logo depois de continuar, antes de qualquer sala: tudo o que o save antigo tinha continua lá.</summary>
        static void CheckMigration(List<string> errors, ProgressData old, string oldSave)
        {
            if (Persistence.LastLoadStatus != LoadStatus.Loaded) errors.Add("O save antigo não foi lido (" + Persistence.LastLoadStatus + ")");
            var now = StoryState.Progress.Data;
            Same("memórias liberadas", old.unlockedMemories, now.unlockedMemories);
            Same("memórias vistas", old.seenMemories, now.seenMemories);
            Same("falas", old.voiceIds, now.voiceIds);
            Same("contagem das falas", old.voiceCounts, now.voiceCounts);
            if (now.attempts != old.attempts || now.sectorsCompleted != old.sectorsCompleted || now.bestClearSeconds != old.bestClearSeconds)
                errors.Add("Números perdidos na migração: " + JsonUtility.ToJson(now));
            if (now.bestDepth != old.bestDepth || now.deepestSector != (old.bestDepth >= 0 ? 1 : 0)) errors.Add("Profundidade migrada: " + StoryState.Progress.Best);
            string copy = Persistence.ProgressPath + ProgressStore.BackupSuffix + "1";
            if (!File.Exists(copy) || File.ReadAllText(copy) != oldSave) errors.Add("Sem a cópia fiel do save antigo em " + Path.GetFileName(copy));
            Debug.Log("[Etapa4_1] Save migrado: " + StoryState.Progress.Best + "; " + JsonUtility.ToJson(now));

            void Same<T>(string what, List<T> a, List<T> b)
            {
                if (!a.SequenceEqual(b)) errors.Add("Migração mudou " + what + ": " + string.Join(",", a) + " -> " + string.Join(",", b));
            }
        }

        /// <summary>O que está no disco depois de cada tentativa (a primeira morre no setor 3, sala 1; a segunda vence o ciclo).</summary>
        static void CheckSave(List<string> errors, ProgressData old, int sectorsWon, int attempts)
        {
            var data = ProgressStore.Load(Persistence.ProgressPath, out var status);
            if (status != LoadStatus.Loaded) { errors.Add("Save ilegível: " + status); return; }
            Debug.Log("[Etapa4_1] No disco: " + JsonUtility.ToJson(data));
            if (data.deepestSector != 3 || data.bestDepth != (attempts == 1 ? 1 : 4)) errors.Add("Profundidade no disco: setor " + data.deepestSector + ", sala " + data.bestDepth);
            if (data.attempts != old.attempts + attempts) errors.Add("Tentativas no disco: " + data.attempts);
            if (data.sectorsCompleted != old.sectorsCompleted + sectorsWon) errors.Add("Setores vencidos no disco: " + data.sectorsCompleted);
            if (data.bestClearSeconds <= 0f || (data.bestCycleSeconds > 0f) != (attempts == 2)) errors.Add("Tempos no disco: " + data.bestClearSeconds + " e " + data.bestCycleSeconds);
        }

        // ================================================================== Capturas

        /// <summary>Rodar sem -quit e sem -nographics: a porta do chefão 1, a entrada do setor 2 e uma sala dos setores 2 e 3.</summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            float sceneAt = 0f, start = -1f;
            int shot = 0;
            bool taken = false, done = false;
            RoomDirector seen = null;
            var files = new[] { "01_porta_do_chefao_1.png", "02_entrada_setor_2.png", "03_sala_setor_2.png", "04_sala_setor_3.png" };
            var campaign = AssetDatabase.LoadAssetAtPath<SectorCatalog>(CatalogPath);

            SmokeRunner.Run(Etapa3.ScenePath, "Capturas4_1", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 90f) { errors.Add("Tempo esgotado na captura " + shot); Finish(errors); return; }
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (director != seen)
                {
                    seen = director;
                    sceneAt = now;
                    taken = false;
                    if (shot == 0 && !RunState.IsBossRoom)
                    {
                        while (!RunState.IsBossRoom) RunState.Advance(100);
                        UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName);
                        return;
                    }
                }
                if (shot == 0 && !RunState.IsBossRoom) return;
                player.Combatant.ExternalInvulnerable = true;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); sceneAt = now; return; }
                if (shot == 0 && director.Status == RoomDirector.Outcome.Fighting)
                {
                    if (now - sceneAt < 0.5f) return;
                    Etapa3_4.KillAll();
                    Etapa3_4.Teleport(player, director.Exit.PassPoint + Vector3.back * 3f);
                    sceneAt = now;
                    return;
                }
                if (!taken)
                {
                    if (now - sceneAt < 1.5f) return;
                    var window = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
                    window.position = new Rect(0, 0, 1920, 1110);
                    window.Repaint();
                    ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, files[shot]));
                    taken = true;
                    sceneAt = now;
                    return;
                }
                if (now - sceneAt < 0.8f) return; // a captura é gravada no fim do quadro
                shot++;
                if (shot == files.Length) { Finish(errors); return; }
                if (shot == 1) { Etapa3_4.Teleport(player, director.Exit.PassPoint); sceneAt = now + 100f; return; }
                if (shot == 3) RunState.EnterSector(campaign.Find(3).Plan, 100);
                RunState.Advance(100);
                sceneAt = now + 100f;
                UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName);
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_1] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_1] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
