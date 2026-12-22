using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Ondas da sala de combate (fatia 3.7b): a primeira onda é a sala como o <see cref="RoomLoader"/> a monta (mais 1
    /// inimigo nas salas mais vazias); quando a onda cai, entra a seguinte pelos mesmos pontos de inimigo da sala,
    /// e a porta só abre depois da última (o <see cref="RoomDirector"/> pergunta antes de limpar a sala).
    /// Fora de combate (cápsula, chefão) não faz nada.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class RoomWaves : MonoBehaviour
    {
        [SerializeField] private RoomWaveTuning tuning;
        [SerializeField] private RoomLoader loader;
        [SerializeField] private RoomDirector director;
        [SerializeField] private PlayerController player;

        List<RoomWave> plan = new List<RoomWave>();
        Transform[] points = new Transform[0];
        int current;       // onda em curso (0 = primeira)
        int nextPoint;
        float spawnAt = -1f;

        public int TotalWaves => plan.Count;
        /// <summary>Onda em curso, de 1 a <see cref="TotalWaves"/>; 0 se a sala não tem ondas.</summary>
        public int CurrentWave => plan.Count == 0 ? 0 : current + 1;
        public bool HasPending => plan.Count > 0 && current + 1 < plan.Count;
        public IReadOnlyList<RoomWave> Plan => plan;
        public int ExtraSpawned { get; private set; }

        // Awake (não Start): o diretor conta no Start dele os inimigos que já nasceram, e a onda 1 de um setor com mistura nasce aqui.
        void Awake()
        {
            var layout = loader.Current;
            if (layout == null) return;
            // O plano conta por papel: leve = perseguidores, de longe = atiradores, pesado = aríetes.
            var light = layout.PointsOf(EnemyRole.Light);
            var ranged = layout.PointsOf(EnemyRole.Ranged);
            var heavy = layout.PointsOf(EnemyRole.Heavy);
            points = light.Concat(ranged).Concat(heavy).ToArray();
            if (points.Length == 0) return;

            var rules = tuning.Rules();
            rules.welderForced = TestStart.Active && TestStart.Mode == TestStartMode.Welder;
            bool welderAllowed = loader.Sector != null && loader.Sector.enemies.Any(e => e != null && e.role == EnemyRole.Welder);
            int seed = RunState.HasRun ? RunState.Seed : 0;
            var mix = loader.Sector != null ? loader.Mix : default;
            plan = RoomWavePlanner.Plan(light.Length, ranged.Length, heavy.Length, seed, RunState.Index, rules, welderAllowed, mix);
            if (plan.Count == 0) return;
            if (RoomLoader.ArtTest && !ArtProof.OnlyCivilians) // atalho -lr-teste arte: os oito com modelo novo, em rodízio de três salas
                plan = ArtWaves(RunState.Index);
            else if (RoomLoader.ArtTest) // conferência da A1: só Civis
                plan = new List<RoomWave> { new RoomWave(0, 0, 0, 0, 0, 0, 3), new RoomWave(0, 0, 0, 0, 0, 0, 4) };
            else if (RoomLoader.GuardTest) // atalho -lr-teste guarda: o Guarda e os companheiros dele, em duas ondas
                plan = new List<RoomWave> { new RoomWave(1, 0, 1, 0, 0, 0, 2, 1), new RoomWave(1, 0, 0, 0, 0, 0, 2, 1) };
            else if (RoomLoader.NewEnemiesTest) // atalho de teste: os três inimigos novos e um atirador por trás do escudo, em toda onda
                plan = new List<RoomWave> { new RoomWave(0, 1, 0, 0, 1, 1, 1), new RoomWave(0, 1, 0, 0, 1, 1, 1) };

            // Com a mistura do setor a sala original não gerou ninguém: a onda 1 nasce inteira daqui. Senão, só o que ela
            // tem além da sala original (o +1 das salas vazias) entra já na carga.
            if (loader.PlannerOwnsFirstWave) SpawnWave(plan[0]);
            else SpawnGroup(plan[0].chasers - light.Length, plan[0].shooters - ranged.Length, plan[0].rams - heavy.Length, plan[0].welders);
        }

        /// <summary>As ondas do atalho de arte: três salas diferentes, que se repetem, para os oito tipos aparecerem logo.</summary>
        static List<RoomWave> ArtWaves(int room)
        {
            switch ((Mathf.Max(room, 1) - 1) % 3)
            {
                case 1: return new List<RoomWave> { new RoomWave(0, 0, 0, 0, 1, 1, 1), new RoomWave(1, 0, 0, 0, 0, 1, 1, 1) };
                case 2: return new List<RoomWave> { new RoomWave(1, 1, 0, 0, 1, 0, 1), new RoomWave(0, 0, 0, 1, 1, 0, 1, 1) };
                default: return new List<RoomWave> { new RoomWave(1, 1, 0, 1, 0, 0, 1), new RoomWave(1, 1, 1, 1, 0, 0, 1) };
            }
        }

        void Start()
        {
            if (plan.Count > 0) AttemptLog.RoomWaves(plan.Count);
        }

        /// <summary>Chamado pelo diretor quando a onda em curso acabou. Verdadeiro se há onda a vir (a sala ainda não está limpa).</summary>
        public bool Advance()
        {
            if (!HasPending) return false;
            current++;
            spawnAt = Time.time + tuning.waveDelay;
            return true;
        }

        /// <summary>Cancela as ondas que faltam (usado só por testes que limpam a sala de uma vez).</summary>
        public void SkipRemaining()
        {
            current = Mathf.Max(current, plan.Count - 1);
            spawnAt = -1f;
        }

        void Update()
        {
            if (spawnAt < 0f || Time.time < spawnAt) return;
            spawnAt = -1f;
            var wave = plan[current];
            SpawnWave(wave);
        }

        void SpawnWave(RoomWave wave)
        {
            SpawnGroup(wave.chasers, wave.shooters, wave.rams, wave.welders);
            for (int i = 0; i < wave.shields; i++) Spawn(loader.PickTemplate(EnemyRole.Shield, i));
            for (int i = 0; i < wave.civilians; i++) Spawn(loader.PickTemplate(EnemyRole.Civilian, i));
            for (int i = 0; i < wave.guards; i++) Spawn(loader.PickTemplate(EnemyRole.Guard, i));
            for (int i = 0; i < wave.swarms; i++) SpawnSwarm(i);
        }

        /// <summary>Um bando de Corredor: tamanho sorteado (de forma determinista) entre o mínimo e o máximo do setor.</summary>
        void SpawnSwarm(int index)
        {
            var mix = loader.Mix;
            var rng = new System.Random(unchecked((RunState.HasRun ? RunState.Seed : 0) * 911 + RunState.Index * 57 + CurrentWave * 13 + index));
            int size = rng.Next(mix.swarmSizeMin, Mathf.Max(mix.swarmSizeMin, mix.swarmSizeMax) + 1);
            var template = loader.PickTemplate(EnemyRole.Swarm, index);
            var group = new SwarmGroup(template != null ? template.SwarmMaxAttackers : 2);
            for (int i = 0; i < size; i++)
                if (Spawn(template) is RunnerEnemy runner) runner.JoinSwarm(group);
        }

        void SpawnGroup(int chasers, int shooters, int rams, int welders)
        {
            // A vez é a posição no grupo: com mais de um tipo do mesmo papel, a onda os mistura.
            for (int i = 0; i < chasers; i++) Spawn(loader.PickTemplate(EnemyRole.Light, i));
            for (int i = 0; i < shooters; i++) Spawn(loader.PickTemplate(EnemyRole.Ranged, i));
            for (int i = 0; i < rams; i++) Spawn(loader.PickTemplate(EnemyRole.Heavy, i));
            for (int i = 0; i < welders; i++) Spawn(loader.PickTemplate(EnemyRole.Welder, i));
        }

        EnemyBrain Spawn(EnemyBrain template)
        {
            if (template == null) return null;
            var point = PickPoint();
            var enemy = Instantiate(template, point.position, point.rotation);
            enemy.name = template.name + " (onda " + CurrentWave + ")";
            enemy.gameObject.SetActive(true);
            director.Register(enemy);
            ExtraSpawned++;
            return enemy;
        }

        /// <summary>Próximo ponto em rodízio que não esteja em cima do jogador; se todos estiverem, o mais longe dele.</summary>
        Transform PickPoint()
        {
            Vector3 from = player.transform.position;
            Transform farthest = null;
            float best = -1f;
            for (int i = 0; i < points.Length; i++)
            {
                var point = points[(nextPoint + i) % points.Length];
                float d = new Vector2(point.position.x - from.x, point.position.z - from.z).magnitude;
                if (d >= tuning.spawnClearance)
                {
                    nextPoint = (nextPoint + i + 1) % points.Length;
                    return point;
                }
                if (d > best) { best = d; farthest = point; }
            }
            nextPoint = (nextPoint + 1) % points.Length;
            return farthest;
        }
    }
}
