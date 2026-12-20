using LastResort.Feedback;
using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Player
{
    /// <summary>
    /// Protagonista em vista de cima: anda relativo à câmera, mira com o mouse (ou analógico direito,
    /// caindo na direção do movimento), esquiva com invulnerabilidade curta e ataca corpo a corpo
    /// com início, impacto e recuperação.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Combatant))]
    public sealed class PlayerController : MonoBehaviour
    {
        enum State { Free, Attacking, Dodging, Staggered, Dead }

        const float GroundStick = -2f;

        [SerializeField] private PlayerTuning tuning;
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private Camera viewCamera;
        [Tooltip("Mostrado só durante a janela de impacto do golpe.")]
        [SerializeField] private GameObject swingVisual;
        [SerializeField] private LayerMask enemyMask;

        CharacterController body;
        Combatant combatant;
        readonly ActionTimeline attack = new ActionTimeline();
        readonly DodgeState dodge = new DodgeState();
        readonly MeleeSweep sweep = new MeleeSweep();
        KnockbackMotion knockback;
        State state;
        float staggerLeft;
        Vector3 facing = Vector3.forward;
        Vector3 dodgeDirection;

        public Combatant Combatant => combatant;
        public float DodgeReadiness => dodge.ReadyProgress;
        public bool IsDead => state == State.Dead;
        /// <summary>Nome da arma em uso (HUD).</summary>
        public string WeaponName => tuning.weaponName;

        /// <summary>Números em uso agora: os de base com as melhorias da tentativa aplicadas.</summary>
        public PlayerTuning Tuning => tuning;

        /// <summary>
        /// Números de partida: o asset com as melhorias do corpo (comprados entre tentativas) já aplicadas, sem as da tentativa.
        /// A tela de escolha calcula o antes e o depois sobre eles.
        /// </summary>
        public PlayerTuning BaseTuning => bodyTuning != null ? bodyTuning : baseTuning != null ? baseTuning : tuning;
        /// <summary>O asset sem corpo nem melhorias (a tela de compra calcula o antes e o depois do corpo sobre ele).</summary>
        public PlayerTuning BaseTuningWithoutBody => baseTuning != null ? baseTuning : tuning;
        public bool IsDodging => state == State.Dodging;
        public GameObject SwingVisual => swingVisual;
        public UpgradeEffects Effects { get; private set; }

        PlayerTuning baseTuning;   // o asset
        PlayerTuning bodyTuning;   // o asset + melhorias do corpo (cópia); nulo sem compras
        IReadOnlyList<UpgradeData> lastUpgrades;

        /// <summary>Melhorias do corpo que valem desde o começo da tentativa. Chame antes de <see cref="ApplyUpgrades"/>.</summary>
        public void ApplyBody(IReadOnlyList<UpgradeModifier> modifiers)
        {
            if (IsDead) return;
            if (baseTuning == null) baseTuning = tuning;
            if (bodyTuning != null) Destroy(bodyTuning);
            bodyTuning = modifiers != null && modifiers.Count > 0 ? UpgradeMath.ApplyModifiers(baseTuning, modifiers) : null;
            ApplyUpgrades(lastUpgrades);
        }

        /// <summary>
        /// Refaz os números a partir dos de base (com o corpo) com estas melhorias. Ganho de vida máxima entra também na vida
        /// atual; perda só limita a vida atual ao novo máximo.
        /// </summary>
        public void ApplyUpgrades(IReadOnlyList<UpgradeData> upgrades)
        {
            if (IsDead) return;
            lastUpgrades = upgrades;
            if (baseTuning == null) baseTuning = tuning;
            else if (tuning != baseTuning) Destroy(tuning);
            tuning = UpgradeMath.Apply(BaseTuning, upgrades);

            var health = combatant.Health;
            int current = health.Current, oldMax = health.Max;
            combatant.Initialize(tuning.maxHealth, tuning.invulnerableAfterHit);
            health.SetCurrent(current + Mathf.Max(0, tuning.maxHealth - oldMax));

            // Efeito visível das melhorias (arco do golpe e rastro da esquiva).
            if (Effects == null) Effects = gameObject.AddComponent<UpgradeEffects>();
            Effects.Refresh(this, upgrades);
        }

        void Awake()
        {
            body = GetComponent<CharacterController>();
            combatant = GetComponent<Combatant>();
            combatant.Initialize(tuning.maxHealth, tuning.invulnerableAfterHit);
            facing = CombatMath.Flatten(transform.forward);
            if (swingVisual != null) swingVisual.SetActive(false);
        }

        void OnDestroy()
        {
            // As cópias da tentativa e do corpo; o asset de base fica intacto.
            if (baseTuning != null && tuning != baseTuning) Destroy(tuning);
            if (bodyTuning != null) Destroy(bodyTuning);
        }

        void OnEnable()
        {
            combatant.Damaged += OnDamaged;
            combatant.Died += OnDied;
        }

        void OnDisable()
        {
            combatant.Damaged -= OnDamaged;
            combatant.Died -= OnDied;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (state == State.Dead || dt <= 0f) return;

            dodge.Tick(dt);
            Vector3 moveDir = CombatMath.CameraRelative(input.Move, viewCamera.transform.forward);
            Vector3 motion = knockback.Tick(dt, tuning.knockbackDeceleration);

            switch (state)
            {
                case State.Free: motion += UpdateFree(moveDir, dt); break;
                case State.Attacking: motion += UpdateAttack(dt); break;
                case State.Dodging: motion += UpdateDodge(dt); break;
                case State.Staggered:
                    staggerLeft -= dt;
                    if (staggerLeft <= 0f) state = State.Free;
                    break;
            }

            combatant.ExternalInvulnerable = dodge.IsInvulnerable;
            motion.y = GroundStick * dt;
            body.Move(motion);
            transform.rotation = Quaternion.LookRotation(facing);
        }

        Vector3 UpdateFree(Vector3 moveDir, float dt)
        {
            if (input.ConsumeDodge(tuning.inputBuffer) && TryStartDodge(moveDir)) return Vector3.zero;
            if (input.ConsumeAttack(tuning.inputBuffer))
            {
                StartAttack();
                return Vector3.zero;
            }
            TurnTowards(AimDirection(moveDir), dt);
            return moveDir * (tuning.moveSpeed * dt);
        }

        Vector3 UpdateAttack(float dt)
        {
            var attackData = tuning.attack;
            if (attack.Phase == AttackPhase.Recovery && tuning.dodgeCancelsRecovery
                && input.ConsumeDodge(tuning.inputBuffer))
            {
                Vector3 moveDir = CombatMath.CameraRelative(input.Move, viewCamera.transform.forward);
                if (TryStartDodge(moveDir))
                {
                    EndAttack();
                    return Vector3.zero;
                }
            }

            AttackPhase before = attack.Phase;
            PhaseEvents events = attack.Tick(dt);
            if ((events & PhaseEvents.EnteredActive) != 0)
            {
                sweep.Begin();
                if (swingVisual != null) swingVisual.SetActive(true);
            }
            if (attack.Phase == AttackPhase.Active || (events & PhaseEvents.EnteredActive) != 0)
                sweep.Sweep(transform, Team.Player, attackData, enemyMask);
            if ((events & PhaseEvents.EnteredRecovery) != 0 && swingVisual != null) swingVisual.SetActive(false);
            if ((events & PhaseEvents.Finished) != 0)
            {
                EndAttack();
                return Vector3.zero;
            }

            // Avança um pouco durante o início e o impacto: o golpe tem peso e alcance.
            bool lunging = before == AttackPhase.Windup || before == AttackPhase.Active;
            float lungeTime = attackData.timing.windup + attackData.timing.active;
            if (!lunging || lungeTime <= 0f) return Vector3.zero;
            return facing * (attackData.lungeDistance / lungeTime * dt);
        }

        Vector3 UpdateDodge(float dt)
        {
            if (!dodge.IsDodging)
            {
                EndDodge();
                return Vector3.zero;
            }
            return dodgeDirection * (tuning.dodgeSpeed * dt);
        }

        bool TryStartDodge(Vector3 moveDir)
        {
            if (!dodge.TryStart(tuning.dodgeDuration, tuning.dodgeInvulnerable, tuning.dodgeCooldown)) return false;
            dodgeDirection = moveDir.sqrMagnitude > 0.01f ? moveDir.normalized : facing;
            facing = dodgeDirection;
            body.excludeLayers = enemyMask; // atravessa inimigos durante a esquiva
            state = State.Dodging;
            AudioService.Play(SoundCue.PlayerDodge);
            return true;
        }

        void EndDodge()
        {
            body.excludeLayers = 0;
            state = State.Free;
        }

        void StartAttack()
        {
            // O golpe sai para onde se mira no momento do aperto e trava essa direção.
            Vector3 moveDir = CombatMath.CameraRelative(input.Move, viewCamera.transform.forward);
            facing = AimDirection(moveDir);
            attack.Start(tuning.attack.timing);
            state = State.Attacking;
            AudioService.Play(SoundCue.PlayerSwing);
        }

        void EndAttack()
        {
            attack.Cancel();
            if (swingVisual != null) swingVisual.SetActive(false);
            if (state == State.Attacking) state = State.Free;
        }

        Vector3 AimDirection(Vector3 moveDir)
        {
            if (input.AimingWithPointer)
            {
                Ray ray = viewCamera.ScreenPointToRay(input.PointerPosition);
                var ground = new Plane(Vector3.up, transform.position);
                if (ground.Raycast(ray, out float distance))
                {
                    Vector3 toPoint = CombatMath.Flatten(ray.GetPoint(distance) - transform.position);
                    if (toPoint != Vector3.zero) return toPoint;
                }
                return facing;
            }
            Vector3 stick = CombatMath.CameraRelative(input.AimStick, viewCamera.transform.forward);
            if (stick.sqrMagnitude > 0.0625f) return stick.normalized;
            if (moveDir.sqrMagnitude > 0.01f) return moveDir.normalized;
            return facing;
        }

        void TurnTowards(Vector3 direction, float dt)
        {
            if (direction == Vector3.zero) return;
            facing = Vector3.RotateTowards(facing, direction, tuning.turnSpeed * Mathf.Deg2Rad * dt, 0f);
        }

        void OnDamaged(HitResult result)
        {
            knockback.Apply(result.hit.direction, result.hit.knockback);
            if (result.killed) return;
            EndAttack();
            if (state == State.Dodging) EndDodge();
            dodge.End();
            staggerLeft = tuning.staggerTime;
            state = State.Staggered;
        }

        void OnDied()
        {
            EndAttack();
            dodge.End();
            body.excludeLayers = 0;
            combatant.ExternalInvulnerable = false;
            state = State.Dead;
            if (combatant.Tint != null) combatant.Tint.SetDead();
            // Cai de lado: leitura clara de morte sem animação.
            transform.rotation = Quaternion.LookRotation(facing) * Quaternion.Euler(0f, 0f, 90f);
            transform.position += Vector3.up * 0.4f;
        }
    }
}
