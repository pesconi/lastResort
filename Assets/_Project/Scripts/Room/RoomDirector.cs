using LastResort.Feedback;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastResort.Room
{
    /// <summary>
    /// Fluxo da sala: liga os inimigos ao jogador e reimprime a sala (recarrega a cena)
    /// quando o jogador morre ou quando todos os inimigos caem.
    /// Com uma porta (<see cref="exit"/>), a sala faz parte de um setor: limpa, a porta abre e passar por ela
    /// leva à sala seguinte (na do chefão, ao setor seguinte); morrer começa uma tentativa nova na cápsula (<see cref="RunState"/>).
    /// </summary>
    public sealed class RoomDirector : MonoBehaviour
    {
        public enum Outcome { Fighting, PlayerDied, Cleared, CycleComplete }

        [SerializeField] private RoomTuning tuning;
        [SerializeField] private PlayerController player;
        [SerializeField] private EnemyBrain[] enemies;
        [Tooltip("Porta de saída (opcional). Sem ela, a sala limpa só recarrega, como na etapa 1.")]
        [SerializeField] private RoomExit exit;

        [Tooltip("Ondas da sala (opcional). A sala só é limpa, e a porta só abre, depois da última onda.")]
        [SerializeField] private RoomWaves waves;

        int enemiesLeft;
        float restartAt;
        readonly System.Collections.Generic.List<EnemyBrain> registered = new System.Collections.Generic.List<EnemyBrain>();

        public Outcome Status { get; private set; } = Outcome.Fighting;
        public int EnemiesLeft => enemiesLeft;
        public bool HasExit => exit != null;
        /// <summary>A cena é o corredor do final trágico.</summary>
        public bool IsFinal { get; private set; }
        public RoomExit Exit => exit;

        /// <summary>O último inimigo da sala caiu (não dispara na cápsula, que já começa limpa).</summary>
        public event System.Action Cleared;

        /// <summary>O jogador passou pela porta do chefão do último setor: fim do ciclo (a tela de fim assume).</summary>
        public event System.Action CycleEnded;

        /// <summary>Setor da sala; nulo nas cenas soltas, sem <see cref="RoomLoader"/>.</summary>
        public SectorDefinition Sector { get; private set; }
        /// <summary>Para onde leva a porta do chefão; nulo no último setor.</summary>
        public SectorDefinition NextSector => campaign != null ? campaign.After(Sector) : null;

        SectorCatalog campaign;
        string roomName;

        /// <summary>O que o <see cref="RoomLoader"/> montou (chamado no Awake dele, antes do Start daqui).</summary>
        public void Setup(SectorCatalog sectors, SectorDefinition sector, string room, EnemyBrain[] spawned)
        {
            campaign = sectors;
            Sector = sector;
            roomName = room;
            enemies = spawned;
        }

        /// <summary>Inimigo criado depois da carga (onda seguinte): passa a contar para limpar a sala.</summary>
        public void Register(EnemyBrain enemy)
        {
            if (enemy == null) return;
            enemy.Defeated += OnEnemyDefeated;
            registered.Add(enemy);
            if (!started) return; // nascido antes do Start (onda 1 de setor com mistura): o Start o conta e dá o alvo
            enemy.SetTarget(player.Combatant);
            enemiesLeft++;
        }

        bool started;

        void Start()
        {
            enemiesLeft = 0;
            started = true;
            foreach (var enemy in registered)
            {
                if (enemy == null) continue;
                enemy.SetTarget(player.Combatant);
                enemiesLeft++;
            }
            foreach (var enemy in enemies)
            {
                if (enemy == null) continue;
                enemy.SetTarget(player.Combatant);
                enemy.Defeated += OnEnemyDefeated;
                enemiesLeft++;
            }
            player.Combatant.Died += OnPlayerDied;
            if (exit == null) return;
            if (RunState.HasRun)
            {
                StoryState.RoomEntered(RunState.Depth, RunState.Sequence.Length);
                AttemptLog.EnterRoom(string.IsNullOrEmpty(roomName) ? "sala " + RunState.CurrentRoom : roomName);
                Combatant.AnyHit += OnAnyHit;
            }
            exit.Passed += OnExitPassed;
            if (enemiesLeft == 0)
            {
                // Sala sem inimigos (a cápsula): a porta já começa aberta.
                Status = Outcome.Cleared;
                exit.Open();
            }
        }

        void OnDestroy()
        {
            foreach (var enemy in enemies)
                if (enemy != null) enemy.Defeated -= OnEnemyDefeated;
            foreach (var enemy in registered)
                if (enemy != null) enemy.Defeated -= OnEnemyDefeated;
            if (player != null && player.Combatant != null) player.Combatant.Died -= OnPlayerDied;
            if (exit != null) exit.Passed -= OnExitPassed;
            Combatant.AnyHit -= OnAnyHit;
        }

        void OnAnyHit(Combatant target, HitResult result)
        {
            if (player != null && target == player.Combatant && result.damageDealt > 0) AttemptLog.PlayerHit(result);
        }

        void OnEnemyDefeated(EnemyBrain enemy)
        {
            enemy.Defeated -= OnEnemyDefeated;
            enemiesLeft--;
            if (enemiesLeft > 0 || Status != Outcome.Fighting) return;
            if (waves != null && waves.Advance()) return;
            Status = Outcome.Cleared;
            AudioService.Play(SoundCue.RoomCleared);
            RunStats.AddClear();
            AttemptLog.RoomCleared();
            if (RunState.HasRun && exit != null)
            {
                if (RunState.IsBossRoom) BodyState.BossDefeated();
                else BodyState.RoomCleared();
            }
            if (RunState.IsBossRoom) StoryState.BossDefeated(RunState.Sector);
            Cleared?.Invoke();
            if (exit != null)
            {
                exit.Open();
                return;
            }
            restartAt = Time.unscaledTime + tuning.restartAfterClear;
        }

        void OnPlayerDied()
        {
            if (Status != Outcome.Fighting) return;
            Status = Outcome.PlayerDied;
            RunStats.AddDeath();
            if (exit != null)
            {
                AttemptLog.End(AttemptReport.Death);
                StoryState.AttemptEnded(RunState.Depth, false);
                RunState.Reprint();
            }
            restartAt = Time.unscaledTime + tuning.restartAfterDeath;
        }

        void OnExitPassed()
        {
            if (Status != Outcome.Cleared) return;
            if (RunState.IsBossRoom && RunState.IsLastRoom)
            {
                var next = NextSector;
                if (next != null) EnterSector(next);
                else EndCycle();
                return;
            }
            RunState.Advance(player.Combatant.Health.Current);
            Reload();
        }

        /// <summary>A porta do chefão: a mesma tentativa segue no setor seguinte, com a vida e as melhorias.</summary>
        void EnterSector(SectorDefinition next)
        {
            if (Sector == campaign.First) StoryState.Progress.RecordClearTime(AttemptLog.PlaySeconds);
            StoryState.SectorPassed(next.number);
            RunState.EnterSector(next.Plan, player.Combatant.Health.Current);
            Reload();
        }

        void EndCycle()
        {
            Status = Outcome.CycleComplete;
            var report = AttemptLog.End(AttemptReport.CycleComplete);
            StoryState.AttemptEnded(RunState.Depth, true);
            if (report != null) StoryState.Progress.RecordCycleTime(report.playSeconds);
            CycleEnded?.Invoke();
        }

        /// <summary>Depois do último chefão (e das memórias pendentes): vai ao corredor do final trágico.</summary>
        public void BeginFinal()
        {
            if (Status != Outcome.CycleComplete || RunState.InFinal) return;
            RunState.EnterFinal(player.Combatant.Health.Current);
            Reload();
        }

        /// <summary>Do corredor do final: tentativa nova, de volta à cápsula do primeiro setor (usado pelo piloto automático e pelas fumaças).</summary>
        public void RestartCycle()
        {
            if (!IsFinal) return;
            RunState.Reprint();
            Reload();
        }

        /// <summary>O RoomLoader montou o corredor do final: a sala não tem inimigos, porta nem ondas; só a cena do final age.</summary>
        public void EnterFinalMode()
        {
            if (exit != null) exit.gameObject.SetActive(false);
            exit = null;
            waves = null;
            IsFinal = true;
        }

        /// <summary>Larga a tentativa e volta ao menu (pausa ou tela de fim). Conta como tentativa encerrada se ainda estava em curso.</summary>
        public void QuitToMenu(string menuScene)
        {
            if (exit != null && Status != Outcome.CycleComplete && Status != Outcome.PlayerDied && RunState.HasRun)
            {
                AttemptLog.End(AttemptReport.Abandoned);
                StoryState.AttemptAbandoned();
            }
            RunState.Abandon();
            Persistence.Stop();
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        }

        void Update()
        {
            if (Status == Outcome.Fighting || Time.unscaledTime < restartAt) return;
            if (Status == Outcome.Cleared && exit != null) return;
            if (Status == Outcome.CycleComplete) return;
            Reload();
        }

        void Reload()
        {
            Time.timeScale = 1f;
            // O setor da tentativa pode ter mudado (porta do chefão, reimpressão) e cada setor diz qual é a cena dele.
            var sector = campaign != null ? campaign.Find(RunState.Sector) : null;
            if (sector != null) SceneManager.LoadScene(sector.sceneName);
            else SceneManager.LoadScene(gameObject.scene.buildIndex);
        }
    }
}
