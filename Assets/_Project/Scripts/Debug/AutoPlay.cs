using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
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
    /// Modos (etapa 4.10): <c>-lr-lutar</c> faz o jogador lutar de verdade (anda até o inimigo mais perto e ataca com o golpe real;
    /// só ajuda com um golpe forte se nada cair em <see cref="StallSeconds"/>); <c>-lr-ciclo</c> para depois de um ciclo inteiro
    /// (corredor do final, botão, créditos, menu) em vez de recomeçar. O piloto NÃO joga como gente: serve para provar que o
    /// ciclo se completa e para medir a estrutura (ondas, salas), nunca a dificuldade.
    /// </summary>
    public sealed class AutoPlay : MonoBehaviour
    {
        const float RoomMinSeconds = 2.5f;
        /// <summary>No modo lutar: tempo de jogo sem a vida dos inimigos cair antes de o piloto dar um golpe forte (conta como ajuda).</summary>
        public const float StallSeconds = 20f;
        public const string FightArg = "-lr-lutar", CycleArg = "-lr-ciclo";
        static AutoPlay instance;

        float timeScale = 3f;
        float endAt = float.PositiveInfinity;
        float roomStart;
        float nextPoke;
        float nextKill;
        float nextLog;
        int checkedLoad = -1;
        int roomsSeen;
        bool photoTaken;
        int sceneLoads;
        string lastScene = "";
        bool fight, cycle, finalEnded, cycleDone;
        int assists;
        float lastProgress, lastEnemyHealth = -1f, nextSwing, creditsAt = -1f, walkStart = -1f;
        int lastWalkStage = -1;
        float nextPath;
        Vector3 steer;
        UnityEngine.AI.NavMeshPath navPath;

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
            instance.fight = System.Array.IndexOf(args, FightArg) >= 0;
            instance.cycle = System.Array.IndexOf(args, CycleArg) >= 0;
            Debug.Log("[AutoPlay] ligado, timeScale " + instance.timeScale + (instance.fight ? ", lutando" : "") + (instance.cycle ? ", um ciclo só" : ""));
        }

        static AutoPlay Create()
        {
            var go = new GameObject("AutoPlay") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            var ap = go.AddComponent<AutoPlay>();
            SceneManager.sceneLoaded += (s, _) => { ap.roomStart = Time.realtimeSinceStartup; ap.sceneLoads++; ap.nextKill = 0f; ap.lastProgress = Time.time; ap.lastEnemyHealth = -1f; };
            return ap;
        }

        /// <summary>Liga o piloto automático por código (fumaça no Editor).</summary>
        public static AutoPlay Attach(float timeScale, bool fight = false, bool cycle = false)
        {
            if (instance == null) instance = Create();
            instance.timeScale = timeScale;
            instance.fight = fight;
            instance.cycle = cycle;
            return instance;
        }

        /// <summary>Desliga e esquece o piloto (fumaças repetidas no mesmo Editor).</summary>
        public static void Detach()
        {
            if (instance == null) return;
            Destroy(instance.gameObject);
            instance = null;
        }

        /// <summary>No modo <c>ciclo</c>: o ciclo acabou e o jogo voltou ao menu depois dos créditos.</summary>
        public bool CycleDone => cycleDone;
        /// <summary>Quantas vezes o piloto precisou do golpe forte porque a luta não andava (zero = ganhou lutando).</summary>
        public int Assists => assists;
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
                if (cycle && finalEnded)
                {
                    if (!cycleDone)
                    {
                        cycleDone = true;
                        Time.timeScale = 1f;
                        Debug.Log("[AutoPlay] ciclo completo: " + sceneLoads + " cargas de cena, " + assists + " ajudas do piloto.");
                        if (Application.isBatchMode && !Application.isEditor) Application.Quit(0);
                    }
                    return;
                }
                menu.PlayNew(true);
                return;
            }
            var director = FindAnyObjectByType<RoomDirector>();
            var player = FindAnyObjectByType<PlayerController>();
            if (director == null || player == null) return;

            if (Time.realtimeSinceStartup > nextLog)
            {
                nextLog = Time.realtimeSinceStartup + 10f;
                Debug.Log("[AutoPlay] cena " + SceneManager.GetActiveScene().name + " setor " + RunState.Sector + " sala " + RunState.Index + " estado " + director.Status + " arma " + player.WeaponName + " timeScale " + Time.timeScale + " cargas " + sceneLoads);
            }
            var memory = FindAnyObjectByType<MemoryOverlay>();
            if (memory != null && memory.IsShowing)
            {
                memory.Skip();
                return;
            }
            var upgrade = FindAnyObjectByType<UpgradeScreen>();
            if (upgrade != null && upgrade.IsShowing)
            {
                upgrade.Choose(Random.Range(0, upgrade.Offers.Count));
                return;
            }
            if (director.IsFinal)
            {
                if (cycle) RunFinal(director, player);
                else director.RestartCycle();
                return;
            }
            if (director.Status == RoomDirector.Outcome.PlayerDied) return;

            Time.timeScale = timeScale;
            player.Combatant.GodMode = true;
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
            if (!photoTaken && inRoom > 6f && alive.Count > 0)
            {
                // Uma foto da luta no jogo normal (prova de que a lâmina e os bonecos de sempre seguem): só com -lr-auto-foto ARQUIVO.PNG.
                var args = System.Environment.GetCommandLineArgs();
                int at = System.Array.IndexOf(args, "-lr-auto-foto");
                photoTaken = true;
                if (at >= 0 && at + 1 < args.Length) StartCoroutine(Snap(args[at + 1]));
            }
            if (fight)
            {
                FightStep(player, alive);
                return;
            }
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
                e.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, e.transform.forward, 8f, "AutoPlay")); // por trás: o Escudeiro (4.4) barra golpes de frente
                if (alive.Count == 1) roomsSeen++;
            }
        }

        /// <summary>Foto em PPM cru (não pede módulo a mais no jogo).</summary>
        System.Collections.IEnumerator Snap(string path)
        {
            yield return new WaitForEndOfFrame();
            var picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            using (var file = System.IO.File.Create(path))
            {
                var head = System.Text.Encoding.ASCII.GetBytes("P6\n" + Screen.width + " " + Screen.height + "\n255\n");
                file.Write(head, 0, head.Length);
                var pixels = picture.GetPixelData<byte>(0).ToArray();
                int row = Screen.width * 3;
                for (int y = Screen.height - 1; y >= 0; y--) file.Write(pixels, y * row, row);
            }
            Destroy(picture);
        }

        /// <summary>Direção no mundo -> direcional da tela (o inverso de <see cref="CombatMath.CameraRelative"/>).</summary>
        static Vector2 ToScreen(Vector3 world)
        {
            var cam = Camera.main;
            Vector3 f = cam != null ? CombatMath.Flatten(cam.transform.forward) : Vector3.forward;
            if (f == Vector3.zero) f = Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f);
            return new Vector2(Vector3.Dot(world, r), Vector3.Dot(world, f));
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>Modo lutar: vai até o inimigo mais perto e ataca; se a luta emperrar, dá um golpe forte e conta a ajuda.</summary>
        void FightStep(PlayerController player, List<EnemyBrain> alive)
        {
            var reader = player.GetComponent<PlayerInputReader>();
            if (reader == null || alive.Count == 0)
            {
                if (reader != null) reader.Script(Vector2.zero, Vector2.zero);
                lastProgress = Time.time; // sala vazia entre ondas: nada a esperar do piloto
                return;
            }
            EnemyBrain nearest = null;
            float best = float.MaxValue, hp = 0f;
            foreach (var e in alive)
            {
                hp += e.Combatant.Health.Current;
                float d = Flat(e.transform.position - player.transform.position).sqrMagnitude;
                if (d < best) { best = d; nearest = e; }
            }
            if (lastEnemyHealth < 0f || hp < lastEnemyHealth - 0.5f || hp > lastEnemyHealth + 0.5f) lastProgress = Time.time; // vida mudou (ou onda nova)
            lastEnemyHealth = hp;

            Vector3 to = Flat(nearest.transform.position - player.transform.position);
            float dist = to.magnitude;
            var attack = player.Tuning.attack;
            // O golpe alcança a borda do corpo do alvo: sem o raio dele, com punhos o piloto encosta no Guarda (0,85 m) e nunca bate.
            var targetAgent = nearest.GetComponent<UnityEngine.AI.NavMeshAgent>();
            float reach = attack.reach + attack.radius + (targetAgent != null ? targetAgent.radius : 0f);
            Vector2 aim = dist > 0.01f ? ToScreen(to / dist) : Vector2.zero;
            Vector2 walk = aim;
            if (dist > reach * 0.85f)
            {
                // Anda pelo caminho da NavMesh (o jogador não é um agente, mas o mapa é o mesmo): contorna pilhas e pilares.
                if (Time.time >= nextPath)
                {
                    nextPath = Time.time + 0.2f;
                    steer = Vector3.zero;
                    if (navPath == null) navPath = new UnityEngine.AI.NavMeshPath();
                    if (UnityEngine.AI.NavMesh.CalculatePath(player.transform.position, nearest.transform.position, UnityEngine.AI.NavMesh.AllAreas, navPath) && navPath.corners.Length > 1)
                    {
                        var c = Flat(navPath.corners[1] - player.transform.position);
                        if (c.sqrMagnitude > 0.04f) steer = c.normalized;
                    }
                }
                if (steer != Vector3.zero) walk = ToScreen(steer);
            }
            else walk = Vector2.zero;
            reader.Script(walk, aim);
            if (dist <= reach + 0.3f && Time.time >= nextSwing)
            {
                reader.ScriptAttack();
                nextSwing = Time.time + 0.1f;
            }
            if (Time.time - lastProgress > StallSeconds)
            {
                lastProgress = Time.time;
                assists++;
                nearest.Combatant.ReceiveHit(new HitInfo(Team.Player, 100000, nearest.transform.forward, 8f, "AutoPlay"));
                Debug.Log("[AutoPlay] ajuda: a luta não andava (setor " + RunState.Sector + " sala " + RunState.Index + ", " + nearest.name + ")");
            }
        }

        /// <summary>Corredor do final: anda até a esposa, passa as memórias, anda até o botão, aperta, espera os créditos e volta ao menu.</summary>
        void RunFinal(RoomDirector director, PlayerController player)
        {
            Time.timeScale = Time.timeScale == 0f ? 0f : timeScale;
            player.Combatant.GodMode = true;
            var scene = FindAnyObjectByType<FinalScene>();
            var reader = player.GetComponent<PlayerInputReader>();
            if (scene == null || !scene.Active || reader == null) return;
            var stage = scene.Sequence.Stage;
            if (stage != FinalStage.Credits) creditsAt = -1f;
            Transform goal = stage == FinalStage.Corridor ? scene.Room.Wife : stage == FinalStage.Approach ? scene.Room.Button : null;
            if (goal == null) reader.Script(Vector2.zero, Vector2.zero);
            if (stage == FinalStage.Approach && scene.NearButton) { reader.Script(Vector2.zero, Vector2.zero); scene.PressButton(); return; }
            if (goal != null)
            {
                if ((int)stage != lastWalkStage) { lastWalkStage = (int)stage; walkStart = Time.time; }
                Vector3 to = Flat(goal.position - player.transform.position);
                reader.Script(ToScreen(to.normalized), Vector2.zero);
                if (Time.time - walkStart > 25f) // emperrou no caminho: vai de uma vez e avisa
                {
                    Debug.LogWarning("[AutoPlay] emperrado no corredor do final (" + stage + "); teleportado");
                    walkStart = Time.time;
                    var cc = player.GetComponent<CharacterController>();
                    cc.enabled = false;
                    player.transform.position = new Vector3(goal.position.x, player.transform.position.y, goal.position.z) - to.normalized * 0.6f;
                    cc.enabled = true;
                }
            }
            if (stage == FinalStage.Credits)
            {
                if (creditsAt < 0f) creditsAt = Time.unscaledTime;
                if (Time.unscaledTime - creditsAt > 2.5f)
                {
                    finalEnded = true;
                    reader.EndScript();
                    scene.EndCredits();
                }
            }
        }
    }
}
