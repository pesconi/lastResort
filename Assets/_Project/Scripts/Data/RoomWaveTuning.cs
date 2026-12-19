using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Números das ondas das salas de combate (fatia 3.7b). Motivo: no primeiro teste externo o setor foi vencido em
    /// 166,6 s, cerca de 18 s por sala (docs/teste-3-6-resultado.md); a meta é cerca de 60 s por sala e 8 a 12 min
    /// por setor, com a sala mais densa (direção do dono em 2026-12-17). 2 ondas somam cerca de 40 s por sala, 3 ondas cerca de 60 s.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes das ondas das salas", fileName = "AjustesOndasSala")]
    public sealed class RoomWaveTuning : ScriptableObject
    {
        [Min(1)] public int minWaves = 2;
        [Min(1)] public int maxWaves = 3;
        [Tooltip("Sala com até este número de inimigos ganha +1 na primeira onda.")]
        [Min(0)] public int sparseMaxEnemies = 3;
        [Tooltip("Tamanho das ondas 2 e 3 em relação ao total original da sala.")]
        public float[] waveScale = { 0.8f, 1f };
        [Tooltip("Mais atiradores nas ondas seguintes (fração somada à da sala).")]
        [Range(0f, 1f)] public float shooterBias = 0.15f;
        [Min(1)] public int minWaveSize = 2;
        [Min(1)] public int maxPerWave = 6;
        [Tooltip("Aríetes por onda (só entram em salas que já têm aríete).")]
        [Min(0)] public int maxRamsPerWave = 1;
        [Header("Soldador (3.7f)")]
        [Tooltip("Primeira sala do setor (contando a cápsula como 0) em que o Soldador pode entrar.")]
        [Min(0)] public int welderMinRoom = 3;
        [Tooltip("Chance de uma sala elegível ter Soldador (1 por onda, da segunda em diante).")]
        [Range(0f, 1f)] public float welderRoomChance = 0.5f;
        [Tooltip("Segundos entre cair o último da onda e entrar a seguinte.")]
        [Min(0f)] public float waveDelay = 1.5f;
        [Tooltip("Distância mínima do jogador a um ponto de entrada para ele ser usado.")]
        [Min(0f)] public float spawnClearance = 4.5f;

        public RoomWaveRules Rules() => new RoomWaveRules
        {
            minWaves = minWaves, maxWaves = Mathf.Max(minWaves, maxWaves), sparseMaxEnemies = sparseMaxEnemies,
            waveScale = waveScale, shooterBias = shooterBias, minWaveSize = minWaveSize, maxPerWave = maxPerWave,
            maxRamsPerWave = maxRamsPerWave, welderMinRoom = welderMinRoom, welderRoomChance = welderRoomChance,
        };
    }
}
