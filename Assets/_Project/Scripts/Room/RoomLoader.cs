using System.Collections.Generic;
using LastResort.Enemies;
using LastResort.Player;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Monta a sala da vez a cada carga da cena do setor: liga só o layout sorteado (com a malha de navegação
    /// dele), cria os inimigos a partir dos moldes e devolve ao jogador a vida trazida da sala anterior.
    /// O índice 0 de <see cref="layouts"/> é a cápsula de impressão; com chefão, o último é a sala dele.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class RoomLoader : MonoBehaviour
    {
        [SerializeField] private RoomDirector director;
        [SerializeField] private PlayerController player;
        [SerializeField] private RoomLayout[] layouts = new RoomLayout[0];
        [Tooltip("Moldes inativos na cena; cada sala clona quantos precisar.")]
        [SerializeField] private EnemyBrain chaserTemplate;
        [SerializeField] private EnemyBrain shooterTemplate;
        [SerializeField] private EnemyBrain ramTemplate;
        [Tooltip("Molde do chefão (opcional). Com ele, o último layout é a sala do chefão, sempre a última do setor.")]
        [SerializeField] private EnemyBrain bossTemplate;

        public RoomLayout Current { get; private set; }
        public EnemyBrain ChaserTemplate => chaserTemplate;
        public EnemyBrain ShooterTemplate => shooterTemplate;
        public EnemyBrain RamTemplate => ramTemplate;

        void Awake()
        {
            if (bossTemplate != null) RunState.Ensure(layouts.Length - 2, layouts.Length - 1);
            else RunState.Ensure(layouts.Length - 1);
            int room = Mathf.Clamp(RunState.CurrentRoom, 0, layouts.Length - 1);
            for (int i = 0; i < layouts.Length; i++) layouts[i].gameObject.SetActive(i == room);
            Current = layouts[room];

            var enemies = new List<EnemyBrain>();
            Spawn(chaserTemplate, Current.ChaserSpawns, enemies);
            Spawn(shooterTemplate, Current.ShooterSpawns, enemies);
            Spawn(ramTemplate, Current.RamSpawns, enemies);
            Spawn(bossTemplate, Current.BossSpawns, enemies);
            director.SetEnemies(enemies.ToArray());
        }

        void Start()
        {
            // As melhorias da tentativa valem em toda sala; a vida levada entra depois, já com o máximo novo.
            if (RunState.Upgrades.Count > 0) player.ApplyUpgrades(RunState.Upgrades);
            if (RunState.CarriedHealth > 0) player.Combatant.Health.SetCurrent(RunState.CarriedHealth);
        }

        static void Spawn(EnemyBrain template, Transform[] points, List<EnemyBrain> into)
        {
            if (template == null) return;
            foreach (var point in points)
            {
                if (point == null) continue;
                var enemy = Instantiate(template, point.position, point.rotation);
                enemy.name = template.name;
                enemy.gameObject.SetActive(true);
                into.Add(enemy);
            }
        }
    }
}
