using LastResort.Combat;
using LastResort.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LastResort.Style
{
    /// <summary>
    /// O filtro falhando: por frações de segundo a cor volta, a imagem racha em faixas e o contorno das sombras
    /// esquenta (o humano aparece por trás). Dispara sozinho de tempos em tempos e com força total quando uma
    /// sombra morre. Só visual: um Volume de pico com peso animado, faixas na interface e um valor global
    /// que o shader das silhuetas lê. Nada é alocado por quadro.
    /// </summary>
    public sealed class FilterGlitch : MonoBehaviour
    {
        static readonly int GlitchId = Shader.PropertyToID("_LR_Falha");
        static readonly int WarmRimId = Shader.PropertyToID("_LR_ContornoQuente");

        [SerializeField] private StyleTuning tuning;
        [Tooltip("Volume com os valores do pico da falha; o peso vai de 0 a 1.")]
        [SerializeField] private Volume peakVolume;
        [Tooltip("Faixas deslocadas sobre a tela (opcional).")]
        [SerializeField] private RawImage bands;

        float startedAt = float.NegativeInfinity;
        float strength;
        float nextIdleAt;
        float nextJitterAt;
        float jitter = 1f;
        Color bandColor = Color.white;

        /// <summary>Força atual da falha (0 = filtro íntegro).</summary>
        public float Current { get; private set; }
        /// <summary>Quantas falhas começaram desde o início da cena (usado pela fumaça).</summary>
        public int Count { get; private set; }

        VolumeProfile peakProfile;

        void Awake()
        {
            Shader.SetGlobalColor(WarmRimId, tuning.rimColorWarm);
            ConfigurePeak();
            ScheduleIdle();
            Apply(0f);
        }

        void OnDestroy()
        {
            // Volume.profile cria uma cópia por cena; sem isto ela vazaria a cada reimpressão da sala.
            if (peakProfile != null) Destroy(peakProfile);
        }

        /// <summary>Copia os valores de pico dos ajustes para o perfil do Volume (uma vez, na carga).</summary>
        void ConfigurePeak()
        {
            if (peakVolume == null) return;
            peakProfile = peakVolume.profile;
            if (peakProfile.TryGet(out ChromaticAberration chromatic)) chromatic.intensity.Override(tuning.chromaticPeak);
            if (peakProfile.TryGet(out LensDistortion lens)) lens.intensity.Override(tuning.lensDistortionPeak);
            if (peakProfile.TryGet(out ColorAdjustments color))
            {
                color.saturation.Override(tuning.saturationPeak);
                color.colorFilter.Override(tuning.warmFlash);
                color.postExposure.Override(tuning.exposurePeak);
            }
        }

        void OnEnable() => Combatant.AnyHit += OnAnyHit;

        void OnDisable()
        {
            Combatant.AnyHit -= OnAnyHit;
            Apply(0f);
        }

        void OnAnyHit(Combatant target, HitResult result)
        {
            if (result.killed && target.Team == Team.Enemy) Trigger(tuning.killGlitchStrength);
        }

        /// <summary>Começa uma falha; uma falha mais forte substitui a que está rodando.</summary>
        public void Trigger(float amount)
        {
            float now = Time.unscaledTime;
            if (now - startedAt < tuning.glitchDuration && amount <= strength) return;
            startedAt = now;
            strength = Mathf.Clamp01(amount);
            Count++;
        }

        void Update()
        {
            float now = Time.unscaledTime;
            if (tuning.idleGlitchInterval.y > 0f && now >= nextIdleAt)
            {
                Trigger(tuning.idleGlitchStrength);
                ScheduleIdle();
            }

            float t = (now - startedAt) / tuning.glitchDuration;
            if (t >= 1f)
            {
                if (Current > 0f) Apply(0f);
                return;
            }

            // Tremido em degraus (não suave): a falha parece sinal ruim, não fade.
            if (now >= nextJitterAt)
            {
                jitter = Random.Range(0.45f, 1f);
                nextJitterAt = now + Random.Range(0.02f, 0.06f);
                if (bands != null)
                    bands.uvRect = new Rect(Random.Range(-0.04f, 0.04f), Random.value, 1f, Random.Range(0.6f, 1.4f));
            }
            Apply(tuning.glitchShape.Evaluate(t) * strength * jitter);
        }

        void Apply(float amount)
        {
            Current = amount;
            if (peakVolume != null) peakVolume.weight = amount;
            Shader.SetGlobalFloat(GlitchId, amount);
            if (bands == null) return;
            bool visible = amount > 0.01f;
            if (bands.enabled != visible) bands.enabled = visible;
            bandColor.a = amount * tuning.bandOpacityPeak;
            bands.color = bandColor;
        }

        void ScheduleIdle()
        {
            var range = tuning.idleGlitchInterval;
            nextIdleAt = Time.unscaledTime + Random.Range(range.x, Mathf.Max(range.x, range.y));
        }
    }
}
