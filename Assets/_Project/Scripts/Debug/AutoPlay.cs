using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Enemies;
using LastResort.Player;
using LastResort.Style;
using LastResort.Room;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastResort.Diagnostics
{
    /// <summary>
    /// Piloto automático para testes de estresse do player (etapa 3.6d). Só liga com o argumento de linha de comando
    /// <c>-lr-autoplay</c> (opcional: <c>-lr-timescale 4</c>, <c>-lr-minutes 10</c>). Joga tentativas inteiras sem
    /// entrada humana: o jogador fica invulnerável, os inimigos levam golpes fracos com empurrão e depois caem,
    /// as melhorias são escolhidas e o jogador atravessa a porta. Não altera nada do jogo normal.
    /// </summary>
    public sealed class AutoPlay : MonoBehaviour
    {
        const float RoomMinSeconds = 2.5f;
        static AutoPlay instance;

        float timeScale = 3f;
        float endAt = float.PositiveInfinity;
        float roomStart;
        float nextPoke;
        float nextKill;
        float nextLog;
        int checkedLoad = -1;
        int roomsSeen;
        int sceneLoads;
        string lastScene = "";

        /// <summary>Nunca mexe nos arquivos reais do jogador: a pasta troca antes de o menu abrir, porque ele já lê o progresso.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void UseOwnFolder()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), LastResort.Core.AudioMath.AutoPlayArg) >= 0)
                Persistence.FolderOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "lastresort-autoplay");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, LastResort.Core.AudioMath.AutoPlayArg) < 0) return;
            instance = Create();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-lr-timescale" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ts)) instance.timeScale = ts;
                if (args[i] == "-lr-minutes" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var m)) instance.endAt = Time.realtimeSinceStartup + m * 60f;
            }
            Application.runInBackground = true;
            Debug.Log("[AutoPlay] ligado, timeScale " + instance.timeScale);
        }

        static AutoPlay Create()
        {
            var go = new GameObject("AutoPlay") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            var ap = go.AddComponent<AutoPlay>();
            SceneManager.sceneLoaded += (s, _) => { ap.roomStart = Time.realtimeSinceStartup; ap.sceneLoads++; ap.nextKill = 0f; };
            return ap;
        }

        /// <summary>Liga o piloto automático por código (fumaça no Editor).</summary>
        public static AutoPlay Attach(float timeScale)
        {
            if (instance == null) instance = Create();
            instance.timeScale = timeScale;
            return instance;
        }

        public int SceneLoads => sceneLoads;
        public int RoomsCleared => roomsSeen;

        void Update()
        {
            if (Time.realtimeSinceStartup > endAt)
            {
                Debug.Log("[AutoPlay] fim: " + sceneLoads + " cargas de cena, " + roomsSeen + " salas.");
                Application.Quit(0);
                return;
            }
            var menu = FindAnyObjectByType<MainMenu>();
            if (menu != null)
            {
                menu.PlayNew(true);
                return;
            }
            var director = FindAnyObjectByType<RoomDirector>();
            var player = FindAnyObjectByType<PlayerController>();
            if (director == null || player == null) return;

            if (Time.realtimeSinceStartup > nextLog)
            {
                nextLog = Time.realtimeSinceStartup + 10f;
                Debug.Log("[AutoPlay] cena " + SceneManager.GetActiveScene().name + " setor " + RunState.Sector + " sala " + RunState.Index + " estado " + director.Status + " timeScale " + Time.timeScale + " cargas " + sceneLoads);
            }
            var memory = FindAnyObjectByType<MemoryOverlay>();
            if (memory != null && memory.IsShowing)
            {
                memory.Skip();
                return;
            }
            var endScreen = FindAnyObjectByType<CycleEndScreen>();
            if (endScreen != null && endScreen.IsShowing)
            {
                endScreen.Restart();
                return;
            }
            var upgrade = FindAnyObjectByType<UpgradeScreen>();
            if (upgrade != null && upgrade.IsShowing)
            {
                upgrade.Choose(Random.Range(0, upgrade.Offers.Count));
                return;
            }
            var sectorEnd = FindAnyObjectByType<CycleEndScreen>();
            if (director.Status == RoomDirector.Outcome.CycleComplete)
            {
                director.RestartCycle();
                return;
            }
            if (director.Status == RoomDirector.Outcome.PlayerDied) return;

            Time.timeScale = timeScale;
            player.Combatant.ExternalInvulnerable = true;
            player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);

            float inRoom = Time.realtimeSinceStartup - roomStart;
            if (director.Status == RoomDirector.Outcome.Cleared && director.Exit != null && director.Exit.IsOpen)
            {
                var p = director.Exit.PassPoint;
                var cc = player.GetComponent<CharacterController>();
                cc.enabled = false;
                player.transform.position = new Vector3(p.x, player.transform.position.y, p.z);
                cc.enabled = true;
                return;
            }
            if (director.Status != RoomDirector.Outcome.Fighting) return;

            if (checkedLoad != sceneLoads)
            {
                checkedLoad = sceneLoads;
                foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                {
                    var ag = e.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    if (!ag.isOnNavMesh) Debug.LogWarning("[AutoPlay] FORA DA NAVMESH no quadro " + Time.frameCount + ": " + e.name + " setor " + RunState.Sector + " sala " + RunState.Index);
                }
            }
            var alive = new List<EnemyBrain>();
            foreach (var e in FindObjectsByType<EnemyBrain>(FindObjectsSortMode.None))
                if (e != null && !e.Combatant.IsDead) alive.Add(e);
            if (alive.Count == 0) return;

            if (Time.time >= nextPoke)
            {
                nextPoke = Time.time + 0.15f;
                var e = alive[Random.Range(0, alive.Count)];
                var dir = (e.transform.position - player.transform.position); dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                e.Combatant.ReceiveHit(new HitInfo(Team.Player, 1, dir.normalized, 6f, "AutoPlay"));
            }
            if (inRoom > RoomMinSeconds && Time.time >= nextKill)
            {
                nextKill = Time.time + 0.4f;
                var e = alive[Random.Range(0, alive.Count)];
                var dir = (e.transform.position - player.transform.position); dir.y = 0f;
                e.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, dir.sqrMagnitude < 0.01f ? Vector3.forward : dir.normalized, 8f, "AutoPlay"));
                if (alive.Count == 1) roomsSeen++;
            }
        }
    }
}
