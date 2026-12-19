using LastResort.Combat;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// Sensação de impacto da sala: escuta todos os golpes e aplica congelamento curto (hit stop),
    /// tremor de câmera e flash no corpo atingido. O empurrão fica com quem controla o corpo.
    /// </summary>
    public sealed class CombatFeedback : MonoBehaviour
    {
        [SerializeField] private FeedbackTuning tuning;
        [SerializeField] private CameraShake cameraShake;

        float hitStopUntil;
        bool frozen;

        void OnEnable() => Combatant.AnyHit += OnAnyHit;

        void OnDisable()
        {
            Combatant.AnyHit -= OnAnyHit;
            Unfreeze();
        }

        void OnAnyHit(Combatant target, HitResult result)
        {
            if (target.Tint != null) target.Tint.Flash(tuning.flashColor, tuning.flashDuration);

            bool playerHurt = target.Team == Team.Player;
            float stop = playerHurt ? tuning.hitStopTaken : result.killed ? tuning.hitStopKill : tuning.hitStopDealt;
            float shake = playerHurt ? tuning.shakeTaken : result.killed ? tuning.shakeKill : tuning.shakeDealt;

            float shakeTime = tuning.shakeDuration;
            if (playerHurt && result.hit.knockback >= tuning.heavyKnockback)
            {
                stop = tuning.heavyHitStopTaken;
                shake = tuning.heavyShakeTaken;
                shakeTime = tuning.heavyShakeDuration;
            }

            if (cameraShake != null) cameraShake.Shake(shake, shakeTime);
            HitStop(stop);
        }

        void HitStop(float seconds)
        {
            if (seconds <= 0f) return;
            float until = Time.unscaledTime + seconds;
            if (until > hitStopUntil) hitStopUntil = until;
            frozen = true;
            Time.timeScale = 0f;
        }

        void Update()
        {
            if (frozen && Time.unscaledTime >= hitStopUntil) Unfreeze();
        }

        void Unfreeze()
        {
            frozen = false;
            Time.timeScale = 1f;
        }
    }
}
