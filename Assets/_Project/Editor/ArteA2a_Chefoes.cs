using System.Collections.Generic;
using System.IO;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    public static partial class ArteA2a
    {
        /// <summary>
        /// Mede os três chefões, nas três fases, com o jogador (que não morre nem bate) andando pelos quatro cantos: avisos, projéteis e
        /// reforços que nascem fora do quadro. A vida do chefão fica presa na fase pelo tempo da medida.
        /// <c>-executeMethod LastResort.EditorTools.ArteA2a.MedirChefoes</c> (sem <c>-quit</c>).
        /// </summary>
        public static void MedirChefoes()
        {
            const float PhaseSeconds = 45f, Scale = 4f, Timeout = 540f, CornerSeconds = 3.5f, Corner = 8.3f, StuckSeconds = 1.5f;
            var bosses = new[] { TestStartMode.Boss1, TestStartMode.Boss2, TestStartMode.Boss3 };
            string[] args = System.Environment.GetCommandLineArgs();
            int only = System.Array.IndexOf(args, "-lr-chefao"); // "-lr-chefao 2" mede só o segundo
            int index = only >= 0 ? int.Parse(args[only + 1]) - 1 : 0, last = only >= 0 ? index : bosses.Length - 1;
            var corners = new[] { new Vector3(Corner, 0f, Corner), new Vector3(Corner, 0f, -Corner), new Vector3(-Corner, 0f, -Corner), new Vector3(-Corner, 0f, Corner) };
            // "-lr-fotos PASTA": guarda até 4 fotos de momentos com seta na borda (precisa de placa de vídeo).
            int folderArg = System.Array.IndexOf(args, "-lr-fotos");
            string photos = folderArg >= 0 ? args[folderArg + 1] : null;
            int taken = 0;
            float lastPhoto = -10f;
            if (photos != null)
            {
                Directory.CreateDirectory(photos);
                ShaderUtil.allowAsyncCompilation = false;
                new Etapa4_3a.GameViewSizes().Select(new Vector2Int(1920, 1080));
            }
            AudioListener.volume = 0f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-quadro-" + System.Guid.NewGuid().ToString("N"));
            Persistence.FolderOverride = folder;
            var probe = new FrameProbe();
            int stage = 0, marked = 0;
            float start = -1f, phaseStart = -1f, changed = 0f, stillSince = 0f;
            int stuck = 0, shown = 0;
            LastResort.Feedback.EdgeMarks marks = null;
            bool pending = true, done = false;

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "ArteA2a", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = changed = now;
                if (now - start > Timeout) { errors.Add("Tempo esgotado no chefão " + (index + 1) + " fase " + (stage + 1)); Finish(errors); return; }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                if (pending)
                {
                    if (menu == null || frame < 3 || now - changed < 0.3f) return;
                    TestStart.Activate(bosses[index], folder);
                    menu.StartTestIfPending();
                    pending = false;
                    return;
                }
                var player = Object.FindAnyObjectByType<PlayerController>();
                if (menu != null || player == null) return;
                var memory = Object.FindAnyObjectByType<MemoryOverlay>();
                if (memory != null && memory.IsShowing) { memory.Skip(); return; }
                var boss = BossBrain.Current;
                if (boss == null) return;
                if (Time.timeScale > 0f) Time.timeScale = Scale;
                Camera.main.aspect = 16f / 9f;
                player.Combatant.GodMode = true;
                if (phaseStart < 0f) phaseStart = Time.time;

                float ceiling = stage == 0 ? 1f : boss.Threshold(stage - 1) - 0.02f;
                boss.Combatant.Health.SetCurrent(Mathf.RoundToInt(boss.Combatant.Health.Max * ceiling));
                probe.label = "chefao " + (index + 1) + " fase " + (boss.Phase + 1) + "  ";
                probe.Tick();
                if (marks == null) marks = Object.FindAnyObjectByType<LastResort.Feedback.EdgeMarks>();
                if (marks != null && marks.Shown > shown) marked += marks.Shown - shown;
                shown = marks != null ? marks.Shown : 0;
                if (photos != null && shown > 0 && taken < 4 && now - lastPhoto > 2f)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(photos, "seta-" + ++taken + ".png"));
                    lastPhoto = now;
                }
                Vector3 to = corners[(int)((Time.time - phaseStart) / CornerSeconds) % corners.Length] - player.transform.position;
                to.y = 0f;
                Vector3 forward = CombatMath.Flatten(Camera.main.transform.forward);
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                if (to.magnitude < 0.4f) to = Vector3.zero;
                to = Vector3.ClampMagnitude(to, 1f);
                player.GetComponent<PlayerInputReader>().Script(new Vector2(Vector3.Dot(to, right), Vector3.Dot(to, forward)), Vector2.zero);

                // Empurrado para cima da base da parede, o jogador sai da área andável e os inimigos param: solta e conta, para a fase não ficar vazia.
                if (UnityEngine.AI.NavMesh.SamplePosition(player.transform.position, out _, 0.25f, UnityEngine.AI.NavMesh.AllAreas)) stillSince = Time.time;
                else if (Time.time - stillSince > StuckSeconds)
                {
                    stuck++;
                    Debug.Log("[ArteA2a] jogador fora da área andável em " + player.transform.position.ToString("F2") + ", " + probe.label);
                    var body = player.GetComponent<CharacterController>();
                    body.enabled = false;
                    player.transform.position = new Vector3(0f, 0.05f, 0f);
                    body.enabled = true;
                    stillSince = Time.time;
                }

                if (Time.time - phaseStart < PhaseSeconds) return;
                if (boss.Phase != stage) errors.Add("Chefão " + (index + 1) + ": esperava a fase " + (stage + 1) + ", estava na " + (boss.Phase + 1));
                phaseStart = -1f;
                if (++stage < 3) return;
                stage = 0;
                if (++index > last) { Finish(errors); return; }
                Time.timeScale = 1f;
                pending = true;
                changed = now;
                SceneManager.LoadScene("Menu");
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                probe.Report();
                Debug.Log("[ArteA2a] setas acesas na borda: " + marked);
                Debug.Log("[ArteA2a] vezes em que o jogador ficou fora da área andável: " + stuck);
                Debug.Log("[ArteA2a] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[ArteA2a] " + e);
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
