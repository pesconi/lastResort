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
    /// <summary>Os chefões 1 e 2 com modelo próprio na luta: o mesmo roteiro serve de fumaça e de filme quadro a quadro para a revisão.</summary>
    public static partial class ArteA2a
    {
        /// <summary>Sem <c>-quit</c>. As três fases com o visual novo: todos vestidos, todos os clipes vistos, F1 no meio da luta e o corpo no chão ao morrer.</summary>
        public static void FumacaChefe1() => BossScene(TestStartMode.Boss1, false, "golpe", "investida", "pisao", "tiro", "fase");
        /// <summary>Sem <c>-quit</c>. O mesmo para o colega; a esquiva vai para o lado livre, então qualquer uma das três vale.</summary>
        public static void FumacaChefe2() => BossScene(TestStartMode.Boss2, false, "golpe", "golpe_volta", "final", "investida", "recuo", "barreira", "fase", "esquiva");

        /// <summary>
        /// Sem <c>-quit</c>, com placa. Filma a luta a 20 quadros por segundo de jogo e anota em <c>quadros.txt</c> o que ele faz em cada quadro.
        /// <c>-lr-pessoa</c> filma sem o filtro; <c>-lr-tamanho 6.5</c> usa a câmera do jogo.
        /// </summary>
        public static void FilmarChefe1() => BossScene(TestStartMode.Boss1, true);
        public static void FilmarChefe2() => BossScene(TestStartMode.Boss2, true);

        static void BossScene(TestStartMode mode, bool film, params string[] clips)
        {
            if (film) ShaderUtil.allowAsyncCompilation = false;
            ArteA1.RunScript("ArteA2a", film ? 480f : 360f, errors => BossScript(mode, film, clips, errors), onlyCivilians: false, mode: mode, art: true);
        }

        static IEnumerator<float> BossScript(TestStartMode mode, bool film, string[] needed, List<string> errors)
        {
            const float PhaseSeconds = 21f, MoveSeconds = 2.6f;
            string[] args = Environment.GetCommandLineArgs();
            bool person = TestStart.Has(args, "-lr-pessoa");
            int sizeAt = Array.IndexOf(args, "-lr-tamanho");
            float size = sizeAt >= 0 ? float.Parse(args[sizeAt + 1], System.Globalization.CultureInfo.InvariantCulture) : 3f;
            string dir = Path.Combine(@"C:\Projects\lastResort-builds\capturas-chefoes",
                FormattableString.Invariant($"{(mode == TestStartMode.Boss1 ? "chefe1" : "chefe2")}-{(person ? "pessoa" : "sombra")}-{size:0.#}"));
            string list = Path.Combine(dir, "quadros.txt");

            BossBrain boss = null;
            while (boss == null)
            {
                foreach (var memory in Object.FindObjectsByType<MemoryOverlay>()) if (memory.IsShowing) memory.Skip();
                boss = BossBrain.Current;
                yield return 0.1f;
            }
            var body = boss.GetComponentInChildren<CharacterAnimator>();
            if (body == null) { errors.Add("O chefão está sem o visual novo"); yield break; }
            Hero.Combatant.ExternalInvulnerable = Hero.Combatant.GodMode = true;
            var cam = Camera.main;
            if (film)
            {
                Directory.CreateDirectory(dir);
                foreach (string old in Directory.GetFiles(dir, "q*.png")) File.Delete(old);
                File.WriteAllText(list, "");
                new Etapa4_3a.GameViewSizes().Select(new Vector2Int(960, 540));
                // os dois estados do filtro na tela antes de filmar: o Editor ainda compila o shader (no .exe já vem pronto)
                for (int i = 0; i < 2; i++)
                {
                    ArtProof.Set(person == (i == 0)); yield return 1.7f;
                    for (float end = Time.realtimeSinceStartup + 40f; ShaderUtil.anythingCompiling && Time.realtimeSinceStartup < end;) yield return 0.2f;
                }
                Object.FindAnyObjectByType<RoomCamera>().enabled = false;
                Time.captureFramerate = 20;
            }

            else Time.captureFramerate = 30; // o resultado não muda com o computador ocupado

            EnemyBrain brain = boss; // a fase do golpe; a de chefão é outra
            var seen = new Dictionary<string, int>();
            var bare = new HashSet<string>();
            string was = null;
            int shot = 0, last = -1, stage = 0, hold = 0;
            bool near = true, filter = true;
            float deadAt = -1f, stageAt = Time.time, toggled = Time.time;
            for (;;)
            {
                yield return 0f;
                if (Time.frameCount == last) continue;
                last = Time.frameCount;
                if (body == null) break;
                bool dead = boss == null || boss.Combatant.IsDead; // o corpo fica no chão depois que o chefão sai da cena
                string now = !dead && body.Act == CharacterAct.Strike ? brain.StrikeClip ?? "golpe" : null;
                if (now != null && now != was) seen[now] = seen.TryGetValue(now, out int n) ? n + 1 : 1;
                was = now;
                if (film)
                {
                    Vector3 focus = body.transform.position + Vector3.up * 0.95f;
                    if (size > 5f) focus = (focus + Hero.transform.position + Vector3.up * 0.95f) * 0.5f;
                    cam.orthographicSize = size;
                    cam.transform.position = focus - cam.transform.forward * 30f;
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"q{shot:0000}.png"));
                    File.AppendAllText(list, FormattableString.Invariant($"{shot:0000} {body.Act} {now ?? "-"} {(boss != null ? brain.Phase : AttackPhase.Idle)} {(boss != null ? brain.PhaseProgress : 1f):F2} fase{(boss != null ? boss.Phase : 3)}\n"));
                    shot++;
                }
                else
                {
                    if (Time.time - toggled > 6f) { toggled = Time.time; filter = !filter; ArtProof.Set(filter); }
                    foreach (var foe in Object.FindObjectsByType<EnemyBrain>()) if (!foe.Combatant.IsDead && foe.GetComponentInChildren<PersonLook>() == null) bare.Add(foe.name);
                }
                if (dead)
                {
                    if (deadAt < 0f) deadAt = Time.time;
                    if (Time.time - deadAt > 2.6f) break;
                    continue;
                }
                float at = Time.time - stageAt;
                bool missing = !film && stage == 2 && at >= PhaseSeconds && at < PhaseSeconds * 3f && needed.Any(Unseen);
                if (now == null && at > hold * MoveSeconds)
                {
                    hold++;
                    near = !near && !missing; // falta golpe de longe: os de perto prendem a alternância do chefe de segurança
                    // o mínimo da investida do colega é 5,5 m: exatamente aí, um passo dele já a impede
                    Etapa3_4.Teleport(Hero, Etapa4_9.SpotNear(boss.transform, near ? 1.8f : mode == TestStartMode.Boss2 ? 6.5f : 5.5f));
                    // três golpes rápidos: o suficiente para o colega querer esquivar
                    if (hold % 3 == 2) for (int i = 0; i < 3; i++) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 1, -boss.transform.forward, 0f));
                }
                if (now != null || at < PhaseSeconds || missing) continue;
                if (stage == 0) boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 28, -boss.transform.forward, 0f));
                if (stage < 2) Etapa4_9.DamageBelow(boss, boss.Threshold(stage) - 0.01f);
                else boss.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, -boss.transform.forward, 0f));
                stage++; hold = 0; stageAt = Time.time;
            }
            Time.captureFramerate = 0;
            Debug.Log("[ArteA2a] " + mode + ": clipes vistos " + string.Join(", ", seen.Select(s => s.Key + " " + s.Value)) + (film ? "; " + shot + " quadros em " + dir : ""));
            foreach (string clip in needed.Where(Unseen)) errors.Add("Clipe não visto: " + clip);
            if (bare.Count > 0) errors.Add("Sem visual novo: " + string.Join(", ", bare));
            if (Hero.GetComponentInChildren<PersonLook>() == null) errors.Add("O herói está sem o visual novo");

            bool Unseen(string clip) => !seen.Keys.Any(k => k == clip || k.StartsWith(clip + "_") && clip == "esquiva");
        }
    }
}
