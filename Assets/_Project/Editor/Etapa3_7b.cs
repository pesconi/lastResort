using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.7b (duração e pressão): salas de combate em 2 a 3 ondas pelos pontos de inimigo que já existem, +1 inimigo
    /// nas salas mais vazias, e o resumo da medição (tempo por setor e por sala, morte por sala, causa da morte, melhoria
    /// escolhida). Motivo e meta: o primeiro teste externo venceu o setor em 166,6 s (cerca de 18 s por sala); a meta é
    /// cerca de 60 s por sala e 8 a 12 min por setor. Números em <c>Dados/AjustesOndasSala</c>.
    /// </summary>
    public static class Etapa3_7b
    {
        const string DataDir = "Assets/_Project/Dados";
        const string TuningPath = DataDir + "/AjustesOndasSala.asset";

        public static RoomWaveTuning EnsureAssets()
        {
            var tuning = AssetDatabase.LoadAssetAtPath<RoomWaveTuning>(TuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<RoomWaveTuning>();
                AssetDatabase.CreateAsset(tuning, TuningPath);
                AssetDatabase.SaveAssets();
            }
            return tuning;
        }

        /// <summary>Liga as ondas das salas na cena do setor. Chamado por <see cref="Etapa3.CreateScene"/>.</summary>
        public static void Wire(GameObject sala, RoomDirector director, PlayerController player)
        {
            var loader = sala.GetComponent<RoomLoader>();
            var waves = sala.AddComponent<RoomWaves>();
            Etapa3.Set(waves, ("tuning", EnsureAssets()), ("loader", loader), ("director", director), ("player", player));
            Etapa3.Set(director, ("waves", waves));
        }

        // ================================================================== Resumo da medição

        const string SummaryArg = "-lr-jsonl";

        [MenuItem("LastResort/Resumo da medição (tentativas.jsonl local)")]
        public static void SummaryFromLocal()
        {
            Print(new[] { Path.Combine(Application.persistentDataPath, "medicao", "tentativas.jsonl") });
        }

        /// <summary>
        /// Em batch: <c>-executeMethod LastResort.EditorTools.Etapa3_7b.Summary -lr-jsonl "a.jsonl;b.jsonl"</c>.
        /// Sem o argumento usa o relatório local. Grava <c>resumo-medicao.txt</c> ao lado do primeiro arquivo.
        /// </summary>
        public static void Summary()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, SummaryArg);
            var paths = i >= 0 && i + 1 < args.Length
                ? args[i + 1].Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()).ToArray()
                : new[] { Path.Combine(Application.persistentDataPath, "medicao", "tentativas.jsonl") };
            Print(paths);
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static void Print(string[] paths)
        {
            var summary = AttemptSummary.FromFiles(paths);
            string text = summary.Format();
            Debug.Log("[Resumo] Arquivos: " + string.Join("; ", paths) + "\n" + text);
            try { File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(paths[0])) ?? ".", "resumo-medicao.txt"), text); }
            catch (System.Exception) { /* só no console */ }
        }

        // ================================================================== Fumaça

        /// <summary>Sala de combate com ondas: a porta só abre depois da última, cada onda traz o número planejado, e a melhoria fica no relatório.</summary>
        public static void SmokeTest()
        {
            const float Timeout = 120f;
            float start = -1f, roomStart = 0f;
            RoomDirector seen = null, capsuleDirector = null;
            bool done = false, capsuleDone = false, combatChecked = false;
            var counts = new List<int>();
            int lastWave = 0;

            SmokeRunner.Run(Etapa3.ScenePath, "Etapa3_7b", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado (sala " + RunState.Index + ")"); Finish(errors); return; }

                var director = Object.FindAnyObjectByType<RoomDirector>();
                var player = Object.FindAnyObjectByType<PlayerController>();
                var waves = Object.FindAnyObjectByType<RoomWaves>();
                if (director == null || player == null) return;
                var upgrades = Object.FindAnyObjectByType<UpgradeScreen>();
                bool fresh = director != seen;
                if (fresh) { seen = director; roomStart = now; }
                float inRoom = now - roomStart;
                if (!player.IsDead && player.Combatant.Health.Current < player.Combatant.Health.Max)
                    player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);
                if (inRoom < 0.8f) return;

                if (waves == null) { errors.Add("Sem RoomWaves na cena"); Finish(errors); return; }

                if (RunState.Index == 0)
                {
                    if (capsuleDone) return;
                    capsuleDone = true;
                    capsuleDirector = director;
                    if (waves.TotalWaves != 0) errors.Add("A cápsula tem ondas: " + waves.TotalWaves);
                    if (!director.Exit.IsOpen) errors.Add("Porta da cápsula fechada");
                    Etapa3_4.Teleport(player, director.Exit.PassPoint);
                    return;
                }

                if (director == capsuleDirector) return; // a cena da sala seguinte ainda está carregando

                if (RunState.IsBossRoom) { errors.Add("Chegou ao chefão sem testar a sala de combate"); Finish(errors); return; }

                if (!combatChecked)
                {
                    if (waves.TotalWaves < 2 || waves.TotalWaves > 3) { errors.Add("Sala com " + waves.TotalWaves + " ondas (esperadas 2 a 3)"); Finish(errors); return; }
                    var baseTotal = RoomBase(waves);
                    combatChecked = true;
                    Debug.Log("[Etapa3_7b] Sala " + RunState.Index + " (" + director.name + "): " + waves.TotalWaves + " ondas, base " + baseTotal);
                }

                // Mata só quem está vivo, onda por onda (sem pular nenhuma), conferindo a porta e o tamanho de cada onda.
                var alive = Object.FindObjectsByType<EnemyBrain>().Where(e => e.gameObject.activeInHierarchy && !e.Combatant.IsDead).ToList();
                if (director.Status == RoomDirector.Outcome.Fighting)
                {
                    if (director.Exit.IsOpen) { errors.Add("Porta aberta no meio das ondas (onda " + waves.CurrentWave + " de " + waves.TotalWaves + ")"); Finish(errors); return; }
                    if (alive.Count > 0 && waves.CurrentWave != lastWave)
                    {
                        lastWave = waves.CurrentWave;
                        int expected = waves.Plan[lastWave - 1].Total;
                        counts.Add(alive.Count);
                        if (alive.Count != expected) errors.Add("Onda " + lastWave + " com " + alive.Count + " inimigos; planejados " + expected);
                        foreach (var enemy in alive)
                            enemy.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, Vector3.forward, 0f));
                    }
                    return;
                }

                if (director.Status == RoomDirector.Outcome.Cleared)
                {
                    if (counts.Count != waves.TotalWaves) errors.Add("Sala limpa depois de " + counts.Count + " ondas; planejadas " + waves.TotalWaves);
                    if (!director.Exit.IsOpen) errors.Add("A porta não abriu depois da última onda");
                    if (upgrades == null || !upgrades.IsShowing) { errors.Add("A tela de melhorias não abriu"); Finish(errors); return; }
                    upgrades.Choose(0);
                    var report = AttemptLog.Current;
                    var room = report != null && report.rooms.Count > 0 ? report.rooms[report.rooms.Count - 1] : null;
                    if (room == null) errors.Add("Sem relatório da tentativa em curso");
                    else
                    {
                        if (string.IsNullOrEmpty(room.upgrade)) errors.Add("A melhoria escolhida não entrou no relatório");
                        if (room.waves != waves.TotalWaves) errors.Add("Relatório com " + room.waves + " ondas; sala teve " + waves.TotalWaves);
                    }
                    Debug.Log("[Etapa3_7b] Ondas " + string.Join("+", counts) + ", melhoria '" + (room != null ? room.upgrade : "?") + "'");
                    Finish(errors);
                }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_7b] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_7b] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        static string RoomBase(RoomWaves waves) => waves.Plan[0].chasers + "c " + waves.Plan[0].shooters + "s " + waves.Plan[0].rams + "r (onda 1)";
    }
}
