using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Player;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Cria os reforços do chefão (perseguidores e atiradores) pelos pontos de entrada da arena, em ondas por fase
    /// (<see cref="BossWavePlanner"/>, números em <see cref="BossWaveTuning"/>). Os reforços não contam para limpar a
    /// sala: ao cair o chefe, os que sobraram somem. Fora da sala do chefão não faz nada.
    /// </summary>
    public sealed class BossWaves : MonoBehaviour
    {
        [SerializeField] private BossWaveTuning tuning;
        [SerializeField] private RoomLoader loader;
        [SerializeField] private PlayerController player;

        readonly List<EnemyBrain> adds = new List<EnemyBrain>();
        readonly int[] spawnedByPhase = new int[8];
        BossWavePlanner planner;
        BossWaveTuning tuned;
        BossBrain boss;
        int nextPoint;

        public int Alive => adds.Count;
        public int TotalSpawned { get; private set; }
        public int MaxAliveSeen { get; private set; }
        public int SpawnedInPhase(int phase) => spawnedByPhase[Mathf.Clamp(phase, 0, spawnedByPhase.Length - 1)];
        public bool BossGone { get; private set; }

        void Update()
        {
            if (boss == null)
            {
                if (BossGone || BossBrain.Current == null) return;
                boss = BossBrain.Current;
                tuned = boss.WaveTuning != null ? boss.WaveTuning : tuning;
                planner = new BossWavePlanner(tuned.Rules());
            }

            adds.RemoveAll(a => a == null || a.Combatant.IsDead);
            bool bossAlive = boss.gameObject.activeInHierarchy && !boss.Combatant.IsDead;
            if (!bossAlive)
            {
                if (BossGone) return;
                BossGone = true;
                foreach (var add in adds) if (add != null) Destroy(add.gameObject);
                adds.Clear();
                return;
            }

            var wave = planner.Tick(Time.deltaTime, boss.Phase, adds.Count, true);
            if (wave.Total == 0) return;
            var points = loader.Current != null ? loader.Current.AddSpawns : null;
            if (points == null || points.Length == 0) return;
            for (int i = 0; i < wave.chasers; i++) Spawn(loader.PickTemplate(EnemyRole.Light, i), points, boss.Phase);
            for (int i = 0; i < wave.shooters; i++) Spawn(loader.PickTemplate(EnemyRole.Ranged, i), points, boss.Phase);
            for (int i = 0; i < wave.civilians; i++) Spawn(loader.PickTemplate(EnemyRole.Civilian, i), points, boss.Phase);
            for (int i = 0; i < wave.shields; i++) Spawn(loader.PickTemplate(EnemyRole.Shield, i), points, boss.Phase);
            for (int i = 0; i < wave.guards; i++) Spawn(loader.PickTemplate(EnemyRole.Guard, i), points, boss.Phase);
            for (int i = 0; i < wave.rams; i++) Spawn(loader.PickTemplate(EnemyRole.Heavy, i), points, boss.Phase);
            MaxAliveSeen = Mathf.Max(MaxAliveSeen, adds.Count);
        }

        void Spawn(EnemyBrain template, Transform[] points, int phase)
        {
            if (template == null) return;
            Transform point = PickPoint(points);
            var enemy = Instantiate(template, point.position, point.rotation);
            enemy.name = template.name + " (reforço)";
            enemy.gameObject.SetActive(true);
            enemy.SetTarget(player.Combatant);
            adds.Add(enemy);
            TotalSpawned++;
            spawnedByPhase[Mathf.Clamp(phase, 0, spawnedByPhase.Length - 1)]++;
        }

        /// <summary>Próximo ponto em rodízio que não esteja em cima do jogador; se todos estiverem, o mais longe dele.</summary>
        Transform PickPoint(Transform[] points)
        {
            Vector3 from = player.transform.position;
            Transform farthest = null;
            float best = -1f;
            for (int i = 0; i < points.Length; i++)
            {
                var point = points[(nextPoint + i) % points.Length];
                float d = Flat(point.position - from);
                if (d >= tuned.spawnClearance)
                {
                    nextPoint = (nextPoint + i + 1) % points.Length;
                    return point;
                }
                if (d > best) { best = d; farthest = point; }
            }
            nextPoint = (nextPoint + 1) % points.Length;
            return farthest;
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
