using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Room;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Conferência do cenário novo nas salas do setor 1: fotos com o cenário antigo e o novo, os pontos do chão onde medir o brilho e o
    /// custo de quadro dos dois. No <c>.exe</c>: <c>-lr-teste cenario -lr-cenario-provar PASTA</c>; <c>-lr-cenario-salas 0,3,11</c> faz
    /// só essas. As contas sobre as fotos ficam fora do jogo.
    /// </summary>
    public sealed class SceneryRun : MonoBehaviour
    {
        public const string Arg = Core.AudioMath.SceneryRunArg, RoomsArg = "-lr-cenario-salas";
        public const int RoomCount = 12, BossRoom = 11;
        const int Rounds = 3, FightRoom = 3;
        const float Settle = 0.3f, Seconds = 1f;

        /// <summary>Como tirar a foto: o Editor e o jogo pronto fazem de jeitos diferentes.</summary>
        public Func<string, IEnumerator> Shot;
        public string Folder;
        /// <summary>Medir também o custo de quadro (só faz sentido no jogo pronto).</summary>
        public bool WithCost;
        public bool Finished { get; private set; }

        readonly List<string> points = new List<string>(), bodies = new List<string>();
        readonly HashSet<Type> warned = new HashSet<Type>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, Arg);
            if (at < 0 || at + 1 >= args.Length || !SceneryProof.Tools) return;
            Application.runInBackground = true;
            var run = new GameObject("SceneryRun").AddComponent<SceneryRun>();
            run.Folder = args[at + 1];
            run.WithCost = true;
            Directory.CreateDirectory(run.Folder);
            run.Shot = name => ArtProofRun.SavePicture(Path.Combine(run.Folder, name + ".ppm"));
            run.StartCoroutine(run.Whole());
        }

        void Awake() => DontDestroyOnLoad(gameObject);

        IEnumerator Whole()
        {
            while (SceneryProof.Instance == null) yield return null;
            yield return Tour();
            Debug.Log("[Cenario] fim");
            Application.Quit(0);
        }

        /// <summary>A sala que também mostra o golpe, o cano e a porta: a de teste no setor 2, a dos contêineres no 1.</summary>
        static int ShownRoom => SceneryProof.Sector2Test ? SceneryProof.Sector2Room : FightRoom;

        static IEnumerable<int> Chosen()
        {
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, RoomsArg);
            return at >= 0 && at + 1 < args.Length ? args[at + 1].Split(',').Select(int.Parse)
                : SceneryProof.Sector2Test ? new[] { SceneryProof.Sector2Room } : Enumerable.Range(0, RoomCount);
        }

        /// <summary>Recarrega a cena na sala pedida, na altura da tentativa em que ela costuma cair (só provas).</summary>
        public static void Load(int room)
        {
            SceneryProof.ForcedRoom = room == 0 || room == BossRoom ? -1 : room;
            Time.timeScale = 1f;
            RunState.NewRun(RunState.Plan);
            while (room == BossRoom ? !RunState.IsLastRoom : RunState.Index < (room == 0 ? 0 : 3)) RunState.Advance(-1);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public IEnumerator Tour()
        {
            Finished = false;
            foreach (int room in Chosen())
            {
                var before = SceneryProof.Instance;
                Load(room);
                while (SceneryProof.Instance == null || SceneryProof.Instance == before) yield return null;
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Photos(room);
                if (WithCost) yield return Cost(room);
            }
            SceneryProof.ForcedRoom = -1;
            File.WriteAllLines(Path.Combine(Folder, "pontos.txt"), points);
            File.WriteAllLines(Path.Combine(Folder, "corpos.txt"), bodies);
            Finished = true;
        }

        static readonly (string name, Vector3 at)[] FloorSpots =
        {
            ("centro", Vector3.zero), ("oeste-sul", new Vector3(-6f, 0f, -5f)), ("leste-sul", new Vector3(6f, 0f, -6f)),
            ("oeste-norte", new Vector3(-6f, 0f, 6f)), ("leste-norte", new Vector3(6f, 0f, 6f)),
        };

        IEnumerator Photos(int room)
        {
            string tag = "s" + room.ToString("00") + "-";
            var proof = SceneryProof.Instance;
            var hero = FindAnyObjectByType<PlayerController>();
            hero.Combatant.ExternalInvulnerable = hero.Combatant.GodMode = true;
            var foes = FindObjectsByType<EnemyBrain>().Where(f => !f.Combatant.IsDead).OrderBy(f => f.name).ToArray();
            foreach (var foe in foes) foe.enabled = false;

            // Brilho do chão, sem ninguém nem HUD por cima.
            var canvases = FindObjectsByType<Canvas>().Where(c => c.enabled).ToArray();
            foreach (var canvas in canvases) canvas.enabled = false;
            var skins = foes.Select(f => f.transform).Append(hero.transform).SelectMany(t => t.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
            foreach (var skin in skins) skin.enabled = false;
            foreach (var (name, wanted) in FloorSpots)
            {
                Vector3 at = Free(wanted);
                Put(hero, at);
                yield return new WaitForSecondsRealtime(1.2f);
                int seenPoints = 0;
                for (int x = -1; x <= 1; x++)
                    for (int z = -1; z <= 1; z++)
                    {
                        Vector3 point = at + new Vector3(x * 0.7f, 0f, z * 0.7f);
                        if (!OpenFloor(point)) continue;
                        Vector3 seen = Camera.main.WorldToViewportPoint(point);
                        points.Add(FormattableString.Invariant($"{tag}{name} {seen.x:F4} {seen.y:F4}"));
                        seenPoints++;
                    }
                if (seenPoints == 0) continue;
                foreach (bool on in new[] { false, true }) { proof.Set(on); yield return null; yield return Shot("brilho-" + tag + name + (on ? "-novo" : "-antigo")); }
            }
            foreach (var skin in skins) if (skin != null) skin.enabled = true;

            // A sala inteira, com a câmera mais aberta que a do jogo: só para a prancha.
            Put(hero, Free(new Vector3(0f, 0f, -1f)));
            for (int i = 0; i < foes.Length; i++) Stand(foes[i], Stands[i % Stands.Length], hero.transform.position);
            yield return new WaitForSecondsRealtime(1.2f);
            float size = Camera.main.orthographicSize;
            Camera.main.orthographicSize = size * 1.3f;
            foreach (bool on in new[] { false, true }) { proof.Set(on); yield return null; yield return Shot(tag + "geral-" + (on ? "novo" : "antigo")); }
            Camera.main.orthographicSize = size;
            foreach (var canvas in canvases) if (canvas != null) canvas.enabled = true;

            // Leitura de quem luta, na câmera do jogo.
            yield return new WaitForSecondsRealtime(0.4f);
            bodies.AddRange(foes.Select(f => (f.name, f.transform)).Append(("Heroi", hero.transform)).Select(p =>
            {
                Vector3 feet = Camera.main.WorldToViewportPoint(p.Item2.position), head = Camera.main.WorldToViewportPoint(p.Item2.position + Vector3.up * 1.8f);
                return FormattableString.Invariant($"{tag}{p.Item1.Replace(' ', '_')} {feet.x:F4} {feet.y:F4} {head.x:F4} {head.y:F4}");
            }));
            yield return Shot(tag + "luta-novo");

            if (room == BossRoom) yield return Boss(tag, hero, foes);
            else
                foreach (var foe in foes.GroupBy(f => f.GetType()).Select(g => g.First()).Where((f, i) => i == 0 || !warned.Contains(f.GetType())))
                    yield return Warning(tag, hero, foe);

            var civilian = foes.FirstOrDefault(f => f is CivilianEnemy);
            if (civilian != null)
            {
                Stand(civilian, Free(hero.transform.position + new Vector3(2.2f, 0f, 1f)), hero.transform.position);
                civilian.enabled = true;
                yield return null;
                civilian.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, civilian.transform.forward, 0f, "conferencia"));
                yield return new WaitForSeconds(1.8f);
                yield return Shot(tag + "cano-novo");
            }
            else if (room == 1 || room == ShownRoom || room == 7)
            {
                // Sem Civil na primeira onda: o cano vai direto ao chão, só para conferir a leitura.
                var cano = Resources.Load<ArtProofKit>(ArtProof.KitPath).DropOf(EnemyRole.Civilian);
                FloorWeapon.Place(cano, Free(hero.transform.position + new Vector3(2.2f, 0f, 1f)), 35f);
                yield return new WaitForSeconds(0.6f);
                yield return Shot(tag + "cano-novo");
            }
            if (room == ShownRoom)
            {
                hero.GetComponentInChildren<PlayerInputReader>().ScriptAttack();
                yield return new WaitForSeconds(0.16f);
                yield return Shot(tag + "golpe-novo");
            }
            if (room != 0 && room != ShownRoom && room != BossRoom) yield break;
            Put(hero, Free(new Vector3(0f, 0f, 5.5f)));
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot(tag + "porta-fechada-novo");
            var exit = FindAnyObjectByType<RoomExit>();
            bool shut = exit.ClosedVisual.activeSelf, open = exit.OpenVisual.activeSelf;
            exit.ClosedVisual.SetActive(false);
            exit.OpenVisual.SetActive(true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot(tag + "porta-aberta-novo");
            exit.ClosedVisual.SetActive(shut);
            exit.OpenVisual.SetActive(open);
        }

        static readonly Vector3[] Stands =
        {
            new Vector3(2f, 0f, 0.5f), new Vector3(4f, 0f, -3.6f), new Vector3(-2f, 0f, 2f), new Vector3(-4f, 0f, -3.6f), new Vector3(1f, 0f, 4.5f),
        };

        /// <summary>O aviso de golpe de um inimigo, com o tempo parado.</summary>
        IEnumerator Warning(string tag, PlayerController hero, EnemyBrain foe)
        {
            Stand(foe, Free(hero.transform.position + (foe is ShooterEnemy ? new Vector3(0.5f, 0f, 5f) : new Vector3(1.2f, 0f, 1.4f))), hero.transform.position);
            foe.enabled = true;
            float limit = Time.realtimeSinceStartup + 6f;
            while (Time.realtimeSinceStartup < limit && !(foe.Phase == AttackPhase.Windup && foe.PhaseProgress > 0.6f)) yield return null;
            if (foe.Phase != AttackPhase.Windup) Debug.Log("[Cenario] " + tag + " sem aviso de " + foe.name);
            else
            {
                warned.Add(foe.GetType());
                Time.timeScale = 0f;
                yield return Shot(tag + "aviso-" + foe.GetType().Name + "-novo");
                Time.timeScale = 1f;
            }
            foe.enabled = false;
            yield return new WaitForSecondsRealtime(0.8f);
        }

        /// <summary>O chefão lutando: quatro momentos, para ver as placas do chão acesas e os avisos dele.</summary>
        IEnumerator Boss(string tag, PlayerController hero, EnemyBrain[] foes)
        {
            foreach (var foe in foes) foe.enabled = true;
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(1.7f);
                Time.timeScale = 0f;
                yield return Shot(tag + "chefao-" + i + "-novo");
                Time.timeScale = 1f;
            }
            foreach (var foe in foes) if (foe != null) foe.enabled = false;
        }

        static Vector3 Free(Vector3 at) => NavMesh.SamplePosition(at, out var hit, 4f, NavMesh.AllAreas) ? new Vector3(hit.position.x, 0f, hit.position.z) : at;

        /// <summary>Chão livre e à vista da câmera: ponto coberto por um bloco não serve para medir.</summary>
        static bool OpenFloor(Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out _, 0.3f, NavMesh.AllAreas)) return false;
            Vector3 toCamera = -Camera.main.transform.forward;
            return !Physics.Raycast(point + toCamera * 0.4f, toCamera, 12f, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Tempo de quadro com o cenário antigo e o novo, em rodadas intercaladas; vale a mediana delas.</summary>
        IEnumerator Cost(int room)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Put(FindAnyObjectByType<PlayerController>(), Free(Vector3.zero));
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
                Debug.Log(FormattableString.Invariant($"[Cenario] custo sala {room:00} {(on ? "novo" : "antigo")}: mediana {Median(middle[on]):F2} ms, pior1% {Median(worst[on]):F2} ms ({Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName})"));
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
