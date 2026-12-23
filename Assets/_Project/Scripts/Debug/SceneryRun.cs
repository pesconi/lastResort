using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Conferência da sala de teste do cenário: fotos com o cenário antigo e o novo, os pontos do chão onde medir o brilho e o custo de
    /// quadro dos dois. No <c>.exe</c>: <c>-lr-teste cenario -lr-cenario-provar PASTA</c>. As contas sobre as fotos ficam fora do jogo.
    /// </summary>
    public sealed class SceneryRun : MonoBehaviour
    {
        public const string Arg = Core.AudioMath.SceneryRunArg;
        const int Rounds = 7;
        const float Settle = 0.5f, Seconds = 2f;

        /// <summary>Como tirar a foto: o Editor e o jogo pronto fazem de jeitos diferentes.</summary>
        public Func<string, IEnumerator> Shot;
        public string Folder;
        public bool Finished { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Arg);
            if (at < 0 || at + 1 >= args.Length || !SceneryProof.Enabled) return;
            Application.runInBackground = true;
            var run = new GameObject("SceneryRun").AddComponent<SceneryRun>();
            DontDestroyOnLoad(run.gameObject);
            run.Folder = args[at + 1];
            Directory.CreateDirectory(run.Folder);
            run.Shot = name => ArtProofRun.SavePicture(Path.Combine(run.Folder, name + ".ppm"));
            run.StartCoroutine(run.Whole());
        }

        IEnumerator Whole()
        {
            while (SceneryProof.Instance == null) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            yield return Photos();
            yield return Cost();
            Debug.Log("[Cenario] fim");
            Application.Quit(0);
        }

        static readonly (string name, Vector3 at)[] FloorSpots =
        {
            ("centro", Vector3.zero), ("oeste-sul", new Vector3(-6.5f, 0f, -4.6f)), ("leste-sul", new Vector3(6.5f, 0f, -6.5f)),
            ("oeste-norte", new Vector3(-6.5f, 0f, 6.5f)), ("leste-norte", new Vector3(6.5f, 0f, 6.5f)),
        };

        public IEnumerator Photos()
        {
            Finished = false;
            var proof = SceneryProof.Instance;
            var hero = FindAnyObjectByType<PlayerController>();
            hero.Combatant.ExternalInvulnerable = hero.Combatant.GodMode = true;
            var foes = FindObjectsByType<EnemyBrain>().Where(f => !f.Combatant.IsDead).OrderBy(f => f.name).ToArray();
            foreach (var foe in foes) foe.enabled = false;

            // Brilho do chão, sem ninguém nem HUD por cima.
            var canvases = FindObjectsByType<Canvas>().Where(c => c.enabled).ToArray();
            foreach (var canvas in canvases) canvas.enabled = false;
            var bodies = foes.Select(f => f.transform).Append(hero.transform).SelectMany(t => t.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
            foreach (var body in bodies) body.enabled = false;
            var points = new List<string>();
            foreach (var (name, at) in FloorSpots)
            {
                Put(hero, at);
                yield return new WaitForSecondsRealtime(1.2f);
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        Vector3 seen = Camera.main.WorldToViewportPoint(at + new Vector3(x * 0.7f, 0f, z * 0.7f));
                        points.Add(FormattableString.Invariant($"{name} {seen.x:F4} {seen.y:F4}"));
                    }
                foreach (bool on in new[] { false, true }) { proof.Set(on); yield return null; yield return Shot("brilho-" + name + (on ? "-novo" : "-antigo")); }
            }
            File.WriteAllLines(Path.Combine(Folder, "pontos.txt"), points);
            foreach (var body in bodies) if (body != null) body.enabled = true;
            foreach (var canvas in canvases) if (canvas != null) canvas.enabled = true;

            // Leitura: um inimigo na frente do contêiner azul, um na do ocre e os outros no vão.
            Put(hero, new Vector3(0f, 0f, -1f));
            var stands = new[] { new Vector3(2f, 0f, 0.5f), new Vector3(4f, 0f, -3.6f), new Vector3(-1.4f, 0f, 2f), new Vector3(-4f, 0f, -3.6f), new Vector3(1f, 0f, 4.5f) };
            for (int i = 0; i < foes.Length; i++) Stand(foes[i], stands[i % stands.Length], hero.transform.position);
            yield return new WaitForSecondsRealtime(1.5f);
            var bodyPoints = foes.Select(f => (f.name, f.transform)).Append(("Heroi", hero.transform)).Select(p =>
            {
                Vector3 feet = Camera.main.WorldToViewportPoint(p.Item2.position), head = Camera.main.WorldToViewportPoint(p.Item2.position + Vector3.up * 1.8f);
                return FormattableString.Invariant($"{p.Item1.Replace(' ', '_')} {feet.x:F4} {feet.y:F4} {head.x:F4} {head.y:F4}");
            });
            File.WriteAllLines(Path.Combine(Folder, "corpos.txt"), bodyPoints);
            foreach (bool on in new[] { false, true }) { proof.Set(on); yield return null; yield return Shot("luta-" + (on ? "novo" : "antigo")); }

            // O aviso de cada tipo de inimigo da onda, com o tempo parado.
            foreach (var foe in foes.GroupBy(f => f.GetType()).Select(g => g.First()))
            {
                bool shooter = foe is ShooterEnemy;
                Stand(foe, hero.transform.position + (shooter ? new Vector3(0.5f, 0f, 5f) : new Vector3(1.2f, 0f, 1.4f)), hero.transform.position);
                foe.enabled = true;
                float limit = Time.realtimeSinceStartup + 8f;
                while (Time.realtimeSinceStartup < limit && !(foe.Phase == AttackPhase.Windup && foe.PhaseProgress > 0.6f)) yield return null;
                if (Time.realtimeSinceStartup >= limit) { Debug.Log("[Cenario] sem aviso de " + foe.name); foe.enabled = false; continue; }
                Time.timeScale = 0f;
                foreach (bool on in new[] { false, true }) { proof.Set(on); yield return null; yield return Shot("aviso-" + foe.GetType().Name + (on ? "-novo" : "-antigo")); }
                Time.timeScale = 1f;
                if (shooter)
                {
                    limit = Time.realtimeSinceStartup + 3f;
                    while (Time.realtimeSinceStartup < limit && foe.Phase == AttackPhase.Windup) yield return null;
                    yield return new WaitForSeconds(0.06f);
                    Time.timeScale = 0f;
                    yield return Shot("tiro-novo");
                    Time.timeScale = 1f;
                }
                foe.enabled = false;
                yield return new WaitForSecondsRealtime(0.8f);
            }

            // O herói no canto mais claro e o golpe dele.
            Put(hero, new Vector3(6f, 0f, -5.5f));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("heroi-canto-claro-novo");
            hero.GetComponentInChildren<PlayerInputReader>().ScriptAttack();
            yield return new WaitForSeconds(0.16f);
            yield return Shot("heroi-golpe-novo");
            // A saída fechada e aberta.
            Put(hero, new Vector3(0f, 0f, 5.5f));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("porta-fechada-novo");
            var exit = FindAnyObjectByType<RoomExit>();
            exit.ClosedVisual.SetActive(false);
            exit.OpenVisual.SetActive(true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("porta-aberta-novo");
            exit.ClosedVisual.SetActive(true);
            exit.OpenVisual.SetActive(false);
            Finished = true;
        }

        /// <summary>Tempo de quadro com o cenário antigo e o novo, em rodadas intercaladas; vale a mediana delas.</summary>
        IEnumerator Cost()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Put(FindAnyObjectByType<PlayerController>(), Vector3.zero);
            yield return new WaitForSecondsRealtime(1.5f);
            var middle = new Dictionary<bool, List<float>> { { false, new List<float>() }, { true, new List<float>() } };
            var worst = new Dictionary<bool, List<float>> { { false, new List<float>() }, { true, new List<float>() } };
            for (int round = 0; round < Rounds; round++)
                foreach (bool on in new[] { false, true })
                {
                    SceneryProof.Instance.Set(on);
                    yield return new WaitForSecondsRealtime(Settle);
                    var frames = new List<float>();
                    float until = Time.realtimeSinceStartup + Seconds;
                    while (Time.realtimeSinceStartup < until) { yield return null; frames.Add(Time.unscaledDeltaTime * 1000f); }
                    frames.Sort();
                    middle[on].Add(frames[frames.Count / 2]);
                    worst[on].Add(frames[(int)(frames.Count * 0.99f)]);
                }
            foreach (bool on in new[] { false, true })
                Debug.Log(FormattableString.Invariant($"[Cenario] custo {(on ? "novo" : "antigo")}: mediana {Median(middle[on]):F2} ms, pior1% {Median(worst[on]):F2} ms ({Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName})"));
        }

        static float Median(List<float> values) => values.OrderBy(v => v).ElementAt(values.Count / 2);

        static void Put(PlayerController hero, Vector3 at)
        {
            var body = hero.GetComponent<CharacterController>();
            body.enabled = false;
            hero.transform.position = new Vector3(at.x, hero.transform.position.y, at.z);
            body.enabled = true;
            Physics.SyncTransforms();
        }

        static void Stand(EnemyBrain foe, Vector3 at, Vector3 lookAt)
        {
            if (NavMesh.SamplePosition(at, out var hit, 2f, NavMesh.AllAreas)) at = hit.position;
            var agent = foe.GetComponent<NavMeshAgent>();
            if (agent.enabled) agent.Warp(at); else foe.transform.position = at;
            Vector3 to = lookAt - at;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) foe.transform.rotation = Quaternion.LookRotation(to);
        }
    }
}
