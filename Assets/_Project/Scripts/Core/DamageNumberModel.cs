using System;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>De quem é o número: dano que o jogador tomou, dano que ele causou, ou cura.</summary>
    public enum NumberKind { Taken, Dealt, Heal }

    /// <summary>
    /// Em que camada do alvo o dano entrou. Hoje só existe a vida; a armadura dos inimigos (4.12) vai usar
    /// <see cref="Armor"/> sem mexer no resto da exibição (o estilo já existe).
    /// </summary>
    public enum NumberLayer { Life, Armor }

    /// <summary>Peso visual do número: comum, dano alto, ou efeito de fusão (dourado).</summary>
    public enum NumberTier { Normal, High, Fusion }

    /// <summary>Como um número é desenhado (puro: testável sem cena).</summary>
    public readonly struct NumberStyle
    {
        public readonly Color color;
        /// <summary>Multiplica o tamanho base da fonte.</summary>
        public readonly float scale;
        public readonly float duration;
        /// <summary>Pico do pop de entrada, em fração do tamanho final.</summary>
        public readonly float popPeak;
        /// <summary>Se o número nasce com um brilho curto (dano alto e fusão).</summary>
        public readonly bool flash;

        public NumberStyle(Color color, float scale, float duration, float popPeak, bool flash)
        {
            this.color = color;
            this.scale = scale;
            this.duration = duration;
            this.popPeak = popPeak;
            this.flash = flash;
        }
    }

    /// <summary>
    /// Regras do número de dano na tela (4.11): arredondamento, texto, peso, estilo, espalhamento e o teto de números
    /// vivos. Só exibição: nenhum número de combate passa por aqui nem muda.
    /// </summary>
    public static class DamageNumberModel
    {
        /// <summary>Números vivos ao mesmo tempo; o mais antigo cede o lugar ao novo.</summary>
        public const int MaxAlive = 28;
        /// <summary>Dano tomado a partir do qual o número fica maior (Aríete 56, salto do Guarda, golpes de chefão).</summary>
        public const int HighTaken = 40;
        /// <summary>Dano causado a partir do qual o número fica maior (o golpe base é 25; Corrida e melhorias passam disso).</summary>
        public const int HighDealt = 36;

        /// <summary>Inteiro mais próximo; meio ponto sobe. Houve dano (valor &gt; 0) nunca vira 0: no mínimo 1.</summary>
        public static int Round(float value)
        {
            if (float.IsNaN(value) || value <= 0f) return 0;
            int rounded = (int)Math.Round(value, MidpointRounding.AwayFromZero);
            return rounded < 1 ? 1 : rounded;
        }

        public static string Text(NumberKind kind, int amount) =>
            kind == NumberKind.Heal ? "+" + amount : amount.ToString();

        public static NumberTier Tier(NumberKind kind, int amount, bool fusion)
        {
            if (kind == NumberKind.Dealt && fusion) return NumberTier.Fusion;
            if (kind == NumberKind.Taken && amount >= HighTaken) return NumberTier.High;
            if (kind == NumberKind.Dealt && amount >= HighDealt) return NumberTier.High;
            return NumberTier.Normal;
        }

        public static bool ShouldShow(NumberKind kind, bool showTaken, bool showDealt) =>
            kind == NumberKind.Taken ? showTaken : kind == NumberKind.Dealt ? showDealt : showTaken;

        static readonly Color TakenColor = new Color(1f, 0.3f, 0.26f);
        static readonly Color TakenHigh = new Color(1f, 0.16f, 0.12f);
        static readonly Color DealtColor = new Color(0.96f, 0.97f, 1f);
        static readonly Color DealtHigh = new Color(1f, 0.93f, 0.55f);
        static readonly Color ArmorColor = new Color(0.62f, 0.76f, 0.9f);
        static readonly Color ArmorHigh = new Color(0.8f, 0.9f, 1f);
        static readonly Color FusionGold = new Color(1f, 0.79f, 0.3f);
        static readonly Color HealColor = new Color(0.36f, 0.95f, 0.58f);

        public static NumberStyle Style(NumberKind kind, NumberLayer layer, NumberTier tier, DamageNumberTuning t = null)
        {
            t = t != null ? t : DamageNumberTuning.Default;
            bool high = tier != NumberTier.Normal;
            float peak = tier == NumberTier.Fusion ? t.popPeakFusion : high ? t.popPeakHigh : t.popPeakNormal;
            switch (kind)
            {
                case NumberKind.Heal:
                    return new NumberStyle(HealColor, 1f, t.lifeHeal, t.popPeakNormal, false);
                case NumberKind.Taken:
                    return new NumberStyle(high ? TakenHigh : TakenColor, high ? 1.6f : 1.15f, high ? t.lifeHigh : t.lifeNormal, peak, high);
                default:
                    if (tier == NumberTier.Fusion) return new NumberStyle(FusionGold, 1.5f, t.lifeFusion, peak, true);
                    if (layer == NumberLayer.Armor)
                        return new NumberStyle(high ? ArmorHigh : ArmorColor, high ? 1.6f : 1f, high ? t.lifeHigh : t.lifeNormal, peak, high);
                    return new NumberStyle(high ? DealtHigh : DealtColor, high ? 1.6f : 1f, high ? t.lifeHigh : t.lifeNormal, peak, high);
            }
        }

        // ------------------------------------------------------------------ Curvas (tempo em segundos desde o nascimento)

        static float EaseOut(float u) { u = Mathf.Clamp01(u); return 1f - (1f - u) * (1f - u) * (1f - u); }

        /// <summary>
        /// Multiplicador de tamanho: nasce em <c>popStart</c>, sobe ao pico, volta a 1 ao fim do pop e, nos últimos
        /// <c>fadeTime</c> segundos, encolhe até <c>endScale</c>.
        /// </summary>
        public static float Scale(float time, float duration, float peak, DamageNumberTuning t)
        {
            float s;
            float rise = t.popTime * t.popRiseShare;
            if (time <= 0f) s = t.popStart;
            else if (time < rise) s = Mathf.Lerp(t.popStart, peak, EaseOut(time / rise));
            else if (time < t.popTime) { float u = (time - rise) / (t.popTime - rise); s = Mathf.Lerp(peak, 1f, u * u * (3f - 2f * u)); }
            else s = 1f;
            float fadeStart = duration - t.fadeTime;
            if (time > fadeStart) s *= Mathf.Lerp(1f, t.endScale, Mathf.Clamp01((time - fadeStart) / t.fadeTime));
            return s;
        }

        /// <summary>Opacidade: 1 até <c>fadeTime</c> antes do fim, depois cai a 0 sem cortar.</summary>
        public static float Alpha(float time, float duration, DamageNumberTuning t)
        {
            float fadeStart = duration - t.fadeTime;
            return time <= fadeStart ? 1f : 1f - Mathf.Clamp01((time - fadeStart) / t.fadeTime);
        }

        /// <summary>Fração da subida total já percorrida (ease-out: rápida no começo, desacelera).</summary>
        public static float Travel(float time, float duration) => EaseOut(time / duration);

        /// <summary>Altura total da subida em metros.</summary>
        public static float RiseMeters(DamageNumberTuning t) => t.riseHeads * t.headSize;

        /// <summary>Quanto do brilho (mistura com branco, 0 a 1) ainda resta: cai em <c>flashTime</c>.</summary>
        public static float Flash(float time, bool flash, DamageNumberTuning t) =>
            flash ? t.flashMix * Mathf.Clamp01(1f - time / t.flashTime) : 0f;

        /// <summary>Deslocamento em pixels (a 1080p) para dois números do mesmo ponto não caírem no mesmo pixel. Determinístico por semente.</summary>
        public static Vector2 Jitter(int seed, float radius = 34f)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
                float x = (h & 0xFFFF) / 65535f * 2f - 1f;
                float y = ((h >> 16) & 0xFFFF) / 65535f * 2f - 1f;
                return new Vector2(x * radius, y * radius * 0.6f);
            }
        }
    }

    /// <summary>
    /// Vagas dos números vivos (teto fixo, sem alocar): pede-se uma vaga; sem vaga livre, a mais antiga é reaproveitada.
    /// </summary>
    public sealed class NumberSlots
    {
        readonly float[] endsAt;
        readonly float[] startedAt;

        public int Capacity => endsAt.Length;

        public NumberSlots(int capacity)
        {
            endsAt = new float[Math.Max(1, capacity)];
            startedAt = new float[endsAt.Length];
            for (int i = 0; i < endsAt.Length; i++) endsAt[i] = float.NegativeInfinity;
        }

        /// <summary>Vagas ainda em uso no instante <paramref name="now"/>.</summary>
        public int Alive(float now)
        {
            int n = 0;
            for (int i = 0; i < endsAt.Length; i++) if (endsAt[i] > now) n++;
            return n;
        }

        /// <summary>Ocupa uma vaga por <paramref name="duration"/> segundos e devolve o índice dela.</summary>
        public int Acquire(float now, float duration)
        {
            int pick = -1;
            for (int i = 0; i < endsAt.Length; i++)
                if (endsAt[i] <= now) { pick = i; break; }
            if (pick < 0)
            {
                pick = 0;
                for (int i = 1; i < endsAt.Length; i++) if (startedAt[i] < startedAt[pick]) pick = i;
            }
            startedAt[pick] = now;
            endsAt[pick] = now + duration;
            return pick;
        }
    }
}
