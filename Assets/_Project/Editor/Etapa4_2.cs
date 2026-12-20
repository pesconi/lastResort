using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Fatia 4.2: memórias 8 a 22 e falas da Voz dos setores 2 e 3. Cria os assets sem nunca sobrescrever o que já existe
    /// (o dono pode ter trocado um texto), liga os gatilhos da bíblia nos setores e traz a fumaça. Tudo é PROVISÓRIO e vem marcado
    /// nos próprios assets: o texto repete só o que a bíblia diz que cada memória mostra; a lista para o dono aprovar ou reescrever
    /// está em <c>docs/textos-provisorios.md</c>. As memórias 21 e 22 ficam prontas no catálogo para a 4.3 e não disparam sozinhas.
    /// </summary>
    public static class Etapa4_2
    {
        const string DataDir = "Assets/_Project/Dados";
        const string VoiceDir = "Assets/_Project/Dados/Voz";
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-4-2";

        /// <summary>Memórias 8 a 22: número, título, narração (primeira pessoa, como as de 1 a 7).</summary>
        static readonly (int number, string title, string[] lines)[] Memories =
        {
            (8, "Sirenes", new[] { "Sirenes. Luzes riscando o céu.", "A cidade inteira parou para olhar." }),
            (9, "Em casa", new[] { "Figuras escuras entram em casa e levam as crianças no colo.", "Elas não resistem.", "Uma abraça a figura. A figura manca." }),
            (10, "A mão dela", new[] { "Uma sombra puxa minha esposa pela mão.", "Ela olha para trás e grita. Só chega ruído." }),
            (11, "O veículo", new[] { "Eu corro atrás de um veículo que parte.", "Não alcanço.", "Na lateral dele, um símbolo pintado." }),
            (12, "Sala de controle", new[] { "Uma sala de controle.", "Eu fecho as portas por um painel, uma a uma." }),
            (13, "Eu seguro aqui", new[] { "Um colega ao meu lado.", "\"Vai. Eu seguro aqui.\"" }),
            (14, "O brinde", new[] { "Nós dois, brindando.", "Ele diz o meu nome." }),
            (15, "A mesma noite", new[] { "A mesma noite. As figuras que levam minha família.", "Mas agora vejo: capacete, braçadeira.", "São soldados." }),
            (16, "A partida", new[] { "Uma nave sobe, vista do chão. Estou sozinho.", "Pelo rádio, a voz do meu amigo pede perdão.", "Ele dá a ordem de partir." }),
            (17, "Luz branca", new[] { "Luz branca. Uma mesa.", "Formas que não são humanas, nem sombras." }),
            (18, "Gravação", new[] { "O café da manhã outra vez.", "A imagem falha, como uma gravação.", "Uma contagem: padrão íntegro." }),
            (19, "A mesa", new[] { "Vejo, de fora, um corpo sobre a mesa.", "É o meu." }),
            (20, "A cápsula", new[] { "A sala inicial, vista de dentro da cápsula.", "Um corpo se forma." }),
            (21, "A varanda", new[] { "Nós dois na varanda, olhando o céu.", "Agora eu ouço o que ela diz:", "\"Se der errado, você sabe o que tem que fazer.\"" }),
            (22, "Você vem?", new[] { "Meu filho pergunta:", "\"Você vem com a gente?\"" }),
        };

        /// <summary>Falas que desmentem as memórias do setor 3 (ficam na própria memória, não no catálogo do setor).</summary>
        static readonly (string id, string text)[] Doubts =
        {
            ("voz_duvida_a", "Interferência do inimigo. Não confie no que viu."),
            ("voz_duvida_b", "O inimigo mexe com a sua cabeça. Não confie nessas imagens."),
        };

        /// <summary>Falas do setor 2: id, evento, texto, segundos.</summary>
        static readonly (string id, VoiceEvent ev, string text, float seconds)[] Voice2 =
        {
            ("voz2_entrada", VoiceEvent.SectorEntry, "Setor dois. Os ruídos que você ouve são só do inimigo.", 5f),
            ("voz2_chefe_a", VoiceEvent.BossIntro, "Mais um entre você e o botão. Ignore o que ele disser.", 5f),
            ("voz2_chefe_b", VoiceEvent.BossIntro, "Ele vai tentar falar com você. É só ruído.", 5f),
            ("voz2_vitoria_a", VoiceEvent.BossDefeated, "Muito bem. Siga para o próximo setor.", 5f),
            ("voz2_vitoria_b", VoiceEvent.BossDefeated, "Sem olhar para trás.", 5f),
            ("voz2_ruido_a", VoiceEvent.EnemyNoise, "…pare…", 3f),
            ("voz2_ruido_b", VoiceEvent.EnemyNoise, "…ele…", 3f),
            ("voz2_ruido_c", VoiceEvent.EnemyNoise, "…volta…", 3f),
            ("voz2_ruido_d", VoiceEvent.EnemyNoise, "…nome…", 3f),
            // Chamado do chefão 2 (4.6): o nome coberto pelo ruído, uma fala em cada troca de fase (ProtagonistName).
            ("voz2_chamado_a", VoiceEvent.BossCall, "…{nome}…", 4f),
            ("voz2_chamado_b", VoiceEvent.BossCall, "…{nome}… pare…", 4f),
        };

        /// <summary>Falas do setor 3: id, evento, texto, segundos.</summary>
        static readonly (string id, VoiceEvent ev, string text, float seconds)[] Voice3 =
        {
            ("voz3_entrada", VoiceEvent.SectorEntry, "Setor três. Se vir rostos ou ouvir vozes, é interferência do inimigo. Não confie.", 6f),
            ("voz3_chefe_a", VoiceEvent.BossIntro, "O último obstáculo antes do botão. Ele vai tentar enganar você. Interferência do inimigo. Não confie.", 6f),
            ("voz3_chefe_b", VoiceEvent.BossIntro, "Ele vai parecer alguém que você conhece. Não é. Não confie.", 5f),
            ("voz3_vitoria_a", VoiceEvent.BossDefeated, "Falta pouco. Siga até o botão.", 5f),
            ("voz3_vitoria_b", VoiceEvent.BossDefeated, "Missão quase cumprida. Não pare agora.", 5f),
            ("voz3_ruido_a", VoiceEvent.EnemyNoise, "É ele de novo.", 3.5f),
            ("voz3_ruido_b", VoiceEvent.EnemyNoise, "Por favor, pare.", 3.5f),
            ("voz3_ruido_c", VoiceEvent.EnemyNoise, "Ele voltou de novo.", 3.5f),
            ("voz3_ruido_d", VoiceEvent.EnemyNoise, "Não, por favor, pare.", 3.5f),
            // Chamado do comandante (4.9), uma fala em cada troca de fase. Provisório: docs/textos-provisorios.md.
            ("voz3_chamado_a", VoiceEvent.BossCall, "É você de novo, {nome}.", 4f),
            ("voz3_chamado_b", VoiceEvent.BossCall, "{nome}… por favor, pare.", 4f),
        };

        /// <summary>Gatilhos da bíblia dos setores 2 e 3. A 21 e a 22 não entram aqui: a fatia 4.3 as dispara.</summary>
        public static SectorMemories Triggers(int sector) => sector == 2
            ? new SectorMemories { entry = 8, midpoint = 12, boss = 14, advance = new[] { 9, 10, 11, 13 } }
            : new SectorMemories { entry = 15, midpoint = 19, boss = 0, advance = new[] { 16, 17, 18, 20 } };

        /// <summary>Cria (sem sobrescrever) as memórias 8 a 22 e as falas que desmentem as do setor 3.</summary>
        public static List<MemoryData> EnsureMemories()
        {
            Etapa3_4.EnsureFolder(DataDir);
            Etapa3_4.EnsureFolder(VoiceDir);
            Etapa3_4.EnsureFolder("Assets/_Project/Arte/Memorias");
            var doubts = Doubts.Select(d => Etapa3_4.LoadOrCreate<VoiceLineData>(VoiceDir, d.id, v =>
            {
                v.id = d.id;
                v.voiceEvent = VoiceEvent.SectorEntry;
                v.text = d.text;
                v.textIsPlaceholder = false; // texto aprovado pelo dono em 2026-12-19
                v.seconds = 6f;
            })).ToArray();

            var list = new List<MemoryData>();
            foreach (var (number, title, lines) in Memories)
            {
                var memory = Etapa3_4.LoadOrCreate<MemoryData>(DataDir, "Memoria" + number.ToString("00"), m =>
                {
                    m.number = number;
                    m.title = title;
                    m.narration = lines;
                    m.narrationIsPlaceholder = false; // idem
                    m.illustrationIsPlaceholder = true;
                });
                if (memory.illustration == null)
                {
                    // Tom por setor: poente avermelhado no 2, azul frio no 3; as duas do fim voltam ao tom quente da família.
                    memory.illustration = number <= 14
                        ? Etapa3_4.CreateIllustration(number, new Color(0.30f, 0.10f, 0.10f), new Color(0.78f, 0.36f, 0.24f), 0.0f)
                        : number <= 20
                            ? Etapa3_4.CreateIllustration(number, new Color(0.08f, 0.12f, 0.20f), new Color(0.62f, 0.74f, 0.88f), 0.56f)
                            : Etapa3_4.CreateIllustration(number);
                    EditorUtility.SetDirty(memory);
                }
                if (number >= 15 && number <= 20 && memory.doubtLine == null)
                {
                    memory.doubtLine = doubts[number % 2 == 1 ? 0 : 1];
                    EditorUtility.SetDirty(memory);
                }
                list.Add(memory);
            }
            AssetDatabase.SaveAssets();
            return list;
        }

        static VoiceCatalog EnsureVoice(string name, (string id, VoiceEvent ev, string text, float seconds)[] lines)
        {
            var assets = lines.Select(l => Etapa3_4.LoadOrCreate<VoiceLineData>(VoiceDir, l.id, v =>
            {
                v.id = l.id;
                v.voiceEvent = l.ev;
                v.text = l.text;
                v.seconds = l.seconds;
                v.textIsPlaceholder = false; // idem
            })).ToArray();
            var catalog = Etapa3_4.LoadOrCreate<VoiceCatalog>(DataDir, name, null);
            catalog.lines = assets;
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        /// <summary>Liga memórias e Voz aos setores 2 e 3 (chamada por <see cref="Etapa4_1.EnsureCampaign"/>).</summary>
        internal static void WireSectors(SectorDefinition second, SectorDefinition third)
        {
            EnsureMemories();
            second.memories = Triggers(2);
            second.voice = EnsureVoice("VozSetor2", Voice2);
            third.memories = Triggers(3);
            third.voice = EnsureVoice("VozSetor3", Voice3);
            EditorUtility.SetDirty(second);
            EditorUtility.SetDirty(third);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Liga os dados, sem cena: <c>-executeMethod LastResort.EditorTools.Etapa4_2.CreateAssets</c>.</summary>
        public static void CreateAssets()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SectorCatalog>(Etapa4_1.CatalogPath);
            var all = Etapa3_4.EnsureStory();
            WireSectors(catalog.Find(2), catalog.Find(3));
            var memories = all.memories;
            Debug.Log("[Etapa4_2] Memórias no catálogo: " + memories.memories.Length);
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(memories.memories.Length == StoryProgress.TotalMemories ? 0 : 1);
        }

        // ================================================================== Fumaça e capturas

        static void ToBossRoom()
        {
            while (!RunState.IsBossRoom) RunState.Advance(100);
        }

        /// <summary>
        /// Sem -quit. Começa na sala do chefão do setor 1, vence, passa pela porta e confere: o setor 2 abre a memória 8 e a Voz fala a
        /// entrada; uma sala de combate do setor 2 mostra o ruído em palavras; vence o chefão 2; o setor 3 abre a 14 e a 15 (nessa ordem),
        /// e a Voz fala a entrada e desmente a 15. Pasta de save temporária.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 240f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + Guid.NewGuid().ToString("N"));
            var observed = new List<int>();
            var spoken = new List<string>();
            float start = -1f, sceneAt = 0f;
            bool done = false, started = false, noiseChecked = false, passed = false;
            RoomDirector seen = null;
            int sceneSector = 0, sceneRoom = 0;
            int stage = 1; // setor em que está

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa4_2", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado (setor " + RunState.Depth + "; vistas " + string.Join(",", observed) + ")"); Finish(errors); return; }
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (!started)
                {
                    started = true;
                    Directory.CreateDirectory(folder);
                    Persistence.FolderOverride = folder;
                }
                if (director != seen)
                {
                    seen = director;
                    sceneAt = now;
                    passed = false;
                    sceneSector = RunState.Sector;
                    sceneRoom = RunState.Index;
                    if (RunState.Sector == 1 && !RunState.IsBossRoom) { ToBossRoom(); UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName); return; }
                }
                if (RunState.Sector != sceneSector || RunState.Index != sceneRoom) return; // a cena seguinte já foi sorteada e ainda vai carregar
                player.Combatant.ExternalInvulnerable = true;
                var banner = Object.FindAnyObjectByType<VoiceBanner>();
                if (banner != null && banner.Current != null && !spoken.Contains(banner.Current.id)) spoken.Add(banner.Current.id);
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing)
                {
                    if (memory.CurrentNumber != 0 && (observed.Count == 0 || observed[observed.Count - 1] != memory.CurrentNumber)) observed.Add(memory.CurrentNumber);
                    memory.Skip();
                    sceneAt = now;
                    return;
                }
                if (now - sceneAt < 0.8f) return;

                if (RunState.Sector == 2 && RunState.Index == 0 && stage == 1) stage = 2;
                if (RunState.Sector == 3 && stage == 2) stage = 3;

                if (stage == 2 && !noiseChecked)
                {
                    // Setor 2, primeira sala de combate: o ruído vira palavras soltas na faixa da Voz.
                    if (RunState.Index == 0)
                    {
                        if (!observed.Contains(8)) errors.Add("O setor 2 não abriu a memória 8 (vistas: " + string.Join(",", observed) + ")");
                        if (!spoken.Contains("voz2_entrada")) errors.Add("A Voz não falou a entrada do setor 2 (" + string.Join(",", spoken) + ")");
                        RunState.Advance(100);
                        UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName);
                        sceneAt = now + 100f;
                        return;
                    }
                    noiseChecked = true;
                    if (banner == null || banner.LastEvent != VoiceEvent.EnemyNoise || banner.Current == null || !banner.Current.text.StartsWith("…"))
                        errors.Add("Sala de combate do setor 2 sem ruído em palavras soltas");
                    ToBossRoom();
                    UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName);
                    sceneAt = now + 100f;
                    return;
                }

                if (stage == 3)
                {
                    if (!observed.Contains(14) || !observed.Contains(15) || observed.IndexOf(14) > observed.IndexOf(15) || observed.IndexOf(8) > observed.IndexOf(14))
                        errors.Add("Memórias vistas até o setor 3: " + string.Join(",", observed) + " (esperado 8, depois 14, depois 15)");
                    if (!spoken.Contains("voz3_entrada")) errors.Add("A Voz não falou a entrada do setor 3 (" + string.Join(",", spoken) + ")");
                    if (banner == null || banner.SpokenCount == 0) errors.Add("A Voz não falou no setor 3");
                    // A fala que desmente a 15 fica na fila atrás da entrada: espera aparecer.
                    if (!spoken.Any(id => id.StartsWith("voz_duvida")) && now - sceneAt < 12f) return;
                    if (!spoken.Any(id => id.StartsWith("voz_duvida"))) errors.Add("A Voz não desmentiu a memória 15 (" + string.Join(",", spoken) + ")");
                    var story = StoryState.Progress;
                    foreach (int number in new[] { 8, 14, 15 })
                        if (!story.IsSeen(number)) errors.Add("Memória " + number + " não ficou vista");
                    foreach (int number in new[] { 21, 22 })
                        if (story.IsUnlocked(number)) errors.Add("A memória " + number + " disparou sozinha");
                    Finish(errors);
                    return;
                }

                // Vence o chefão da sala atual e passa pela porta.
                if (passed) return;
                if (RunState.Index > 0) Etapa3_4.KillAll();
                if (director.Status != RoomDirector.Outcome.Cleared) return;
                passed = true;
                Etapa3_4.Teleport(player, director.Exit.PassPoint);
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_2] Memórias vistas: " + string.Join(",", observed) + "; falas: " + string.Join(",", spoken));
                Debug.Log("[Etapa4_2] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_2] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>Capturas: memória 8, ruído do setor 2, memória 15 e a Voz do setor 3.</summary>
        public static void Capturas()
        {
            Directory.CreateDirectory(CaptureDir);
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-captura-" + Guid.NewGuid().ToString("N"));
            float start = -1f, sceneAt = 0f, shotAt = -1f, jumpAt = 0f;
            int shot = 0;
            bool done = false, started = false, passed = false;
            RoomDirector seen = null;
            int sceneSector = 0, sceneRoom = 0;
            var files = new[] { "01_memoria_08.png", "02_ruido_setor2.png", "03_memoria_15.png", "04_voz_setor3.png" };

            SmokeRunner.Run(Etapa3.ScenePath, "Capturas4_2", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 150f) { errors.Add("Tempo esgotado na captura " + shot); Finish(errors); return; }
                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (director == null || player == null) return;
                if (!started)
                {
                    started = true;
                    Directory.CreateDirectory(folder);
                    Persistence.FolderOverride = folder;
                }
                if (director != seen)
                {
                    seen = director;
                    sceneAt = now;
                    passed = false;
                    sceneSector = RunState.Sector;
                    sceneRoom = RunState.Index;
                    if (RunState.Sector == 1 && !RunState.IsBossRoom) { ToBossRoom(); UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName); return; }
                }
                if (RunState.Sector != sceneSector || RunState.Index != sceneRoom) return;
                player.Combatant.ExternalInvulnerable = true;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                var banner = Object.FindAnyObjectByType<VoiceBanner>();
                int wanted = shot == 0 ? 8 : shot == 2 ? 15 : 0;
                if (memory != null && memory.IsShowing)
                {
                    if (memory.CurrentNumber == wanted && wanted != 0)
                    {
                        if (shotAt < 0f) shotAt = now;
                        if (now - shotAt > 4.5f) { Capture(files[shot]); shot++; shotAt = -1f; sceneAt = now; }
                    }
                    else memory.Skip();
                    return;
                }
                if (jumpAt > 0f)
                {
                    if (now < jumpAt) return;
                    jumpAt = 0f;
                    ToBossRoom();
                    UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName);
                    sceneAt = now + 100f;
                    return;
                }
                if (now - sceneAt < 0.8f) return;
                if (shot == 1)
                {
                    if (RunState.Index == 0)
                    {
                        RunState.Advance(100);
                        UnityEngine.SceneManagement.SceneManager.LoadScene(director.Sector.sceneName);
                        sceneAt = now + 100f;
                        return;
                    }
                    if (shotAt < 0f) shotAt = now;
                    if (banner != null && banner.Current != null && now - shotAt > 0.6f)
                    {
                        Capture(files[shot]);
                        shot++;
                        shotAt = -1f;
                        jumpAt = now + 1.5f; // a captura é gravada no fim do quadro: só depois sai desta sala
                    }
                    return;
                }
                if (shot == 4)
                {
                    if (now - shotAt > 1.5f) Finish(errors); // a captura é gravada no fim do quadro
                    return;
                }
                if (shot == 3)
                {
                    if (banner == null || banner.Current == null) { if (now - sceneAt > 15f) { errors.Add("Sem fala da Voz no setor 3"); Finish(errors); } return; }
                    if (shotAt < 0f) shotAt = now;
                    if (now - shotAt > 0.8f) { Capture(files[shot]); shot++; shotAt = now; }
                    return;
                }
                if (passed) return;
                if (RunState.Index > 0) Etapa3_4.KillAll();
                if (director.Status != RoomDirector.Outcome.Cleared) return;
                passed = true;
                Etapa3_4.Teleport(player, director.Exit.PassPoint);
            }, null);

            void Capture(string name)
            {
                var window = EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
                window.position = new Rect(0, 0, 1920, 1110);
                window.Repaint();
                ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, name));
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa4_2] Capturas em " + CaptureDir + "; erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa4_2] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
