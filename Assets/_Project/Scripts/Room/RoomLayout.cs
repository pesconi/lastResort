using System;
using System.Collections.Generic;
using System.Linq;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>Um inimigo que a sala já tem na primeira onda, e onde ele aparece.</summary>
    [Serializable]
    public struct EnemySpawn
    {
        public EnemyDefinition enemy;
        public Transform point;
    }

    /// <summary>
    /// Uma sala feita à mão, salva como prefab: os obstáculos e a malha de navegação dela ficam nos filhos; aqui só ficam
    /// os pontos onde cada inimigo aparece. A entrada de um setor é uma sala sem inimigos.
    /// </summary>
    public sealed class RoomLayout : MonoBehaviour
    {
        [SerializeField] private string displayName = "Sala";
        [SerializeField] private EnemySpawn[] spawns = new EnemySpawn[0];
        [SerializeField] private Transform[] bossSpawns = new Transform[0];
        [Tooltip("Pontos por onde entram os reforços do chefão (ondas).")]
        [SerializeField] private Transform[] addSpawns = new Transform[0];

        public string DisplayName => displayName;
        public IReadOnlyList<EnemySpawn> Spawns => spawns;
        public Transform[] BossSpawns => bossSpawns;
        public Transform[] AddSpawns => addSpawns;

        /// <summary>Pontos dos inimigos de um papel, na ordem da sala.</summary>
        public Transform[] PointsOf(EnemyRole role) =>
            spawns.Where(s => s.enemy != null && s.point != null && s.enemy.role == role).Select(s => s.point).ToArray();

        /// <summary>Tipos de inimigo de um papel que a sala tem, sem repetir.</summary>
        public EnemyDefinition[] EnemiesOf(EnemyRole role) =>
            spawns.Where(s => s.enemy != null && s.enemy.role == role).Select(s => s.enemy).Distinct().ToArray();
    }
}
