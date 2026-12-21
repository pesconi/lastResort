using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// Cor do corpo em cinza: base, aviso de golpe (telegrafia), flash de dano e morto.
    /// Prioridade: flash &gt; morto &gt; aviso &gt; base. Só escreve no renderer quando a cor muda.
    /// </summary>
    public sealed class BodyTint : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Color baseColor = new Color(0.6f, 0.6f, 0.6f);
        [SerializeField] private Color warningColor = new Color(1f, 0.25f, 0.1f);
        [SerializeField] private Color deadColor = new Color(0.15f, 0.15f, 0.15f);

        MaterialPropertyBlock block;
        Color applied;
        Color flashColor;
        float flashLeft;
        float warning;
        bool dead;

        // Leitura para quem desenha o corpo de outro jeito (Arte A1).
        public float Warning => warning;
        public bool IsFlashing => flashLeft > 0f;
        public Color FlashColor => flashColor;

        void Awake()
        {
            block = new MaterialPropertyBlock();
            Apply(baseColor);
        }

        /// <summary>0 = sem aviso, 1 = golpe prestes a sair.</summary>
        public void SetWarning(float amount) => warning = Mathf.Clamp01(amount);

        public void Flash(Color color, float duration)
        {
            flashColor = color;
            flashLeft = duration;
        }

        public void SetDead() => dead = true;

        void Update()
        {
            // Tempo real: o flash aparece mesmo durante o congelamento do impacto.
            if (flashLeft > 0f) flashLeft -= Time.unscaledDeltaTime;
            Color target = flashLeft > 0f ? flashColor
                : dead ? deadColor
                : Color.Lerp(baseColor, warningColor, warning * warning);
            if (target != applied) Apply(target);
        }

        void Apply(Color color)
        {
            applied = color;
            block.SetColor(BaseColorId, color);
            for (int i = 0; i < renderers.Length; i++) renderers[i].SetPropertyBlock(block);
        }
    }
}
