using LastResort.Feedback;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Enemies
{
    /// <summary>
    /// Chefão do setor 1: o chefe de segurança no traje pesado. Três fases guiadas pela vida (<see cref="BossPhaseMachine"/>);
    /// cada troca é uma pausa com o corpo piscando. Fase 1: soco de perto e investida de longe. Fase 2: entra o pisão,
    /// uma onda em volta dele. Fase 3: entram as rajadas dos ombros e a pausa entre golpes encurta.
    /// Todo golpe tem um aviso no chão durante o início; o corpo só cede a trancos na recuperação.
    /// </summary>
    public sealed class BossEnemy : EnemyBrain
    {
        public enum Move { None, PhaseChange, Punch, Charge, Stomp, Burst }

        [SerializeField] private BossTuning boss;
        [SerializeField] private LayerMask targetMask;
        [SerializeField] private ProjectilePool projectiles;
        [SerializeField] private Transform[] muzzles = new Transform[0];
        [Header("Avisos (um por golpe)")]
        [SerializeField] private GameObject punchWarning;
        [SerializeField] private GameObject chargeWarning;
        [SerializeField] private GameObject stompWarning;
        [SerializeField] private GameObject burstWarning;
        [SerializeField] private GameObject phaseFlash;

        readonly MeleeSweep sweep = new MeleeSweep();
        BossPhaseMachine phases;
        int moveCount;
        bool charging;

        /// <summary>O chefão vivo na sala (para a barra de vida); nulo sem chefão.</summary>
        public static BossEnemy Active { get; private set; }

        public Move Current { get; private set; }
        public int Phase => phases.Phase;
        public int PhaseCount => phases.PhaseCount;
        public float Threshold(int index) => phases.Threshold(index);
        public float HealthFraction => Combatant.Health.Fraction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active = null;

        protected override void Awake()
        {
            base.Awake();
            phases = new BossPhaseMachine(boss.phaseThresholds);
            HideWarnings();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Active = this;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Active == this) Active = null;
        }

        protected override SoundCue WarningCue => SoundCue.BossWarning;
        protected override float MoveSpeed => boss.MoveSpeed(phases.Phase);
        protected override float NextCooldown => Current == Move.PhaseChange ? 0.25f : boss.Cooldown(phases.Phase);

        protected override AttackTiming AttackTiming => Current switch
        {
            Move.PhaseChange => boss.phaseChange,
            Move.Punch => boss.punch.timing,
            Move.Charge => boss.charge.timing,
            Move.Stomp => boss.stomp.timing,
            _ => boss.burstTiming,
        };

        protected override void Think(float dt)
        {
            // Troca de fase tem prioridade e não espera a pausa entre golpes.
            if (phases.TryAdvance(HealthFraction))
            {
                Perform(Move.PhaseChange);
                return;
            }

            float distance = DistanceToTarget();
            Vector3 toTarget = target.transform.position - transform.position;
            if (!HasLineOfSight())
            {
                MoveTo(target.transform.position, dt);
                return;
            }

            Move next = Choose(distance);
            if (next == Move.None || !CanStartAttack)
            {
                if (distance > boss.punchRange * 0.8f) MoveTo(target.transform.position, dt);
                else
                {
                    Halt();
                    FaceTowards(toTarget, dt);
                }
                return;
            }
            Perform(next);
        }

        /// <summary>O golpe para esta distância, alternando os da fase para o padrão ficar legível e variado.</summary>
        Move Choose(float distance)
        {
            int phase = phases.Phase;
            bool alternate = moveCount % 2 == 1;
            if (phase >= boss.stompFromPhase && distance <= boss.stompRange && alternate) return Move.Stomp;
            if (distance <= boss.punchRange) return Move.Punch;
            if (distance >= boss.chargeMinDistance)
                return phase >= boss.burstFromPhase && !alternate ? Move.Burst : Move.Charge;
            return Move.None;
        }

        void Perform(Move move)
        {
            Current = move;
            moveCount++;
            BeginAttack();
            Show(WarningOf(move), true);
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            if ((events & PhaseEvents.EnteredActive) != 0)
            {
                // O aviso some quando o golpe sai: o que se vê dali em diante é o golpe.
                Show(WarningOf(Current), false);
                sweep.Begin();
                charging = Current == Move.Charge;
                if (Current == Move.Burst) FireBurst();
            }

            bool active = attack.Phase == AttackPhase.Active || (events & PhaseEvents.EnteredActive) != 0;
            if (!active) return;
            switch (Current)
            {
                case Move.Punch:
                    Lunge(boss.punch, dt);
                    sweep.Sweep(transform, Team.Enemy, boss.punch, targetMask);
                    break;
                case Move.Charge:
                    // Como o Aríete: a investida para no primeiro acerto ou na borda da malha.
                    if (!charging) break;
                    Vector3 before = transform.position;
                    float planned = Lunge(boss.charge, dt);
                    if ((transform.position - before).magnitude < planned * 0.5f) charging = false;
                    if (sweep.Sweep(transform, Team.Enemy, boss.charge, targetMask) > 0) charging = false;
                    break;
                case Move.Stomp:
                    sweep.Sweep(transform, Team.Enemy, boss.stomp, targetMask);
                    break;
            }
        }

        /// <summary>Avança na direção do golpe; devolve a distância pedida neste quadro.</summary>
        float Lunge(in MeleeAttackData data, float dt)
        {
            if (data.timing.active <= 0f || data.lungeDistance <= 0f) return 0f;
            float step = data.lungeDistance / data.timing.active * dt;
            agent.Move(CombatMath.Flatten(transform.forward) * step);
            return step;
        }

        void FireBurst()
        {
            if (projectiles == null) return;
            AudioService.Play(SoundCue.ShooterShot);
            Vector3 forward = CombatMath.Flatten(transform.forward);
            int count = Mathf.Max(1, boss.burstCount);
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : i / (float)(count - 1);
                float angle = Mathf.Lerp(-boss.burstSpreadDegrees * 0.5f, boss.burstSpreadDegrees * 0.5f, t);
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * forward;
                Transform muzzle = muzzles.Length > 0 ? muzzles[i % muzzles.Length] : null;
                Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.6f;
                projectiles.Fire(origin, direction, Team.Enemy, boss.burst, name + " (rajada)");
            }
        }

        protected override void OnAttackEnded()
        {
            HideWarnings();
            Current = Move.None;
        }

        GameObject WarningOf(Move move) => move switch
        {
            Move.PhaseChange => phaseFlash,
            Move.Punch => punchWarning,
            Move.Charge => chargeWarning,
            Move.Stomp => stompWarning,
            Move.Burst => burstWarning,
            _ => null,
        };

        void HideWarnings()
        {
            Show(punchWarning, false);
            Show(chargeWarning, false);
            Show(stompWarning, false);
            Show(burstWarning, false);
            Show(phaseFlash, false);
        }

        static void Show(GameObject visual, bool on)
        {
            if (visual != null && visual.activeSelf != on) visual.SetActive(on);
        }
    }
}
