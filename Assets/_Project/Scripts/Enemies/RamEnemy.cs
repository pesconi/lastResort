using LastResort.Combat;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Aríete: anda devagar e, de meia distância, para, marca no chão a faixa da investida e dispara em linha reta.
    /// A mira trava antes do fim do aviso (sair de lado esquiva); a investida para no primeiro acerto ou na parede,
    /// e a recuperação longa depois dela é a abertura para punir.
    /// </summary>
    public sealed class RamEnemy : EnemyBrain
    {
        [SerializeField] private LayerMask targetMask;

        readonly MeleeSweep sweep = new MeleeSweep();
        bool charging;

        protected override AttackTiming AttackTiming => tuning.melee.timing;
        protected override SoundCue WarningCue => SoundCue.RamWarning;

        protected override void Think(float dt)
        {
            float distance = DistanceToTarget();
            if (distance <= tuning.attackRange && HasLineOfSight() && NavLine.IsWalkable(transform.position, target.transform.position))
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
            if ((events & PhaseEvents.EnteredActive) != 0)
            {
                sweep.Begin();
                charging = true;
            }
            if (attack.Phase != AttackPhase.Active && (events & PhaseEvents.EnteredActive) == 0) return;
            if (!charging) return;

            float activeTime = melee.timing.active;
            if (activeTime > 0f)
            {
                Vector3 before = transform.position;
                Vector3 step = transform.forward * (melee.lungeDistance / activeTime * dt);
                agent.Move(step);
                // Bateu na borda da malha (parede, obstáculo): a investida acaba ali.
                if ((transform.position - before).sqrMagnitude < step.sqrMagnitude * 0.25f) charging = false;
            }
            if (sweep.Sweep(transform, Team.Enemy, melee, targetMask) > 0) charging = false;
        }
    }
}
