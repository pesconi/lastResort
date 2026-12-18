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
    /// leva à sala seguinte; morrer começa uma tentativa nova na cápsula (<see cref="RunState"/>).
    /// </summary>
    public sealed class RoomDirector : MonoBehaviour
    {
        public enum Outcome { Fighting, PlayerDied, Cleared, SectorComplete }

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
        public RoomExit Exit => exit;

        /// <summary>O último inimigo da sala caiu (não dispara na cápsula, que já começa limpa).</summary>
        public event System.Action Cleared;

        /// <summary>O jogador passou pela porta da sala do chefão vencido: fim do setor (a tela de fim assume).</summary>
        public event System.Action SectorEnded;

        /// <summary>Inimigos criados na carga da sala (chamar antes do Start).</summary>
        public void SetEnemies(EnemyBrain[] list) => enemies = list;

        /// <summary>Inimigo criado depois da carga (onda seguinte): passa a contar para limpar a sala.</summary>
        public void Register(EnemyBrain enemy)
        {
            if (enemy == null) return;
            enemy.SetTarget(player.Combatant);
            enemy.Defeated += OnEnemyDefeated;
            registered.Add(enemy);
            enemiesLeft++;
        }

        void Start()
        {
            enemiesLeft = 0;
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
                StoryState.RoomEntered(new CycleDepth(1, RunState.Index), RunState.Sequence.Length);
                var loader = FindAnyObjectByType<RoomLoader>();
                AttemptLog.EnterRoom(loader != null && loader.Current != null ? loader.Current.DisplayName : "sala " + RunState.CurrentRoom);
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
            if (RunState.IsBossRoom) StoryState.BossDefeated(1);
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
                StoryState.AttemptEnded(new CycleDepth(1, RunState.Index), false);
                RunState.Reprint();
            }
            restartAt = Time.unscaledTime + tuning.restartAfterDeath;
        }

        void OnExitPassed()
        {
            if (Status != Outcome.Cleared) return;
            if (RunState.IsBossRoom && RunState.IsLastRoom)
            {
                // A porta do setor 2 fica para a etapa 4: por ora, fim do setor e recomeço.
                Status = Outcome.SectorComplete;
                var report = AttemptLog.End(AttemptReport.SectorComplete);
                StoryState.AttemptEnded(new CycleDepth(1, RunState.Index), true);
                if (report != null) StoryState.Progress.RecordClearTime(report.playSeconds);
                SectorEnded?.Invoke();
                return;
            }
            RunState.Advance(player.Combatant.Health.Current);
            Reload();
        }

        /// <summary>Depois do fim do setor: tentativa nova, de volta à cápsula.</summary>
        public void RestartSector()
        {
            if (Status != Outcome.SectorComplete) return;
            RunState.Reprint();
            Reload();
        }

        /// <summary>Larga a tentativa e volta ao menu (pausa ou tela de fim). Conta como tentativa encerrada se ainda estava em curso.</summary>
        public void QuitToMenu(string menuScene)
        {
            if (exit != null && Status != Outcome.SectorComplete && Status != Outcome.PlayerDied && RunState.HasRun)
                AttemptLog.End(AttemptReport.Abandoned);
            RunState.Abandon();
            Persistence.Stop();
            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        }

        void Update()
        {
            if (Status == Outcome.Fighting || Time.unscaledTime < restartAt) return;
            if (Status == Outcome.Cleared && exit != null) return;
            if (Status == Outcome.SectorComplete) return;
            Reload();
        }

        void Reload()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }
    }
}
