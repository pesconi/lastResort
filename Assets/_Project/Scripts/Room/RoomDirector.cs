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

        int enemiesLeft;
        float restartAt;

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
            if (RunState.HasRun) StoryState.RoomEntered(RunState.Index, RunState.Sequence.Length);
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
            if (player != null && player.Combatant != null) player.Combatant.Died -= OnPlayerDied;
            if (exit != null) exit.Passed -= OnExitPassed;
        }

        void OnEnemyDefeated(EnemyBrain enemy)
        {
            enemy.Defeated -= OnEnemyDefeated;
            enemiesLeft--;
            if (enemiesLeft > 0 || Status != Outcome.Fighting) return;
            Status = Outcome.Cleared;
            RunStats.AddClear();
            if (RunState.IsBossRoom) StoryState.BossDefeated();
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
                StoryState.AttemptEnded(RunState.Index, false);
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
                StoryState.AttemptEnded(RunState.Index, true);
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
