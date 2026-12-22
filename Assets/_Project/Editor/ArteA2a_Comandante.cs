using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>O comandante com modelo próprio na luta: filme quadro a quadro para a revisão e fumaça da luta inteira.</summary>
    public static partial class ArteA2a
    {
        const string CommanderDir = @"C:\Projects\lastResort-builds\capturas-comandante";

        // ================================================================== Fumaça

        /// <summary>
        /// Sem <c>-quit</c>. A mesma luta da fumaça <c>Etapa4_9</c>, com o visual novo: ele, o herói e os reforços vestidos, a muleta em cima do
        /// facho na varredura, o passo no ritmo do manco, o lampejo de rosto no modelo e o corpo no chão ao morrer.
        /// </summary>
        public static void FumacaComandante()
        {
            float worstSweep = 0f, worstStep = 0f, stepSum = 0f;
            int steps = 0, sweeps = 0, faces = 0;
            var clips = new HashSet<string>();
            var bare = new HashSet<string>();
            bool filter = true;
            float toggled = 0f;
            Etapa4_9.Fight(true, (boss, errors) =>
            {
                if (boss == null || boss.Combatant.IsDead) return;
                var pose = boss.GetComponentInChildren<CommanderPose>();
                if (pose == null) { bare.Add(boss.name); return; }
                var body = pose.GetComponent<CharacterAnimator>();
                foreach (var foe in Object.FindObjectsByType<EnemyBrain>())
                    if (foe.GetComponentInChildren<PersonLook>() == null) bare.Add(foe.name);
                EnemyBrain brain = boss;
                if (boss.Current == CommanderMove.Sweep && brain.Phase == AttackPhase.Active) { sweeps++; worstSweep = Mathf.Max(worstSweep, Mathf.Abs(pose.SweepError)); }
                if (body.Act == CharacterAct.Strike) clips.Add(boss.StrikeClip ?? "golpe");
                if (body.Act == CharacterAct.Move) { steps++; stepSum += Mathf.Abs(pose.StepError); worstStep = Mathf.Max(worstStep, Mathf.Abs(pose.StepError)); }
                if (body.Look.FaceShown) faces++;
                if (Time.unscaledTime - toggled > 6f) { toggled = Time.unscaledTime; filter = !filter; ArtProof.Set(filter); } // F1 no meio da luta
            }, errors =>
            {
                float step = steps == 0 ? 1f : stepSum / steps;
                Debug.Log(FormattableString.Invariant($"[ArteA2a] Comandante na luta: varredura {sweeps} quadros, pior erro {worstSweep:F1} graus; passo {steps} quadros, atraso médio {step:F3} e pior {worstStep:F3} ciclo; rosto {faces} quadros; clipes {string.Join(",", clips)}"));
                if (bare.Count > 0) errors.Add("Sem visual novo: " + string.Join(", ", bare));
                if (sweeps == 0 || worstSweep > 3f) errors.Add("A muleta não segue o facho: " + worstSweep.ToString("F1"));
                if (step > 0.12f) errors.Add("Passo fora do ritmo do manco: " + step.ToString("F3"));
                if (faces == 0) errors.Add("Nenhum lampejo de rosto no modelo");
                foreach (var clip in new[] { "golpe", "varredura", "varredura_esq", "ordem", "fase" }) if (!clips.Contains(clip)) errors.Add("Clipe não visto: " + clip);
                if (Object.FindObjectsByType<PlayerController>().Any(p => p.GetComponentInChildren<PersonLook>() == null)) errors.Add("O herói está sem o visual novo");
            });
        }

        // ================================================================== Filme

        /// <summary>
        /// Sem <c>-quit</c>, com placa. Filma a luta a 20 quadros por segundo de jogo, com a câmera perto dele, e anota em <c>quadros.txt</c> o que
        /// ele faz em cada quadro. <c>-lr-pessoa</c> filma sem o filtro; <c>-lr-tamanho 6.5</c> usa a câmera do jogo.
        /// </summary>
        public static void FilmarComandante()
        {
            ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("ArteA2a", 240f, FilmScript, onlyCivilians: false, mode: TestStartMode.Boss3, art: true);
        }

        static IEnumerator<float> FilmScript(List<string> errors)
        {
            string[] args = Environment.GetCommandLineArgs();
            bool person = TestStart.Has(args, "-lr-pessoa");
            int sizeAt = Array.IndexOf(args, "-lr-tamanho");
            float size = sizeAt >= 0 ? float.Parse(args[sizeAt + 1], System.Globalization.CultureInfo.InvariantCulture) : 3f;
            string dir = Path.Combine(CommanderDir, (person ? "pessoa" : "sombra") + "-" + size.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
            Directory.CreateDirectory(dir);
            string list = Path.Combine(dir, "quadros.txt");
            File.WriteAllText(list, "");
            new Etapa4_3a.GameViewSizes().Select(new Vector2Int(960, 540));

            CommanderEnemy boss = null;
            while (boss == null)
            {
                foreach (var memory in Object.FindObjectsByType<MemoryOverlay>()) if (memory.IsShowing) memory.Skip();
                boss = BossBrain.Current as CommanderEnemy;
                yield return 0.1f;
            }
            // os dois estados do filtro na tela antes de filmar: o Editor ainda compila o shader (no .exe já vem pronto)
            for (int i = 0; i < 2; i++)
            {
                ArtProof.Set(person == (i == 0)); yield return 1.7f;
                for (float end = Time.realtimeSinceStartup + 40f; ShaderUtil.anythingCompiling && Time.realtimeSinceStartup < end;) yield return 0.2f;
            }
            var pose = boss.GetComponentInChildren<CommanderPose>();
            var body = pose.GetComponent<CharacterAnimator>();
            var cam = Camera.main;
            Object.FindAnyObjectByType<RoomCamera>().enabled = false;
            Hero.Combatant.ExternalInvulnerable = Hero.Combatant.GodMode = true;
            Time.captureFramerate = 20;
            int shot = 0, last = -1, stage = 0, hold = 0;
            bool near = true;
            var seen = new Dictionary<CommanderMove, int>();
            var was = CommanderMove.None;
            float deadAt = -1f, stageAt = Time.time;
            for (;;)
            {
                yield return 0f;
                if (Time.frameCount == last) continue;
                last = Time.frameCount;
                if (body == null) break;
                EnemyBrain brain = boss;
                bool dead = boss == null || boss.Combatant.IsDead; // o corpo fica no chão depois que o chefão sai da cena
                Vector3 focus = body.transform.position + Vector3.up * 0.95f;
                if (size > 5f) focus = (focus + Hero.transform.position + Vector3.up * 0.95f) * 0.5f;
                cam.orthographicSize = size;
                cam.transform.position = focus - cam.transform.forward * 30f;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"q{shot:0000}.png"));
                File.AppendAllText(list, FormattableString.Invariant($"{shot:0000} {body.Act} {(boss != null ? boss.Current : CommanderMove.None)} {(boss != null ? brain.Phase : AttackPhase.Idle)} {(boss != null ? brain.PhaseProgress : 1f):F2} fase{stage + 1} giro {pose.Turn:F0} erro {pose.SweepError:F1} passo {pose.StepError:F2} rosto {(body.Look.FaceShown ? 1 : 0)}\n"));
                shot++;
                if (dead)
                {
                    if (deadAt < 0f) deadAt = Time.time;
                    if (Time.time - deadAt > 2.6f) break;
                    continue;
                }
                if (boss.Current != CommanderMove.None && was != boss.Current) seen[boss.Current] = seen.TryGetValue(boss.Current, out int n) ? n + 1 : 1;
                was = boss.Current;
                if (boss.Current == CommanderMove.None && Time.time - stageAt > hold * 2.6f)
                {
                    hold++;
                    near = !near;
                    Etapa3_4.Teleport(Hero, Etapa4_9.SpotNear(boss.transform, near ? 1.8f : 5.5f));
                }
                bool have = seen.ContainsKey(CommanderMove.Strike) && seen.ContainsKey(CommanderMove.Sweep) && seen.ContainsKey(CommanderMove.Order);
                if ((!have || boss.Current != CommanderMove.None) && Time.time - stageAt < 22f) continue;
                if (stage == 0) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 28, -boss.transform.forward, 0f));
                if (stage < 2) Etapa4_9.DamageBelow(boss, stage == 0 ? 0.65f : 0.32f);
                else boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, -boss.transform.forward, 0f));
                stage++; seen.Clear(); hold = 0; stageAt = Time.time;
            }
            Time.captureFramerate = 0;
            Debug.Log("[ArteA2a] Filme com " + shot + " quadros em " + dir);
        }
    }
}
