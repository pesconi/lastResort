using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Sensação de impacto: congelamento curto, tremor de câmera e flash de cor.</summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes de impacto", fileName = "AjustesImpacto")]
    public sealed class FeedbackTuning : ScriptableObject
    {
        [Header("Congelamento (hit stop), em segundos reais")]
        [Min(0f)] public float hitStopDealt = 0.06f;
        [Min(0f)] public float hitStopKill = 0.12f;
        [Min(0f)] public float hitStopTaken = 0.1f;

        [Header("Tremor de câmera")]
        [Min(0f)] public float shakeDealt = 0.12f;
        [Min(0f)] public float shakeKill = 0.25f;
        [Min(0f)] public float shakeTaken = 0.35f;
        [Min(0.01f)] public float shakeDuration = 0.18f;

        [Header("Flash de dano")]
        public Color flashColor = Color.white;
        [Min(0f)] public float flashDuration = 0.1f;
    }
}
