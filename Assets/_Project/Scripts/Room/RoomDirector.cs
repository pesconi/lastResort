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
    /// </summary>
    public sealed class RoomDirector : MonoBehaviour
    {
        public enum Outcome { Fighting, PlayerDied, Cleared }

        [SerializeField] private RoomTuning tuning;
        [SerializeField] private PlayerController player;
        [SerializeField] private EnemyBrain[] enemies;

        int enemiesLeft;
        float restartAt;

        public Outcome Status { get; private set; } = Outcome.Fighting;
        public int EnemiesLeft => enemiesLeft;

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
        }

        void OnDestroy()
        {
            foreach (var enemy in enemies)
                if (enemy != null) enemy.Defeated -= OnEnemyDefeated;
            if (player != null && player.Combatant != null) player.Combatant.Died -= OnPlayerDied;
        }

        void OnEnemyDefeated(EnemyBrain enemy)
        {
            enemy.Defeated -= OnEnemyDefeated;
            enemiesLeft--;
            if (enemiesLeft > 0 || Status != Outcome.Fighting) return;
            Status = Outcome.Cleared;
            RunStats.AddClear();
            restartAt = Time.unscaledTime + tuning.restartAfterClear;
        }

        void OnPlayerDied()
        {
            if (Status != Outcome.Fighting) return;
            Status = Outcome.PlayerDied;
            RunStats.AddDeath();
            restartAt = Time.unscaledTime + tuning.restartAfterDeath;
        }

        void Update()
        {
            if (Status == Outcome.Fighting || Time.unscaledTime < restartAt) return;
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }
    }
}
