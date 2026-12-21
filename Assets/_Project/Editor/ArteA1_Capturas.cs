using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// <summary>Capturas da prova de arte (com placa, sem <c>-quit</c>) em <c>C:\Projects\lastResort-builds\capturas-arte-a1</c>.</summary>
    public static partial class ArteA1
    {
        const string CaptureDir = @"C:\Projects\lastResort-builds\capturas-arte-a1";

        /// <summary>Roda um roteiro em Play pelo menu, no atalho <c>arte</c>, com pasta temporária. Cada <c>yield</c> devolve quantos segundos esperar.</summary>
        static void RunScript(string tag, float limit, Func<List<string>, IEnumerator<float>> script)
        {
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-arte-" + Guid.NewGuid().ToString("N"));
            IEnumerator<float> steps = null;
            float start = -1f, resumeAt = 0f;
            bool done = false;
            SmokeRunner.Run(Etapa3_5.MenuScenePath, tag, int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > limit) { errors.Add("Tempo esgotado"); Finish(errors); return; }
                if (steps == null)
                {
                    var menu = Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3) return;
                    Directory.CreateDirectory(folder);
                    TestStart.Activate(TestStartMode.Art, folder);
                    menu.StartTestIfPending();
                    steps = script(errors);
                    resumeAt = now + 2f;
                    return;
                }
                if (now < resumeAt) return;
                try
                {
                    if (!steps.MoveNext()) { Finish(errors); return; }
                    resumeAt = now + steps.Current;
                }
                catch (Exception e) { errors.Add("Exceção: " + e); Finish(errors); }
            }, null);

            void Finish(List<string> errors)
            {
                done = true;
                Time.timeScale = 1f;
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                Debug.Log("[" + tag + "] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[" + tag + "] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }

        static PlayerController Player => Object.FindAnyObjectByType<PlayerController>();
        static CivilianEnemy[] Civilians => Object.FindObjectsByType<CivilianEnemy>().Where(c => !c.Combatant.IsDead).ToArray();

        /// <summary>Vai à sala seguinte da tentativa, como a porta faria.</summary>
        static void NextRoom()
        {
            RunState.Advance(-1);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void Capturas()
        {
            ShaderUtil.allowAsyncCompilation = false; // antes de entrar em Play, para a primeira sala já sair certa
            RunScript("ArteA1", 300f, CaptureScript);
        }

        static IEnumerator<float> CaptureScript(List<string> errors)
        {
            Directory.CreateDirectory(CaptureDir);
            ShaderUtil.allowAsyncCompilation = false; // sem isto o Editor desenha ciano enquanto compila
            var views = new Etapa4_3a.GameViewSizes();
            views.Select(new Vector2Int(1920, 1080));
            File.WriteAllText(Path.Combine(CaptureDir, "corpos.txt"), "");
            void Shot(string name)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(CaptureDir, name + ".png"));
                // Onde está cada corpo na tela, para medir o chão colado a ele.
                var cam = Camera.main;
                foreach (var look in PersonLook.All.Where(l => l.HasShadow))
                {
                    Vector3 feet = cam.WorldToViewportPoint(look.transform.position), head = cam.WorldToViewportPoint(look.transform.position + Vector3.up * 1.8f);
                    File.AppendAllText(Path.Combine(CaptureDir, "corpos.txt"), FormattableString.Invariant($"{name} {feet.x:F4} {feet.y:F4} {head.x:F4} {head.y:F4}\n"));
                }
            }

            // O primeiro uso de cada variação do shader ainda pode estar compilando: até lá o Editor desenha ciano (no .exe isso não existe).
            yield return 1f;
            foreach (bool on in new[] { false, true })
            {
                ArtProof.Set(on, false);
                yield return 1.7f;
                float patience = Time.unscaledTime + 60f;
                while (ShaderUtil.anythingCompiling && Time.unscaledTime < patience) yield return 0.2f;
                yield return 0.5f;
            }
            Shot("01-vitrine-sombra-longe"); yield return 0.3f;
            ArtProof.Set(false, false); yield return 0.75f;
            Shot("02-vitrine-troca"); yield return 1.2f;
            Shot("03-vitrine-pessoa-longe"); yield return 0.3f;
            ArtProof.Set(false, true); yield return 1f;
            Shot("04-vitrine-pessoa-perto"); yield return 0.3f;
            // Bem de perto (só para a revisão; o jogo não tem esta câmera).
            foreach (bool on in new[] { false, true })
            {
                ArtProof.Set(on, true); yield return 1.8f;
                foreach (var v in Close(on ? "sombra" : "pessoa")) { yield return 0.15f; Shot(v); yield return 0.25f; }
                Restore();
            }
            Shot("07-vitrine-sombra-perto"); yield return 0.3f;

            for (int room = 1; room <= 2; room++)
            {
                NextRoom(); yield return 1.2f;
                Player.Combatant.ExternalInvulnerable = true;
                Player.Combatant.GodMode = true;
                ArtProof.Set(true, false); yield return 1.6f;
                Shot("1" + room + "-luta-sombra-longe"); yield return 0.5f;
                ArtProof.Set(true, true); yield return 0.9f;
                Shot("1" + room + "-luta-sombra-perto"); yield return 0.2f;
                ArtProof.Set(false, true); yield return 1.7f;
                Shot("1" + room + "-luta-pessoa-perto"); yield return 0.2f;
                var target = Civilians.FirstOrDefault();
                if (target != null) target.Combatant.ReceiveHit(new Combat.HitInfo(Combat.Team.Player, 1000, Vector3.forward, 3f, "captura"));
                ArtProof.Set(false, false); yield return 1.6f;
                Shot("1" + room + "-corpo-no-chao"); yield return 0.3f;
            }
            // Sala 3: Civis afastados uns dos outros, olhando para o jogador, com e sem filtro; depois o aviso do golpe e o dublê.
            NextRoom(); yield return 1.2f;
            var hero = Player;
            hero.Combatant.ExternalInvulnerable = hero.Combatant.GodMode = true;
            var input = hero.GetComponentInChildren<PlayerInputReader>();
            input.Script(Vector2.zero, new Vector2(-0.3f, 1f));
            var group = Civilians;
            Vector3 ahead = new Vector3(0.7071f, 0f, 0.7071f), side = new Vector3(0.7071f, 0f, -0.7071f);
            var spots = new[] { (-4.5f, 2.5f), (0.5f, 5f), (4.5f, 1f), (-3f, -2.5f) };
            for (int i = 0; i < group.Length; i++)
            {
                var (across, up) = spots[i % spots.Length];
                group[i].enabled = false;
                Vector3 at = hero.transform.position + side * across + ahead * up;
                if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 2f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
                group[i].GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(at);
                Vector3 to = hero.transform.position - at; to.y = 0f;
                group[i].transform.rotation = Quaternion.LookRotation(to);
            }
            foreach (bool on in new[] { true, false })
                foreach (bool near in new[] { false, true })
                {
                    ArtProof.Set(on, near); yield return 1.7f;
                    Shot("20-afastados-" + (on ? "sombra" : "pessoa") + (near ? "-perto" : "-longe")); yield return 0.2f;
                }
            // Aviso no meio e no fim (o golpe de verdade, com o tempo parado para a foto).
            var foe = group[0];
            foe.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(hero.transform.position + side * -1.2f + ahead * 1.0f);
            foreach (bool on in new[] { false, true })
            {
                ArtProof.Set(on, true); yield return 1.7f;
                foe.enabled = true;
                float limit = Time.unscaledTime + 8f;
                while (Time.unscaledTime < limit && !(foe.Phase == AttackPhase.Windup && foe.PhaseProgress > 0.55f)) yield return 0f;
                Time.timeScale = 0f; yield return 0.1f;
                Shot("21-aviso-meio-" + (on ? "sombra" : "pessoa")); yield return 0.2f;
                Time.timeScale = 1f;
                while (Time.unscaledTime < limit && !(foe.Phase == AttackPhase.Windup && foe.PhaseProgress > 0.9f)) yield return 0f;
                Time.timeScale = 0f; yield return 0.1f;
                Shot("21-aviso-fim-" + (on ? "sombra" : "pessoa")); yield return 0.2f;
                Time.timeScale = 1f;
                foe.enabled = false;
            }
            // Dublê: correndo, golpe, esquiva.
            input.Script(new Vector2(-1f, 0.2f), new Vector2(-1f, 0.2f)); yield return 0.35f;
            Shot("22-duble-correndo"); yield return 0.15f;
            input.Script(Vector2.zero, Vector2.left); yield return 0.3f;
            input.ScriptAttack();
            float end = Time.unscaledTime + 1f;
            while (Time.unscaledTime < end && hero.Phase != AttackPhase.Active) yield return 0f;
            Time.timeScale = 0f; yield return 0.1f; Shot("22-duble-golpe"); yield return 0.2f; Time.timeScale = 1f;
            views.Clean();

            IEnumerable<string> Close(string kind)
            {
                var cam = Camera.main;
                home = (cam.transform.position, cam.orthographicSize);
                int n = 0;
                Object.FindAnyObjectByType<ArtProof>().enabled = false;
                foreach (var look in PersonLook.All.Where(l => l.name == "Vitrine").ToArray())
                {
                    cam.orthographicSize = 1.35f;
                    cam.transform.position = look.transform.position + Vector3.up * 0.95f - cam.transform.forward * 30f;
                    yield return "0" + (kind == "pessoa" ? 5 : 6) + "-close-" + kind + "-" + ++n;
                }
            }

            void Restore()
            {
                Camera.main.transform.position = home.Item1;
                Camera.main.orthographicSize = home.Item2;
                Object.FindAnyObjectByType<ArtProof>().enabled = true;
            }
        }

        static (Vector3, float) home;

        static string Argument(string name)
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }
    }
}
