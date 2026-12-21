using System.Collections.Generic;
using LastResort.Feedback;
using UnityEngine;

namespace LastResort.Style
{
    /// <summary>
    /// Aparência de uma pessoa sob o filtro (Arte A1): um único número por personagem, <see cref="Filter"/>, de 0 (a pessoa) a 1 (a
    /// sombra), que o shader <c>LastResort/Pessoa</c> lê. Único dono do bloco de propriedades do modelo: traz para ele o aviso de golpe e o
    /// flash de dano que o combate já escreve em <see cref="BodyTint"/>. Só visual.
    /// </summary>
    public sealed class PersonLook : MonoBehaviour
    {
        public const float FadeOutSeconds = 1.2f;
        const float GlowHeight = 0.02f, GlowBehind = 0.95f;

        /// <summary>Todos os modelos vivos na cena (quem decide o filtro percorre esta lista).</summary>
        public static readonly List<PersonLook> All = new List<PersonLook>();

        static readonly int FilterId = Shader.PropertyToID("_Filtro");
        static readonly int WarningId = Shader.PropertyToID("_Aviso");
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int GoneId = Shader.PropertyToID("_Sumir");
        static readonly int EyesId = Shader.PropertyToID("_Olhos");
        static readonly int SeedId = Shader.PropertyToID("_Semente");

        [SerializeField] private Renderer[] renderers = new Renderer[0];
        [Tooltip("Fumaça que se solta da sombra; a quantidade acompanha o filtro.")]
        [SerializeField] private ParticleSystem smoke;
        [SerializeField, Min(0f)] private float smokeRate = 34f;
        [Tooltip("Clareia de leve o chão em volta dos pés para a sombra não sumir nos cantos.")]
        [SerializeField] private Renderer groundGlow;
        [Tooltip("Falso para quem nunca aparece como sombra (o protagonista).")]
        [SerializeField] private bool hasShadow = true;
        [SerializeField, Min(0.05f)] private float changeSeconds = 1.4f;

        Camera view;
        MaterialPropertyBlock block, glowBlock;
        BodyTint tint;
        float filter, target, seed, eyes = 1f;
        float goneAt = float.PositiveInfinity;
        bool dead;

        /// <summary>0 = a pessoa, 1 = a sombra.</summary>
        public float Filter => filter;
        public float Target => target;
        public bool HasShadow => hasShadow;
        /// <summary>Ainda não desenhou nenhum quadro: quem nasce agora já nasce com o filtro certo, sem transição.</summary>
        public bool IsNew { get; private set; } = true;

        /// <summary>O filtro com que nasce quem tem sombra: nem no primeiro quadro ela aparece como pessoa.</summary>
        public static float BirthFilter { get; set; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            BirthFilter = 0f;
        }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            glowBlock = new MaterialPropertyBlock();
            seed = Random.value * 10f;
            if (hasShadow) filter = target = BirthFilter;
            Write();
        }

        /// <summary>De quem vêm o aviso de golpe e o flash de dano.</summary>
        public void Follow(BodyTint source) => tint = source;

        /// <summary>Muda o filtro com a transição suave (dissolução) ou, com <paramref name="instant"/>, na hora.</summary>
        public void SetFilter(float amount, bool instant = false)
        {
            target = Mathf.Clamp01(amount);
            if (instant) filter = target;
        }

        /// <summary>O corpo morreu: os olhos apagam e, passado <paramref name="delay"/>, ele se desfaz.</summary>
        public void FadeOut(float delay)
        {
            dead = true;
            goneAt = Time.time + delay;
        }

        void LateUpdate()
        {
            IsNew = false;
            // Tempo real: a troca do filtro continua mesmo no congelamento do impacto.
            filter = Mathf.MoveTowards(filter, target, Time.unscaledDeltaTime / changeSeconds);
            if (dead) eyes = Mathf.MoveTowards(eyes, 0f, Time.deltaTime / 0.5f);
            PlaceGlow();
            Write();
        }

        /// <summary>O clarão acompanha a câmera, não o corpo: ele cobre o chão que aparece atrás da figura inteira, dos pés à cabeça.</summary>
        void PlaceGlow()
        {
            if (groundGlow == null) return;
            if (view == null) view = Camera.main;
            if (view == null) return;
            Vector3 away = view.transform.forward;
            away.y = 0f;
            away.Normalize();
            Vector3 feet = transform.position;
            groundGlow.transform.SetPositionAndRotation(new Vector3(feet.x, feet.y + GlowHeight, feet.z) + away * (dead ? 0f : GlowBehind),
                Quaternion.LookRotation(Vector3.down, away));
        }

        void Write()
        {
            float gone = Mathf.Clamp01((Time.time - goneAt) / FadeOutSeconds);
            block.SetFloat(FilterId, filter);
            block.SetFloat(GoneId, gone);
            block.SetFloat(EyesId, eyes);
            block.SetFloat(SeedId, seed);
            block.SetFloat(WarningId, tint != null && !dead ? tint.Warning : 0f);
            block.SetColor(FlashId, tint != null && tint.IsFlashing ? tint.FlashColor : Color.clear);
            for (int i = 0; i < renderers.Length; i++) renderers[i].SetPropertyBlock(block);

            float presence = filter * (1f - gone);
            if (groundGlow != null)
            {
                glowBlock.SetFloat(FilterId, dead ? presence * 0.6f : presence);
                groundGlow.SetPropertyBlock(glowBlock);
            }
            if (smoke == null) return;
            var emission = smoke.emission;
            emission.rateOverTimeMultiplier = smokeRate * presence * (dead ? 0.35f : 1f);
        }
    }
}
