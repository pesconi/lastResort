using System;
using UnityEngine;

namespace LastResort.Core
{
    public enum AttackPhase { Idle, Windup, Active, Recovery }

    [Flags]
    public enum PhaseEvents
    {
        None = 0,
        EnteredActive = 1 << 0,
        EnteredRecovery = 1 << 1,
        Finished = 1 << 2,
    }

    /// <summary>Tempos de um golpe: início (telegrafado), impacto (janela que acerta) e recuperação (vulnerável).</summary>
    [Serializable]
    public struct AttackTiming
    {
        [Min(0f)] public float windup;
        [Min(0f)] public float active;
        [Min(0f)] public float recovery;

        public AttackTiming(float windup, float active, float recovery)
        {
            this.windup = windup;
            this.active = active;
            this.recovery = recovery;
        }
    }

    /// <summary>
    /// Máquina de estados de um golpe. Avança pelas fases com o tempo e informa as entradas,
    /// mesmo quando um quadro longo pula mais de uma fase (o impacto nunca se perde).
    /// </summary>
    public sealed class ActionTimeline
    {
        AttackTiming timing;
        float phaseLeft;

        public AttackPhase Phase { get; private set; } = AttackPhase.Idle;
        public bool IsRunning => Phase != AttackPhase.Idle;

        /// <summary>Fração já decorrida da fase atual (0 a 1).</summary>
        public float PhaseProgress
        {
            get
            {
                float length = LengthOf(Phase);
                return length <= 0f ? 1f : Mathf.Clamp01(1f - phaseLeft / length);
            }
        }

        public void Start(AttackTiming attackTiming)
        {
            timing = attackTiming;
            Phase = AttackPhase.Windup;
            phaseLeft = timing.windup;
        }

        public void Cancel()
        {
            Phase = AttackPhase.Idle;
            phaseLeft = 0f;
        }

        public PhaseEvents Tick(float deltaTime)
        {
            if (Phase == AttackPhase.Idle) return PhaseEvents.None;
            var events = PhaseEvents.None;
            phaseLeft -= deltaTime;
            while (Phase != AttackPhase.Idle && phaseLeft <= 0f)
            {
                float carry = phaseLeft;
                switch (Phase)
                {
                    case AttackPhase.Windup:
                        Phase = AttackPhase.Active;
                        events |= PhaseEvents.EnteredActive;
                        break;
                    case AttackPhase.Active:
                        Phase = AttackPhase.Recovery;
                        events |= PhaseEvents.EnteredRecovery;
                        break;
                    default:
                        Phase = AttackPhase.Idle;
                        events |= PhaseEvents.Finished;
                        break;
                }
                phaseLeft = LengthOf(Phase) + carry;
            }
            return events;
        }

        float LengthOf(AttackPhase phase) => phase switch
        {
            AttackPhase.Windup => timing.windup,
            AttackPhase.Active => timing.active,
            AttackPhase.Recovery => timing.recovery,
            _ => 0f,
        };
    }
}
