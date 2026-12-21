using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Apresentação do número de dano na tela (4.11b): entrada com "pop", subida curta que desacelera e saída com fade.
    /// Asset <c>Dados/Resources/AjustesNumerosDano</c>; só exibição, nenhum número de combate passa por aqui.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Ajustes dos números de dano", fileName = "AjustesNumerosDano")]
    public sealed class DamageNumberTuning : ScriptableObject
    {
        public const string ResourceName = "AjustesNumerosDano";
        static DamageNumberTuning fallback, loaded;

        public static DamageNumberTuning Default => fallback != null ? fallback : (fallback = CreateInstance<DamageNumberTuning>());

        /// <summary>O asset em Resources, ou os valores padrão se ele faltar.</summary>
        public static DamageNumberTuning Current
        {
            get
            {
                if (loaded == null) loaded = Resources.Load<DamageNumberTuning>(ResourceName);
                return loaded != null ? loaded : Default;
            }
        }

        [Header("Vida do número (segundos, do nascimento ao sumiço)")]
        [Min(0.2f)] public float lifeNormal = 0.5f;
        [Min(0.2f)] public float lifeHigh = 0.6f;
        [Min(0.2f)] public float lifeFusion = 0.6f;
        [Min(0.2f)] public float lifeHeal = 0.55f;

        [Header("Entrada (pop): começa pequeno, passa do tamanho final e assenta")]
        [Tooltip("Tamanho no nascimento, em fração do tamanho final.")] [Range(0.2f, 1f)] public float popStart = 0.6f;
        [Tooltip("Pico do pop no dano comum.")] [Range(1f, 2.5f)] public float popPeakNormal = 1.25f;
        [Tooltip("Pico do pop no dano alto.")] [Range(1f, 2.5f)] public float popPeakHigh = 1.55f;
        [Tooltip("Pico do pop na fusão.")] [Range(1f, 2.5f)] public float popPeakFusion = 1.7f;
        [Tooltip("Segundos do nascimento até assentar no tamanho final.")] [Min(0.04f)] public float popTime = 0.12f;
        [Tooltip("Fração do pop gasta subindo até o pico (o resto é a volta ao tamanho final).")] [Range(0.2f, 0.8f)] public float popRiseShare = 0.5f;

        [Header("Brilho curto no dano alto e na fusão")]
        [Tooltip("Quanto o número nasce misturado com branco (0 = sem brilho).")] [Range(0f, 1f)] public float flashMix = 0.8f;
        [Min(0.01f)] public float flashTime = 0.1f;

        [Header("Movimento (ease-out: sobe rápido no começo e desacelera)")]
        [Tooltip("Nasce abaixo do ponto da cabeça, junto ao peito, em metros.")] [Min(0f)] public float spawnBelowHead = 0.5f;
        [Tooltip("Tamanho aproximado da cabeça do personagem, em metros.")] [Min(0.05f)] public float headSize = 0.3f;
        [Tooltip("Quanto sobe no total, em cabeças.")] [Min(0f)] public float riseHeads = 0.65f;
        [Tooltip("Impulso inicial para o lado oposto ao golpe, em metros (também desacelera).")] [Min(0f)] public float kickMeters = 0.28f;

        [Header("Saída")]
        [Tooltip("Segundos finais em que o número some (fade) e encolhe.")] [Min(0.02f)] public float fadeTime = 0.15f;
        [Tooltip("Tamanho no fim, em fração do tamanho final.")] [Range(0.3f, 1f)] public float endScale = 0.8f;

        [Header("Vários números no mesmo corpo")]
        [Tooltip("Cada número seguido sobe um degrau (pixels a 1080p) para não cobrir o anterior.")] [Min(0f)] public float pileStepPixels = 38f;
        [Tooltip("Espalhamento aleatório (pixels a 1080p).")] [Min(0f)] public float jitterPixels = 18f;
    }
}
