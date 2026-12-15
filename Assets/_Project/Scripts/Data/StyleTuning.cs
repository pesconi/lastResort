using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Ajustes do visual com o filtro ativo: cor das silhuetas e o efeito do filtro falhando
    /// (lampejo quente e falha de cor breves). Só visual; não mexe no combate.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes de estilo", fileName = "AjustesEstilo")]
    public sealed class StyleTuning : ScriptableObject
    {
        [Header("Silhuetas (contorno de luz)")]
        [Tooltip("Contorno com o filtro íntegro. Aplicado ao material das silhuetas pelo construtor da cena.")]
        [ColorUsage(false, true)] public Color rimColor = new Color(0.55f, 0.85f, 1.3f);
        [Tooltip("Contorno quando o filtro falha (o humano aparece).")]
        [ColorUsage(false, true)] public Color rimColorWarm = new Color(2.4f, 1.1f, 0.45f);
        [Tooltip("O único ponto de brilho de cada sombra. Aplicado pelo construtor da cena.")]
        [ColorUsage(false, true)] public Color eyeColor = new Color(3f, 4.2f, 5f);

        [Header("Filtro falhando")]
        [Tooltip("Duração de uma falha, em segundos reais.")]
        [Min(0.05f)] public float glitchDuration = 0.45f;
        [Tooltip("Intervalo aleatório entre falhas espontâneas (segundos reais). Zero desliga.")]
        public Vector2 idleGlitchInterval = new Vector2(7f, 14f);
        [Range(0f, 1f)] public float idleGlitchStrength = 0.45f;
        [Range(0f, 1f)] public float killGlitchStrength = 1f;
        [Tooltip("Forma da falha ao longo da duração (0..1 no tempo, 0..1 de força).")]
        public AnimationCurve glitchShape = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.08f, 1f), new Keyframe(0.3f, 0.55f),
            new Keyframe(0.45f, 0.9f), new Keyframe(1f, 0f));

        [Header("Pós-processamento no pico da falha")]
        [Range(0f, 1f)] public float chromaticPeak = 1f;
        [Range(-1f, 1f)] public float lensDistortionPeak = -0.25f;
        [Tooltip("Saturação no pico (o normal do filtro é quase sem cor).")]
        [Range(-100f, 100f)] public float saturationPeak = 25f;
        [Tooltip("Lampejo quente: o humano por trás do filtro.")]
        public Color warmFlash = new Color(1f, 0.62f, 0.35f);
        [Range(-2f, 2f)] public float exposurePeak = 0.6f;
        [Tooltip("Faixas horizontais deslocadas na tela (0..1 de opacidade no pico).")]
        [Range(0f, 1f)] public float bandOpacityPeak = 0.55f;
    }
}
