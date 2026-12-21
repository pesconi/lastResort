using System.Collections.Generic;
using System.IO;
using LastResort.Core;
using LastResort.Diagnostics;
using LastResort.Room;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 4.10: o ciclo inteiro de ponta a ponta com o piloto automático (<see cref="AutoPlay"/>), do menu aos créditos e de volta ao
    /// menu. <see cref="SmokeTest"/> usa o piloto rápido (golpe forte em quem aparecer: prova que o ciclo se completa); <see cref="Medir"/>
    /// usa o piloto que luta de verdade e imprime o resumo da medição (tempo por setor e por sala). Nenhum dos dois mede dificuldade.
    /// Tudo vai para uma pasta temporária: o progresso e a medição reais nunca são tocados. Sempre sem som.
    /// </summary>
    public static class Etapa4_10
    {
        /// <summary>Tempo de jogo acelerado do piloto (em batch os quadros são curtos; o tempo de jogo medido é o da simulação).</summary>
        const float Scale = 4f;

        /// <summary>
        /// Salas por sorteio (contando a cápsula e o chefão) depois da medição da 4.10: o piloto que luta venceu o setor 1 em 3 min e o 3 em 1 min 30 s
        /// (meta 8 a 12 min), então esses dois sorteiam mais salas (o pool de cada um tem 12, sem repetir). O setor 2 (6 min) fica em 8 a 10. Ver docs/decisoes.md.
        /// </summary>
        public const int Sector1MinRooms = 10, Sector1MaxRooms = 12, Sector3MinRooms = 11, Sector3MaxRooms = 12;

        public static void SmokeTest() => Run("Etapa4_10", fight: false, timeout: 900f);

        /// <summary>Mede a estrutura do ciclo com o piloto que luta: <c>-executeMethod LastResort.EditorTools.Etapa4_10.Medir</c> (sem <c>-quit</c>).</summary>
        public static void Medir() => Run("Etapa4_10m", fight: true, timeout: 3000f);

        internal static void Run(string tag, bool fight, float timeout, System.Action eachFrame = null, System.Action atEnd = null)
        {
            AudioListener.volume = 0f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-ciclo-" + System.Guid.NewGuid().ToString("N"));
            Persistence.FolderOverride = folder;
            float start = -1f;
            AutoPlay pilot = null;
            bool done = false;
            var sectors = new SortedSet<int>();
            var warnings = new SortedSet<string>();
            int rooms = 0, lastIndex = -1, lastSector = -1;
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type == LogType.Warning) warnings.Add(msg.Length > 160 ? msg.Substring(0, 160) : msg);
            };

            SmokeRunner.Run(Etapa3_5.MenuScenePath, tag, int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                eachFrame?.Invoke();
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (pilot == null)
                {
                    if (frame < 3) return;
                    pilot = AutoPlay.Attach(Scale, fight, true);
                    return;
                }
                if (RunState.HasRun)
                {
                    sectors.Add(RunState.Sector);
                    if (RunState.Sector != lastSector || RunState.Index != lastIndex) { lastSector = RunState.Sector; lastIndex = RunState.Index; rooms++; }
                }
                if (now - start > timeout)
                {
                    errors.Add("Tempo esgotado: setor " + RunState.Sector + " sala " + RunState.Index);
                    Finish(errors);
                    return;
                }
                if (!pilot.CycleDone) return;
                if (sectors.Count != 3) errors.Add("O ciclo não passou pelos 3 setores: " + string.Join(",", sectors));
                var saved = ProgressStore.Load(Persistence.ProgressPath, out var status);
                if (status != LoadStatus.Loaded || !saved.firstCycleCompleted) errors.Add("Save sem 'primeiro ciclo concluído' (" + status + ")");
                var summary = AttemptSummary.FromFiles(new[] { Persistence.ReportPath });
                if (summary.CycleWins != 1) errors.Add("A medição não registrou 1 ciclo completo: " + summary.CycleWins);
                Debug.Log("[" + tag + "] Resumo da medição:\n" + summary.Format());
                Finish(errors);
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                atEnd?.Invoke();
                foreach (var w in warnings)
                {
                    Debug.Log("[" + tag + "] aviso no log: " + w);
                    if (w.Contains("FORA DA NAVMESH") || w.Contains("emperrado")) errors.Add("Aviso de jogo: " + w);
                }
                Debug.Log("[" + tag + "] Setores vistos: " + string.Join(",", sectors) + "; salas: " + rooms + "; ajudas do piloto: " + (pilot != null ? pilot.Assists : -1) + "; cargas de cena: " + (pilot != null ? pilot.SceneLoads : -1));
                Debug.Log("[" + tag + "] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[" + tag + "] " + e);
                if (fight)
                {
                    // Guarda o relatório da medição fora da pasta temporária (só da rodada do piloto).
                    try { File.Copy(Persistence.ReportPath, @"C:\Projects\lastResort-builds\val\medicao-piloto-4-10.jsonl", true); } catch (System.Exception) { /* sem relatório */ }
                }
                AutoPlay.Detach();
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
