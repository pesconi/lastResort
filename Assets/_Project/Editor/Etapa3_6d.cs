using System.IO;
using LastResort.Diagnostics;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Room;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Etapa 3.6d: sequência de várias salas (trocas de cena, mortes de inimigos, áudio ligado) pelo piloto
    /// automático, sem erros e sem inimigo fora da NavMesh. Sem -quit.
    /// </summary>
    public static class Etapa3_6d
    {
        [MenuItem("LastResort/Etapa 3.6d - Fumaça (várias salas)")]
        public static void SmokeTest()
        {
            const int RoomsWanted = 6;
            const float Timeout = 240f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + System.Guid.NewGuid().ToString("N"));
            float start = -1f;
            bool attached = false, done = false;
            AutoPlay bot = null;
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type == LogType.Warning && msg.Contains("fora da NavMesh") || msg.Contains("FORA DA NAVMESH"))
                    Debug.LogError("[Etapa3_6d] " + msg);
            };

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa3_6d", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (!attached && frame >= 3 && Object.FindAnyObjectByType<MainMenu>() != null)
                {
                    Persistence.FolderOverride = folder;
                    AudioService.Silent = false; // exercita as fontes de verdade; a saída continua em volume 0 no batch
                    bot = AutoPlay.Attach(4f);
                    attached = true;
                }
                if (bot != null && bot.RoomsCleared >= RoomsWanted && bot.SceneLoads >= RoomsWanted)
                {
                    Debug.Log("[Etapa3_6d] salas limpas " + bot.RoomsCleared + ", cargas " + bot.SceneLoads);
                    Time.timeScale = 1f;
                    done = true;
                    Finish(errors);
                }
                else if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado (salas " + (bot != null ? bot.RoomsCleared : -1) + ")");
                    Time.timeScale = 1f;
                    done = true;
                    Finish(errors);
                }
            }, errors => { });
        }

        static void Finish(System.Collections.Generic.List<string> errors)
        {
            Debug.Log("[Etapa3_6d] Erros: " + errors.Count);
            foreach (var e in errors) Debug.Log("[Etapa3_6d] " + e);
            EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
        }
    }
}
