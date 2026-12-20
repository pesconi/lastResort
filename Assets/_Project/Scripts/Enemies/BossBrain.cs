using System;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// O que todo chefão tem em comum (extraído na 4.6): fases guiadas pela vida (<see cref="BossPhaseMachine"/>), o chefão
    /// "da vez" na sala (barra de vida, reforços) e o aviso de que uma fase começou (o chamado do chefão 2).
    /// Cada chefão decide os golpes; a base só guarda a máquina de fases e a presença na sala.
    /// </summary>
    public abstract class BossBrain : EnemyBrain
    {
        protected BossPhaseMachine phases;

        /// <summary>O chefão vivo na sala, seja qual for; nulo sem chefão.</summary>
        public static BossBrain Current { get; private set; }

        /// <summary>Uma fase nova começou (depois da primeira): chefão e número da fase, a partir de 0.</summary>
        public static event Action<BossBrain, int> PhaseStarted;

        public int Phase => phases.Phase;
        public int PhaseCount => phases.PhaseCount;
        public float Threshold(int index) => phases.Threshold(index);
        public float HealthFraction => Combatant.Health.Fraction;

        /// <summary>Ondas de reforço próprias deste chefão; nulo = as da cena (chefão 1).</summary>
        public virtual BossWaveTuning WaveTuning => null;

        protected override void OnEnable()
        {
            base.OnEnable();
            Current = this;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Current == this) Current = null;
        }

        protected void RaisePhaseStarted() => PhaseStarted?.Invoke(this, phases.Phase);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Current = null;
            PhaseStarted = null;
        }
    }
}
