using LastResort.Feedback;
using LastResort.Combat;
using LastResort.Core;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Enemies
{
    /// <summary>
    /// Atirador: mantém distância, recua quando o alvo chega perto, mira com aviso e dispara um projétil.
    /// A mira trava antes do disparo: mover-se de lado ou esquivar evita o tiro.
    /// </summary>
    public sealed class ShooterEnemy : EnemyBrain
    {
        [SerializeField] private ProjectilePool projectiles;
        [SerializeField] private Transform muzzle;

        protected override AttackTiming AttackTiming => tuning.shotTiming;
        readonly RetreatLimiter retreat = new RetreatLimiter();

        protected override void Think(float dt)
        {
            float distance = DistanceToTarget();
            Vector3 toTarget = target.transform.position - transform.position;
            bool sees = HasLineOfSight();

            bool retreated = retreat.Allows(dt) && RetreatRules.ShouldRetreat(distance, tuning.minDistance, sees) && TryRetreat(toTarget, dt);
            retreat.Report(retreated, dt);
            if (retreated) return;
            if (!sees || distance > tuning.attackRange)
            {
                MoveTo(target.transform.position, dt);
                return;
            }

            Halt();
            FaceTowards(toTarget, dt);
            if (CanStartAttack) BeginAttack();
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            if ((events & PhaseEvents.EnteredActive) == 0 || projectiles == null) return;
            AudioService.Play(SoundCue.ShooterShot);
            Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up;
            projectiles.Fire(origin, CombatMath.Flatten(transform.forward), Team.Enemy, tuning.projectile, name + " (tiro)");
        }
    }
}
