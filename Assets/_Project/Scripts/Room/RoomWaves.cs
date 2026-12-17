using System.Collections.Generic;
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
        int baseChasers, baseShooters, baseRams;

        public int TotalWaves => plan.Count;
        /// <summary>Onda em curso, de 1 a <see cref="TotalWaves"/>; 0 se a sala não tem ondas.</summary>
        public int CurrentWave => plan.Count == 0 ? 0 : current + 1;
        public bool HasPending => plan.Count > 0 && current + 1 < plan.Count;
        public IReadOnlyList<RoomWave> Plan => plan;
        public int ExtraSpawned { get; private set; }

        void Start()
        {
            var layout = loader.Current;
            if (layout == null) return;
            baseChasers = Count(layout.ChaserSpawns);
            baseShooters = Count(layout.ShooterSpawns);
            baseRams = Count(layout.RamSpawns);
            var all = new List<Transform>();
            AddPoints(all, layout.ChaserSpawns);
            AddPoints(all, layout.ShooterSpawns);
            AddPoints(all, layout.RamSpawns);
            points = all.ToArray();
            if (points.Length == 0) return;

            plan = RoomWavePlanner.Plan(baseChasers, baseShooters, baseRams, RunState.HasRun ? RunState.Seed : 0, RunState.Index, tuning.Rules());
            if (plan.Count == 0) return;
            AttemptLog.RoomWaves(plan.Count);

            // O que a onda 1 tem além da sala original (o +1 das salas vazias) entra já na carga.
            SpawnGroup(plan[0].chasers - baseChasers, plan[0].shooters - baseShooters, plan[0].rams - baseRams);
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
            SpawnGroup(wave.chasers, wave.shooters, wave.rams);
        }

        void SpawnGroup(int chasers, int shooters, int rams)
        {
            for (int i = 0; i < chasers; i++) Spawn(loader.ChaserTemplate);
            for (int i = 0; i < shooters; i++) Spawn(loader.ShooterTemplate);
            for (int i = 0; i < rams; i++) Spawn(loader.RamTemplate);
        }

        void Spawn(EnemyBrain template)
        {
            if (template == null) return;
            var point = PickPoint();
            var enemy = Instantiate(template, point.position, point.rotation);
            enemy.name = template.name + " (onda " + CurrentWave + ")";
            enemy.gameObject.SetActive(true);
            director.Register(enemy);
            ExtraSpawned++;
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

        static int Count(Transform[] t) => t == null ? 0 : System.Array.FindAll(t, x => x != null).Length;

        static void AddPoints(List<Transform> into, Transform[] t)
        {
            if (t == null) return;
            foreach (var p in t) if (p != null) into.Add(p);
        }
    }
}
