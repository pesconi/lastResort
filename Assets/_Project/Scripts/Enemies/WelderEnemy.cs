using LastResort.Core;
using LastResort.Room;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Soldador: tripulante com maçarico. Não ataca o corpo: de média distância marca no chão, perto do jogador, uma área
    /// com aviso e deixa ali uma mancha de fogo (<see cref="FirePatch"/>). No máximo 2 manchas por Soldador;
    /// recua quando o jogador chega perto. Os números do fogo ficam em <c>FireTuning</c>, os dele no <c>EnemyTuning</c>.
    /// </summary>
    public sealed class WelderEnemy : EnemyBrain
    {
        const float RetryDelay = 0.4f;

        float retryAt;
        readonly RetreatLimiter retreat = new RetreatLimiter();

        protected override AttackTiming AttackTiming => tuning.shotTiming;
        protected override SoundCue WarningCue => SoundCue.WelderWarning;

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
            var field = FireField.Instance;
            if (field == null || !CanStartAttack || Time.time < retryAt) return;
            if (field.ActiveOf(this) >= field.Tuning.maxPerWelder) return;
            if (!field.TryPlace(target.transform.position, this, out _))
            {
                retryAt = Time.time + RetryDelay;
                return;
            }
            BeginAttack(); // o aviso no chão já começou; o gesto do Soldador acompanha
        }

        protected override void OnAttackTick(PhaseEvents events, float dt) { }
    }
}
