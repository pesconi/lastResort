using LastResort.Combat;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Perseguidor: corre até o alvo, para, avisa e dá um bote curto para a frente.
    /// A recuperação longa depois do bote é a abertura para punir.
    /// </summary>
    public sealed class ChaserEnemy : EnemyBrain
    {
        [SerializeField] private LayerMask targetMask;

        readonly MeleeSweep sweep = new MeleeSweep();

        protected override AttackTiming AttackTiming => tuning.melee.timing;

        protected override void Think(float dt)
        {
            float distance = DistanceToTarget();
            if (distance <= tuning.attackRange && HasLineOfSight())
            {
                FaceTowards(target.transform.position - transform.position, dt);
                if (CanStartAttack) BeginAttack();
                else Halt();
                return;
            }
            MoveTo(target.transform.position, dt);
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            var melee = tuning.melee;
            if ((events & PhaseEvents.EnteredActive) != 0) sweep.Begin();
            if (attack.Phase != AttackPhase.Active && (events & PhaseEvents.EnteredActive) == 0) return;

            float activeTime = melee.timing.active;
            if (activeTime > 0f) agent.Move(transform.forward * (melee.lungeDistance / activeTime * dt));
            sweep.Sweep(transform, Team.Enemy, melee, targetMask);
        }
    }
}
