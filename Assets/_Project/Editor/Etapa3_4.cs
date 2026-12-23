using System.Collections.Generic;
using System.IO;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.4: memórias 1 a 7 do setor 1 e falas da Voz. Cria os assets (memórias, catálogos, falas) sem nunca
    /// sobrescrever o que já existe, liga tudo na cena do setor e traz a fumaça. Ilustrações, narrações das memórias 2 a 7
    /// e textos da Voz são PROVISÓRIOS (marcados nos próprios assets): o dono escreve ou aprova os finais.
    /// </summary>
    public static class Etapa3_4
    {
        const string DataDir = "Assets/_Project/Dados";
        const string VoiceDir = "Assets/_Project/Dados/Voz";
        const string ArtDir = "Assets/_Project/Arte/Memorias";

        /// <summary>Memórias 2 a 7: título e narração mínima. Só repetem o que a bíblia diz que a memória mostra.</summary>
        static readonly (int number, string title, string[] lines)[] Memories =
        {
            (2, "Bicicleta", new[] { "Eu ensino meu filho a andar de bicicleta.", "No meu pulso, uma pulseira com um código." }),
            (3, "Aniversário", new[] { "É o aniversário da minha filha.", "Minha esposa chega atrasada, de uniforme escuro.", "O padrinho, um homem alto que manca, traz o bolo." }),
            (4, "O painel", new[] { "Minhas mãos num painel.", "Um corredor metálico." }),
            (5, "Varanda", new[] { "Nós dois na varanda, olhando o céu.", "Ela diz alguma coisa. Só chega ruído." }),
            (6, "A promessa", new[] { "Meu filho pergunta: você vem com a gente?", "Eu prometo que sim." }),
            (7, "Vestiário", new[] { "Eu e um homem grande, rindo num vestiário.", "Os trajes pesados pendurados." }),
        };

        /// <summary>Falas provisórias da Voz (curtas, tom acolhedor que impõe a missão). id, evento, texto.</summary>
        static readonly (string id, VoiceEvent ev, string text)[] Voices =
        {
            ("voz_inicio", VoiceEvent.FirstStart, "Bem-vindo de volta. O escudo da nave barra armas, então use as mãos. Elimine os invasores e aperte o botão de autodestruição."),
            ("voz_morte_a", VoiceEvent.DeathNoAdvance, "Acontece. Você está inteiro de novo. Foco na missão."),
            ("voz_morte_b", VoiceEvent.DeathNoAdvance, "Ainda estou aqui. A Terra conta com você."),
            ("voz_morte_c", VoiceEvent.DeathNoAdvance, "Respire. Recomece."),
            ("voz_morte_d", VoiceEvent.DeathNoAdvance, "Sem pressa, mas sem parar. A missão não espera."),
            ("voz_avanco_a", VoiceEvent.DeathAdvance, "Você foi mais longe desta vez. Continue."),
            ("voz_avanco_b", VoiceEvent.DeathAdvance, "Isso. Mais fundo na nave."),
            ("voz_chefe_a", VoiceEvent.BossIntro, "Mais um invasor entre você e o botão."),
            ("voz_chefe_b", VoiceEvent.BossIntro, "Este é grande. Você consegue."),
            ("voz_vitoria_a", VoiceEvent.BossDefeated, "Muito bem. Não olhe para trás."),
            ("voz_porta", VoiceEvent.Objective, "A porta à frente está aberta. Vá até ela."),
            ("voz_vitoria_b", VoiceEvent.BossDefeated, "Um a menos. Siga em frente."),
        };

        /// <summary>Cria (sem sobrescrever) memórias, catálogos e falas.</summary>
        public static (MemoryCatalog memories, VoiceCatalog voice) EnsureStory()
        {
            foreach (var dir in new[] { DataDir, VoiceDir, ArtDir }) EnsureFolder(dir);

            var list = new List<MemoryData>();
            var first = AssetDatabase.LoadAssetAtPath<MemoryData>(DataDir + "/Memoria01.asset");
            if (first == null)
            {
                Debug.LogError("[Etapa3_4] Memoria01 não existe: rode Etapa2.CreateScene antes.");
            }
            else
            {
                if (!first.narrationIsPlaceholder)
                {
                    first.narrationIsPlaceholder = true; // texto da etapa 2, escrito como teste, não pelo dono
                    EditorUtility.SetDirty(first);
                }
                list.Add(first);
            }
            foreach (var (number, title, lines) in Memories)
            {
                string name = "Memoria" + number.ToString("00");
                var memory = LoadOrCreate<MemoryData>(DataDir, name, m =>
                {
                    m.number = number;
                    m.title = title;
                    m.narration = lines;
                    m.narrationIsPlaceholder = true;
                    m.illustrationIsPlaceholder = true;
                });
                if (memory.illustration == null)
                {
                    memory.illustration = CreateIllustration(number);
                    EditorUtility.SetDirty(memory);
                }
                list.Add(memory);
            }
            list.AddRange(Etapa4_2.EnsureMemories()); // 8 a 22 (fatia 4.2)
            var catalog = LoadOrCreate<MemoryCatalog>(DataDir, "CatalogoMemorias", null);
            catalog.memories = list.ToArray();
            EditorUtility.SetDirty(catalog);

            var lineAssets = new List<VoiceLineData>();
            foreach (var (id, ev, text) in Voices)
                lineAssets.Add(LoadOrCreate<VoiceLineData>(VoiceDir, id, v =>
                {
                    v.id = id;
                    v.voiceEvent = ev;
                    v.text = text;
                    v.textIsPlaceholder = id != "voz_inicio"; // a do começo foi aprovada pelo dono em 2026-12-23 (D-TEXTO-1)
                    if (id == "voz_inicio") v.seconds = 7f; // frase mais longa: tempo de ler
                }));
            var voice = LoadOrCreate<VoiceCatalog>(DataDir, "VozSetor1", null);
            voice.lines = lineAssets.ToArray();
            EditorUtility.SetDirty(voice);
            AssetDatabase.SaveAssets();
            return (catalog, voice);
        }

        /// <summary>Liga memórias e Voz à sala do setor (chamada por <see cref="Etapa3.CreateScene"/>).</summary>
        public static void Wire(GameObject sala, RoomDirector director, CycleEndScreen endScreen)
        {
            var memories = EnsureStory().memories;
            var overlay = Object.FindAnyObjectByType<MemoryOverlay>();
            if (overlay == null)
            {
                Debug.LogError("[Etapa3_4] MemoryOverlay não encontrado na cena.");
                return;
            }
            Etapa3.Set(overlay, ("catalog", memories), ("director", director));
            Etapa3.Set(endScreen, ("memory", overlay));
            Etapa3.Set(sala.AddComponent<VoiceBanner>(), ("director", director), ("memory", overlay));
        }

        // ================================================================== Ilustração provisória

        /// <summary>Quadro quente genérico (degradê, vinheta e manchas), diferente a cada número. Só marca o lugar da arte final.</summary>
        internal static Sprite CreateIllustration(int number, Color? dark = null, Color? light = null, float hue = 0.05f)
        {
            Color darkEnd = dark ?? new Color(0.40f, 0.20f, 0.12f), lightEnd = light ?? new Color(0.85f, 0.58f, 0.36f);
            string path = ArtDir + "/Memoria" + number.ToString("00") + "_placeholder.png";
            const int W = 640, H = 360;
            var px = new Color[W * H];
            var rng = new System.Random(number * 7919);
            var blobs = new (Vector2 c, float r, Color col)[4];
            for (int i = 0; i < blobs.Length; i++)
                blobs[i] = (new Vector2(rng.Next(W / 5, W * 4 / 5), rng.Next(H / 5, H * 4 / 5)), rng.Next(60, 150),
                    Color.HSVToRGB(hue + 0.04f * (float)rng.NextDouble(), 0.45f, 0.95f));
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                Color c = Color.Lerp(darkEnd, lightEnd, v * 0.7f + 0.15f);
                foreach (var b in blobs)
                {
                    float d = (new Vector2(x, y) - b.c).sqrMagnitude / (2f * b.r * b.r);
                    c = Color.Lerp(c, b.col, Mathf.Exp(-d) * 0.5f);
                }
                float vig = Mathf.Clamp01(1.25f - ((u - 0.5f) * (u - 0.5f) * 1.6f + (v - 0.5f) * (v - 0.5f) * 2.2f) * 2.4f);
                c = Color.Lerp(new Color(0.12f, 0.05f, 0.02f), c, vig);
                c.a = 1f;
                px[y * W + x] = c;
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels(px);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ================================================================== Fumaça

        /// <summary>
        /// Roda em batch (sem -quit). Quatro tentativas com o jogador automático: (1) morre na sala 1; (2) morre na sala 2;
        /// (3) morre na sala 1 de novo; (4) atravessa o setor e vence o chefão. Confere a fala da Voz de cada começo,
        /// que só a tentativa 2 (a que foi mais longe) libera memória, que morrer sem avançar só rende fala, que as
        /// memórias 4 (metade) e 7 (chefão) entram e que, no fim, as pendentes abrem antes da tela de fim do setor.
        /// </summary>
        public static void SmokeTest()
        {
            const float Timeout = 240f;
            int[] stopAt = { 1, 2, 1, -1 }; // -1 = setor inteiro
            float start = -1f, roomStart = 0f, endWait = 0f;
            bool done = false, killedPlayer = false, doorTaken = false, bossChecked = false, midChecked = false, finalPhase = false;
            RoomDirector seen = null;
            string firstDeathVoice = null, missing = "", dbg = "";
            int lastOverlayNumber = 0;
            var observed = new List<int>();

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa3_4", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado (tentativas feitas: " + StoryState.Progress.Data.attempts + "; sala " + RunState.Index + "; " + missing + "; dbg=" + dbg + ")");
                    Finish(errors);
                    return;
                }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                var banner = Object.FindAnyObjectByType<VoiceBanner>();
                var end = Object.FindAnyObjectByType<CycleEndScreen>();
                if (director == null || player == null || memory == null || banner == null || end == null)
                {
                    missing = "director=" + (director != null) + " player=" + (player != null) + " memory=" + (memory != null)
                              + " banner=" + (banner != null) + " end=" + (end != null);
                    return;
                }
                var story = StoryState.Progress;
                int attempts = story.Data.attempts;
                bool fresh = director != seen;

                if (fresh)
                {
                    seen = director;
                    roomStart = now;
                    killedPlayer = doorTaken = bossChecked = midChecked = false;
                    CheckArrival(errors, story, memory, banner, attempts, ref firstDeathVoice);
                }
                float inRoom = now - roomStart;
                dbg = "inRoom=" + inRoom + " killed=" + killedPlayer + " dead=" + player.IsDead + " memShow=" + memory.IsShowing
                      + " ts=" + Time.timeScale + " fin=" + finalPhase;

                if (memory.CurrentNumber != 0 && memory.CurrentNumber != lastOverlayNumber)
                {
                    lastOverlayNumber = memory.CurrentNumber;
                    observed.Add(lastOverlayNumber);
                }
                if (memory.IsShowing)
                {
                    memory.Skip();
                    return;
                }
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing) { upgrades.Choose(0); return; }
                if (!player.IsDead && player.Combatant.Health.Current < player.Combatant.Health.Max)
                    player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);

                int index = RunState.Index;
                int length = RunState.HasRun ? RunState.Sequence.Length : 0;
                bool full = attempts >= stopAt.Length - 1;

                // Marcos do setor: a memória 4 só entra na metade; a 7, só com o chefão vencido.
                if (!midChecked && RunState.Sector == 1 && inRoom > 0.3f && index > 0 && !player.IsDead)
                {
                    midChecked = true;
                    bool expect = index >= StoryProgress.MidpointRoom(length);
                    if (story.IsUnlocked(StoryProgress.MidpointMemory) != expect)
                        errors.Add("Memória 4 " + (expect ? "não liberou" : "liberou cedo") + " na sala " + index + " de " + length);
                    if (RunState.IsBossRoom && story.IsUnlocked(StoryProgress.BossMemory)) errors.Add("Memória 7 liberou antes do chefão");
                    if (RunState.IsBossRoom && banner.LastEvent != VoiceEvent.BossIntro) errors.Add("Sem fala de aviso na sala do chefão");
                }

                if (finalPhase)
                {
                    // A entrada do setor 2 mostra a fila de memórias antes de soltar o jogo.
                    if (RunState.Sector == 2 && inRoom > 0.5f && story.Pending().Count == 0)
                    {
                        CheckSectorEnd(errors, story, observed);
                        Finish(errors);
                    }
                    else if (now - endWait > 20f)
                    {
                        errors.Add("A porta do chefão não levou ao setor 2 com as memórias vistas");
                        Finish(errors);
                    }
                    return;
                }

                if (player.IsDead || inRoom < 0.6f) return;

                if (!full && index == stopAt[attempts])
                {
                    if (killedPlayer || inRoom < 1.2f) return;
                    killedPlayer = true;
                    player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                    if (!player.IsDead) errors.Add("O jogador não morreu");
                    return;
                }

                if (index > 0 && !doorTaken) KillAll();
                bool canLeave = index == 0 || (director.Status == RoomDirector.Outcome.Cleared && inRoom > 1.2f);
                if (!canLeave || doorTaken) return;
                if (RunState.IsBossRoom && !bossChecked)
                {
                    bossChecked = true;
                    if (!story.IsUnlocked(StoryProgress.BossMemory)) errors.Add("Memória 7 não liberou com o chefão vencido");
                    if (banner.LastEvent != VoiceEvent.BossDefeated) errors.Add("Sem fala de vitória sobre o chefão");
                }
                doorTaken = true;
                Teleport(player, director.Exit.PassPoint);
                if (RunState.IsBossRoom && RunState.IsLastRoom)
                {
                    finalPhase = true;
                    endWait = now;
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                var data = StoryState.Progress.Data;
                Debug.Log("[Etapa3_4] Tentativas: " + data.attempts + "; melhor sala: " + data.bestDepth
                          + "; liberadas: " + string.Join(",", data.unlockedMemories) + "; vistas: " + string.Join(",", data.seenMemories)
                          + "; memórias na tela do fim: " + string.Join(",", observed));
                Debug.Log("[Etapa3_4] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_4] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        /// <summary>Confere o que a cápsula de cada tentativa deve ter mostrado (a fala e a memória).</summary>
        static void CheckArrival(List<string> errors, StoryProgress story, MemoryOverlay memory, VoiceBanner banner, int attempts,
            ref string firstDeathVoice)
        {
            if (!RunState.IsCapsule) return;
            switch (attempts)
            {
                case 0:
                    if (banner.LastEvent != VoiceEvent.FirstStart) errors.Add("Sem a fala de começo na primeira entrada");
                    if (memory.ShowCount != 0) errors.Add("Memória aberta antes de qualquer reimpressão");
                    break;
                case 1:
                    if (!story.IsUnlocked(1) || story.IsUnlocked(2) || story.Data.bestDepth != 1) errors.Add("Progresso errado depois da tentativa 1");
                    if (memory.CurrentNumber != 1) errors.Add("A memória 1 não abriu na primeira reimpressão (" + memory.CurrentNumber + ")");
                    if (banner.LastEvent != VoiceEvent.DeathNoAdvance) errors.Add("Sem fala de morte na tentativa 1");
                    firstDeathVoice = banner.Current != null ? banner.Current.id : null;
                    break;
                case 2:
                    if (!story.IsUnlocked(2) || story.Data.bestDepth != 2) errors.Add("A tentativa 2 foi mais longe e não liberou a memória 2");
                    if (memory.CurrentNumber != 2) errors.Add("A memória 2 não abriu na reimpressão (" + memory.CurrentNumber + ")");
                    if (banner.LastEvent != VoiceEvent.DeathAdvance) errors.Add("Sem fala de avanço na tentativa 2");
                    break;
                case 3:
                    if (story.IsUnlocked(3)) errors.Add("Morrer sem avançar liberou memória");
                    if (story.Pending().Count != 0) errors.Add("Memória pendente depois de morrer sem avançar");
                    if (memory.ShowCount != 0 || memory.IsShowing) errors.Add("Memória aberta depois de morrer sem avançar");
                    if (banner.LastEvent != VoiceEvent.DeathNoAdvance) errors.Add("Morrer sem avançar não rendeu fala");
                    if (banner.Current == null || banner.Current.id == firstDeathVoice) errors.Add("A fala de morte não variou");
                    break;
            }
        }

        static void CheckSectorEnd(List<string> errors, StoryProgress story, List<int> observed)
        {
            // A tentativa 4 foi mais longe que todas: libera a 3; a 4 (metade), a 7 (chefão) e a 8 (porta do setor 2, fatia 4.2) completam a fila.
            var expected = new[] { 3, 4, 7, 8 };
            foreach (int number in expected)
                if (!story.IsSeen(number)) errors.Add("Memória " + number + " não foi vista na entrada do setor 2");
            var tail = observed.GetRange(Mathf.Max(0, observed.Count - 4), Mathf.Min(4, observed.Count));
            if (string.Join(",", tail) != "3,4,7,8") errors.Add("Ordem das memórias do fim: " + string.Join(",", tail));
            if (Time.timeScale != 1f) errors.Add("O jogo ficou parado depois das memórias");
        }

        internal static void KillAll()
        {
            Object.FindAnyObjectByType<RoomWaves>()?.SkipRemaining(); // 3.7b: limpar de uma vez, sem esperar as ondas
            foreach (var enemy in Object.FindObjectsByType<EnemyBrain>())
                if (enemy.gameObject.activeInHierarchy && !enemy.Combatant.IsDead)
                    enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, enemy.transform.forward, 0f)); // por trás: o Escudeiro (4.4) barra golpes de frente
        }

        internal static void Teleport(PlayerController player, Vector3 point)
        {
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = new Vector3(point.x, point.y + 0.05f, point.z);
            body.enabled = true;
        }

        // ================================================================== Utilidades

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        internal static T LoadOrCreate<T>(string dir, string name, System.Action<T> init) where T : ScriptableObject
        {
            string path = dir + "/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset; // nunca apaga o que o dono já ajustou
            asset = ScriptableObject.CreateInstance<T>();
            init?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
