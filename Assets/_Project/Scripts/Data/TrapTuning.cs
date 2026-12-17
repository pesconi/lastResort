using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Números das placas de armadilha da sala do chefão 1 (3.7d): avisam piscando e depois ferem quem estiver em cima.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Armadilhas", fileName = "AjustesArmadilhas")]
    public sealed class TrapTuning : ScriptableObject
    {
        [Header("Dano")]
        [Min(1)] public int damage = 18;
        [Min(0f)] public float knockback = 3f;

        [Header("Tempos (segundos)")]
        [Tooltip("Placa piscando antes de ferir. É o tempo para sair de cima.")]
        [Min(0.3f)] public float warnSeconds = 1.2f;
        [Tooltip("Placa ferindo (cada um leva um golpe por ativação).")]
        [Min(0.1f)] public float activeSeconds = 0.5f;
        [Tooltip("Parada entre um ciclo e outro, por fase do chefe (fase 1, 2, 3).")]
        public float[] idleSecondsByPhase = { 3.5f, 2.6f, 1.8f };
        [Tooltip("Atraso do primeiro aviso de cada placa, para elas não piscarem juntas.")]
        public float[] firstIdleByPlate = { 2.5f, 3.4f, 4.3f, 5.2f, 6.1f };

        [Header("Forma")]
        [Tooltip("Lado da placa quadrada, em metros.")]
        [Min(0.5f)] public float plateSize = 2.2f;

        [Header("Cores")]
        public Color idleColor = new Color(0.25f, 0.22f, 0.2f);
        public Color warnColor = new Color(1f, 0.55f, 0.1f);
        public Color activeColor = new Color(1f, 0.12f, 0.08f);
        [Tooltip("Brilho da cor no aviso e na ativação.")]
        [Min(0f)] public float glow = 2.5f;

        public float IdleSeconds(int phase)
        {
            if (idleSecondsByPhase == null || idleSecondsByPhase.Length == 0) return 3f;
            return Mathf.Max(0.2f, idleSecondsByPhase[Mathf.Clamp(phase, 0, idleSecondsByPhase.Length - 1)]);
        }

        public float FirstIdle(int plate)
        {
            if (firstIdleByPlate == null || firstIdleByPlate.Length == 0) return 3f;
            return Mathf.Max(0f, firstIdleByPlate[Mathf.Abs(plate) % firstIdleByPlate.Length]);
        }
    }
}
