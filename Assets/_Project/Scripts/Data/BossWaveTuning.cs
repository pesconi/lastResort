using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Números das ondas de reforços do chefão 1 (fatia 3.7a), um valor por fase (3 fases). Motivo: o primeiro teste
    /// externo achou o chefão fácil e anticlimático perto da última sala (docs/teste-3-6-resultado.md).
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes das ondas do chefão", fileName = "AjustesOndasChefe")]
    public sealed class BossWaveTuning : ScriptableObject
    {
        [Tooltip("Segundos entre começar a fase e a primeira onda dela.")]
        public float[] firstDelayByPhase = { 4f, 2.5f, 2f };
        [Tooltip("Segundos entre ondas da mesma fase.")]
        public float[] intervalByPhase = { 16f, 12f, 9f };
        public int[] chasersByPhase = { 2, 2, 2 };
        public int[] shootersByPhase = { 1, 1, 2 };
        [Tooltip("Civis armados por onda, por fase (chefão 2). Vazio = 0.")]
        public int[] civiliansByPhase = new int[0];
        [Tooltip("Escudeiros por onda, por fase (chefão 2; no máximo 1 por onda). Vazio = 0.")]
        public int[] shieldsByPhase = new int[0];
        [Tooltip("Guardas pesados por onda, por fase (chefão 3). Vazio = 0.")]
        public int[] guardsByPhase = new int[0];
        [Tooltip("Aríetes por onda, por fase (chefão 3). Vazio = 0.")]
        public int[] ramsByPhase = new int[0];
        [Tooltip("Limite de reforços vivos ao mesmo tempo (o chefe não conta).")]
        public int[] maxAliveByPhase = { 3, 4, 5 };
        [Tooltip("Distância mínima do jogador a um ponto de entrada para ele ser usado.")]
        [Min(0f)] public float spawnClearance = 4f;

        public WaveRule[] Rules()
        {
            int count = Mathf.Max(firstDelayByPhase.Length, intervalByPhase.Length, chasersByPhase.Length,
                shootersByPhase.Length, maxAliveByPhase.Length, civiliansByPhase.Length, shieldsByPhase.Length,
                guardsByPhase.Length, ramsByPhase.Length);
            var rules = new WaveRule[count];
            for (int i = 0; i < count; i++)
                rules[i] = new WaveRule
                {
                    firstDelay = At(firstDelayByPhase, i),
                    interval = At(intervalByPhase, i),
                    chasers = Mathf.RoundToInt(At(chasersByPhase, i)),
                    shooters = Mathf.RoundToInt(At(shootersByPhase, i)),
                    maxAlive = Mathf.RoundToInt(At(maxAliveByPhase, i)),
                    civilians = Mathf.RoundToInt(At(civiliansByPhase, i)),
                    shields = Mathf.RoundToInt(At(shieldsByPhase, i)),
                    guards = Mathf.RoundToInt(At(guardsByPhase, i)),
                    rams = Mathf.RoundToInt(At(ramsByPhase, i)),
                };
            return rules;
        }

        static float At(float[] v, int i) => v == null || v.Length == 0 ? 0f : v[Mathf.Min(i, v.Length - 1)];
        static float At(int[] v, int i) => v == null || v.Length == 0 ? 0f : v[Mathf.Min(i, v.Length - 1)];
    }
}
