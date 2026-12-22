using System.Collections.Generic;
using LastResort.Feedback;
using UnityEngine;

namespace LastResort.Style
{
    /// <summary>
    /// Aparência de uma pessoa sob o filtro (Arte A1): um único número por personagem, <see cref="Filter"/>, de 0 (a pessoa) a 1 (a
    /// sombra), que o shader <c>LastResort/Pessoa</c> lê. Único dono do bloco de propriedades do modelo: traz para ele o aviso de golpe e o
    /// flash de dano que o combate já escreve em <see cref="BodyTint"/>. O protagonista não tem sombra: nele o filtro só muda como se vê a
    /// mancha da roupa (<see cref="Stain"/>), névoa preta ou sangue. Só visual.
    /// </summary>
    public sealed class PersonLook : MonoBehaviour
    {
        public const float FadeOutSeconds = 1.2f;
        const float ShieldFlashSeconds = 0.15f;
        const string ShieldPiece = "Escudo";
        static readonly Color ShieldFlash = new Color(0.75f, 0.9f, 1f, 0.8f);
        const float GlowHeight = 0.02f, GlowBehind = 0.95f;

        /// <summary>Todos os modelos vivos na cena (quem decide o filtro percorre esta lista).</summary>
        public static readonly List<PersonLook> All = new List<PersonLook>();

        static readonly int FilterId = Shader.PropertyToID("_Filtro");
        static readonly int WarningId = Shader.PropertyToID("_Aviso");
        static readonly int FlashId = Shader.PropertyToID("_Flash");
        static readonly int GoneId = Shader.PropertyToID("_Sumir");
        static readonly int EyesId = Shader.PropertyToID("_Olhos");
        static readonly int StainId = Shader.PropertyToID("_Mancha");
        static readonly int StainFilterId = Shader.PropertyToID("_ManchaFiltro");
        static readonly int StainChannelId = Shader.PropertyToID("_ManchaCanal");
        static readonly int FaceId = Shader.PropertyToID("_Rosto");
        static readonly int SeedId = Shader.PropertyToID("_Semente");

        [SerializeField] private Renderer[] renderers = new Renderer[0];
        [Tooltip("Fumaça que se solta da sombra (ou da mancha, em quem não tem sombra); a quantidade acompanha o filtro.")]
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
        float stain, stainTarget, stainFilter, stainFilterTarget;
        float goneAt = float.PositiveInfinity;
        float shieldFlashUntil = float.NegativeInfinity;
        bool dead, faceShown;

        /// <summary>0 = a pessoa, 1 = a sombra.</summary>
        public float Filter => filter;
        public float Target => target;
        public bool HasShadow => hasShadow;
        /// <summary>Quanto da roupa a mancha tomou, de 0 a 1 (só no protagonista).</summary>
        public float Stain => stain;
        /// <summary>Qual dos desenhos da máscara (canal: 0 a 3) mostra a mancha.</summary>
        public int StainPlace { get; private set; }
        /// <summary>Como a mancha é vista: 1 = névoa preta (com filtro), 0 = sangue. Não muda onde ela está nem quanto cobre.</summary>
        public float StainFilter => stainFilter;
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

        public void SetStain(float amount, bool instant = false)
        {
            stainTarget = Mathf.Clamp01(amount);
            if (instant) stain = stainTarget;
        }

        /// <summary>Escolhe onde a mancha cai: um dos quatro desenhos da máscara (um por canal), na hora.</summary>
        public void SetStainPlace(int channel) => StainPlace = channel & 3;

        /// <summary>Como a mancha é vista: 1 = névoa preta, 0 = sangue.</summary>
        public void SetStainFilter(float amount, bool instant = false)
        {
            stainFilterTarget = Mathf.Clamp01(amount);
            if (instant) stainFilter = stainFilterTarget;
        }

        /// <summary>Lampejo de rosto: a sombra larga só a cabeça e deixa ver a pessoa (o resto do corpo continua sombra).</summary>
        public void ShowFace(bool on) => faceShown = on;
        public bool FaceShown => faceShown;

        /// <summary>O escudo segurou o golpe: só a peça clareia, para o bloqueio não se confundir com dano.</summary>
        public void FlashShield() => shieldFlashUntil = Time.time + ShieldFlashSeconds;

        /// <summary>O escudo está claro agora (conferência).</summary>
        public bool ShieldFlashing => Time.time < shieldFlashUntil;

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
            float step = Time.unscaledDeltaTime / changeSeconds;
            filter = Mathf.MoveTowards(filter, target, step);
            stain = Mathf.MoveTowards(stain, stainTarget, step);
            stainFilter = Mathf.MoveTowards(stainFilter, stainFilterTarget, step);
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
            if (!hasShadow)
            {
                block.SetFloat(StainId, stain);
                block.SetFloat(StainFilterId, stainFilter);
                var channel = Vector4.zero;
                channel[StainPlace] = 1f;
                block.SetVector(StainChannelId, channel);
            }
            block.SetFloat(GoneId, gone);
            block.SetFloat(EyesId, eyes);
            block.SetFloat(FaceId, faceShown && !dead ? 1f : 0f);
            block.SetFloat(SeedId, seed);
            block.SetFloat(WarningId, tint != null && !dead ? tint.Warning : 0f);
            block.SetColor(FlashId, tint != null && tint.IsFlashing ? tint.FlashColor : Color.clear);
            for (int i = 0; i < renderers.Length; i++) renderers[i].SetPropertyBlock(block);
            if (ShieldFlashing && !dead)
            {
                block.SetColor(FlashId, ShieldFlash);
                for (int i = 0; i < renderers.Length; i++)
                    if (renderers[i].name.StartsWith(ShieldPiece, System.StringComparison.Ordinal)) renderers[i].SetPropertyBlock(block);
            }

            float presence = filter * (1f - gone);
            if (groundGlow != null)
            {
                glowBlock.SetFloat(FilterId, dead ? presence * 0.6f : presence);
                groundGlow.SetPropertyBlock(glowBlock);
            }
            if (smoke == null) return;
            var emission = smoke.emission;
            emission.rateOverTimeMultiplier = smokeRate * (hasShadow ? presence : stain * stainFilter * (1f - gone)) * (dead ? 0.35f : 1f);
        }
    }
}
