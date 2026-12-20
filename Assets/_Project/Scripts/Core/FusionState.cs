using System.Collections.Generic;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Estado puro das fusões da tentativa (fatia 4.3d): quais valem, o que está armado e quando cada uma disparou por último
    /// (para a HUD acender a moldura). Sem Unity em cena: o tempo entra por parâmetro, então os testes controlam o relógio.
    /// Os números vêm de <see cref="FusionTuning"/> (asset), nunca do código.
    /// </summary>
    public sealed class FusionState
    {
        const float GlowSeconds = 0.6f;

        readonly HashSet<FusionEffect> active = new HashSet<FusionEffect>();
        readonly Dictionary<FusionEffect, float> lastTriggered = new Dictionary<FusionEffect, float>();
        float strikeBonusLeft;

        FusionTuning tuning;
        /// <summary>Os números em vigor (lidos só quando preciso: criar o padrão não pode acontecer na construção de um MonoBehaviour).</summary>
        public FusionTuning Tuning => tuning != null ? tuning : (tuning = FusionTuning.Default);
        public bool Any => active.Count > 0;

        /// <summary>Refaz o conjunto de fusões que valem (as melhorias da tentativa que são fusão). Não mexe no que está armado.</summary>
        public void Set(IReadOnlyList<UpgradeData> upgrades)
        {
            active.Clear();
            tuning = null;
            if (upgrades == null) return;
            foreach (var u in upgrades)
            {
                if (u == null || !u.isFusion) continue;
                active.Add(u.fusionEffect);
                if (u.fusionTuning != null) tuning = u.fusionTuning;
            }
        }

        public bool Has(FusionEffect effect) => active.Contains(effect);

        /// <summary>Zera o que estava armado e os sinais (tentativa nova, jogador novo).</summary>
        public void Clear()
        {
            active.Clear();
            lastTriggered.Clear();
            strikeBonusLeft = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (strikeBonusLeft > 0f) strikeBonusLeft = Mathf.Max(0f, strikeBonusLeft - deltaTime);
        }

        // ---- Corrida

        /// <summary>Uma esquiva começou: arma o próximo golpe (vale durante a esquiva e mais a janela depois dela).</summary>
        public void OnDodgeStarted(float dodgeDuration, float now)
        {
            if (!Has(FusionEffect.Corrida)) return;
            strikeBonusLeft = dodgeDuration + Tuning.corridaWindow;
            lastTriggered[FusionEffect.Corrida] = now;
        }

        public bool StrikeArmed => Has(FusionEffect.Corrida) && strikeBonusLeft > 0f;

        /// <summary>Multiplicador de dano do golpe que começa agora (gasta o bônus da Corrida, se estava armado).</summary>
        public float TakeStrikeMultiplier(float now)
        {
            if (!StrikeArmed) return 1f;
            strikeBonusLeft = 0f;
            lastTriggered[FusionEffect.Corrida] = now;
            return 1f + Tuning.corridaBonus;
        }

        // ---- Combo, Ceifa, Eco

        /// <summary>Quanto o tempo da recuperação corre mais rápido depois de acertar (1 = normal; Combo: 1 / fração que sobra).</summary>
        public float RecoverySpeed(bool hitLanded) =>
            hitLanded && Has(FusionEffect.Combo) ? 1f / Mathf.Max(0.05f, Tuning.comboRecoveryKept) : 1f;

        /// <summary>A Ceifa recarrega a esquiva quando o golpe chega ao mínimo de acertos (uma vez por golpe).</summary>
        public bool CeifaTriggers(int hitsInSwing, bool alreadyTriggered) =>
            Has(FusionEffect.Ceifa) && !alreadyTriggered && hitsInSwing >= Tuning.ceifaMinHits;

        /// <summary>Dano do segundo corte do Eco, a partir do dano do golpe.</summary>
        public int EcoDamage(int strikeDamage) => Mathf.Max(1, Mathf.RoundToInt(strikeDamage * Tuning.ecoFraction));

        // ---- sinais para a HUD

        public void Signal(FusionEffect effect, float now) => lastTriggered[effect] = now;

        /// <summary>0 a 1: o quanto a moldura da fusão brilha (1 enquanto armada; some em 0,6 s depois de disparar).</summary>
        public float Glow(FusionEffect effect, float now)
        {
            if (effect == FusionEffect.Corrida && StrikeArmed) return 1f;
            return lastTriggered.TryGetValue(effect, out float at) ? Mathf.Clamp01(1f - (now - at) / GlowSeconds) : 0f;
        }
    }
}
