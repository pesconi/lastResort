using LastResort.Feedback;
using System;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Enemies
{
    /// <summary>
    /// Base dos inimigos: navegação por NavMesh, vida, atordoamento, empurrão, morte e o ciclo do golpe
    /// (início telegrafado, impacto, recuperação). Cada comportamento decide quando e como atacar.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(Combatant))]
    public abstract class EnemyBrain : MonoBehaviour
    {
        [SerializeField] protected EnemyTuning tuning;
        [Tooltip("Indicador do golpe, ligado durante o início (telegrafia).")]
        [SerializeField] private GameObject warningVisual;
        [Tooltip("Obstáculos que bloqueiam a visão do alvo.")]
        [SerializeField] protected LayerMask sightBlockers = 1;
        [SerializeField, Min(0f)] private float corpseLinger = 0.6f;

        protected NavMeshAgent agent;
        protected Combatant self;
        protected Combatant target;
        protected readonly ActionTimeline attack = new ActionTimeline();
        readonly Cooldown attackCooldown = new Cooldown();
        KnockbackMotion knockback;
        float staggerLeft;
        float repathLeft;
        bool ready;

        public Combatant Combatant => self;
        public int SwarmMaxAttackers => tuning.swarmMaxAttackers;
        public event Action<EnemyBrain> Defeated;

        protected bool CanStartAttack => attackCooldown.IsReady && !attack.IsRunning;

        /// <summary>O inimigo está no meio de um golpe (aviso, impacto ou recuperação).</summary>
        public bool IsAttacking => attack.IsRunning;

        /// <summary>O inimigo está no aviso de um golpe (a marca ou a tira do chão está acesa).</summary>
        public bool IsWindingUp => attack.Phase == AttackPhase.Windup;

        // Leitura para a animação (Arte A1): nada disto muda o comportamento.
        public AttackPhase Phase => attack.Phase;
        public float PhaseProgress => attack.PhaseProgress;
        public bool IsStaggered => staggerLeft > 0f;
        public float StaggerProgress => tuning.staggerTime > 0f ? Mathf.Clamp01(1f - staggerLeft / tuning.staggerTime) : 1f;
        public virtual bool IsHesitating => false;
        /// <summary>Nome do clipe do golpe em curso, para quem tem mais de um; nulo no golpe comum. Só leitura do modelo.</summary>
        public virtual string StrikeClip => null;

        static readonly System.Collections.Generic.List<EnemyBrain> active = new System.Collections.Generic.List<EnemyBrain>();
        /// <summary>Os inimigos em cena agora (só leitura).</summary>
        public static System.Collections.Generic.IReadOnlyList<EnemyBrain> Active => active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetActive() => active.Clear();

        protected virtual void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            self = GetComponent<Combatant>();
            self.Initialize(tuning.maxHealth, 0f);
            agent.updateRotation = false;
            agent.speed = tuning.moveSpeed;
            agent.acceleration = tuning.acceleration;
            // 3.6d: o agente só entra na NavMesh no Start, depois de todos os NavMeshSurface da cena terem
            // registrado seus dados (a sala é montada no Awake do RoomLoader, antes disso).
            agent.enabled = false;
            attackCooldown.Trigger(tuning.firstAttackDelay);
            if (warningVisual != null) warningVisual.SetActive(false);
        }

        protected virtual void OnEnable()
        {
            active.Add(this);
            self.Damaged += OnDamaged;
            self.Died += OnDied;
        }

        protected virtual void OnDisable()
        {
            active.Remove(this);
            self.Damaged -= OnDamaged;
            self.Died -= OnDied;
        }

        public void SetTarget(Combatant newTarget) => target = newTarget;

        /// <summary>
        /// Um inimigo empurrado bateu na parede (ou no limite da NavMesh) com esta velocidade (m/s) no momento da batida; uma vez por
        /// empurrão. Quem escuta (a fusão Contra a parede, 4.3d) não deve mexer no inimigo dentro do evento: o empurrão ainda está no
        /// meio do quadro dele.
        /// </summary>
        public static event System.Action<Combatant, float> WallSlam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetWallSlam() => WallSlam = null;

        bool slamReported;

        /// <summary>O passo deste quadro (<paramref name="push"/> a partir de <paramref name="before"/>) encontra o limite da malha: batida.</summary>
        void CheckWallSlam(Vector3 push, Vector3 before, float speed)
        {
            if (slamReported || WallSlam == null) return;
            push.y = 0f;
            if (push.sqrMagnitude < 0.000001f) return;
            if (!NavMesh.Raycast(before, before + push, out _, NavMesh.AllAreas)) return;
            slamReported = true;
            WallSlam(self, speed);
        }

        void Start()
        {
            if (self.IsDead) return;
            agent.enabled = true;
            if (!agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, NavMesh.AllAreas))
                    agent.Warp(hit.position);
                else
                    UnityEngine.Debug.LogWarning($"[EnemyBrain] {name} fora da NavMesh em {transform.position} (cena {gameObject.scene.name}).");
            }
            ready = true;
        }

        bool AgentUsable => ready && agent != null && agent.enabled && agent.isOnNavMesh;

        void Update()
        {
            float dt = Time.deltaTime;
            if (self.IsDead || dt <= 0f || !AgentUsable) return;

            agent.speed = MoveSpeed;
            float pushSpeed = knockback.Speed;
            Vector3 push = knockback.Tick(dt, tuning.knockbackDeceleration);
            if (push != Vector3.zero)
            {
                Vector3 before = transform.position;
                CheckWallSlam(push, before, pushSpeed);
                agent.Move(push);
            }

            if (staggerLeft > 0f)
            {
                staggerLeft -= dt;
                return;
            }
            if (attack.IsRunning)
            {
                TickAttack(dt);
                return;
            }

            attackCooldown.Tick(dt);
            if (target == null || target.IsDead)
            {
                Halt();
                return;
            }
            Think(dt);
        }

        /// <summary>Decide para onde andar e quando chamar <see cref="BeginAttack"/>.</summary>
        protected abstract void Think(float dt);

        /// <summary>Tempos do golpe deste comportamento.</summary>
        protected abstract AttackTiming AttackTiming { get; }

        /// <summary>Chamado a cada quadro do golpe, depois das mudanças de fase.</summary>
        protected abstract void OnAttackTick(PhaseEvents events, float dt);

        /// <summary>Velocidade de andar agora (o chefão muda por fase).</summary>
        protected virtual float MoveSpeed => tuning.moveSpeed;

        /// <summary>Pausa depois do golpe que acabou (o chefão muda por fase).</summary>
        protected virtual float NextCooldown => tuning.attackCooldown;

        /// <summary>O golpe acabou, foi cortado por um tranco ou pela morte (para apagar avisos próprios).</summary>
        protected virtual void OnAttackEnded() { }

        /// <summary>Som do aviso, tocado quando o golpe começa (nenhum por padrão).</summary>
        protected virtual SoundCue WarningCue => SoundCue.None;

        protected void BeginAttack()
        {
            Halt();
            attack.Start(AttackTiming);
            AudioService.Play(WarningCue);
            if (warningVisual != null) warningVisual.SetActive(true);
        }

        void TickAttack(float dt)
        {
            if (attack.Phase == AttackPhase.Windup && attack.PhaseProgress < tuning.trackFraction && target != null)
                FaceTowards(target.transform.position - transform.position, dt);

            PhaseEvents events = attack.Tick(dt);
            if ((events & PhaseEvents.EnteredActive) != 0 && warningVisual != null) warningVisual.SetActive(false);
            Tint(attack.Phase == AttackPhase.Windup ? attack.PhaseProgress : 0f);
            OnAttackTick(events, dt);
            if ((events & PhaseEvents.Finished) != 0) FinishAttack();
        }

        void FinishAttack()
        {
            attack.Cancel();
            attackCooldown.Trigger(NextCooldown);
            if (warningVisual != null) warningVisual.SetActive(false);
            Tint(0f);
            OnAttackEnded();
        }

        protected void MoveTo(Vector3 destination, float dt)
        {
            if (!AgentUsable) return;
            agent.isStopped = false;
            repathLeft -= dt;
            if (repathLeft <= 0f || !agent.hasPath)
            {
                repathLeft = tuning.repathInterval;
                agent.SetDestination(destination);
            }
            Vector3 velocity = agent.desiredVelocity;
            if (velocity.sqrMagnitude > 0.01f) FaceTowards(velocity, dt);
        }

        const float RetreatStep = 3f;

        /// <summary>Anda para longe do alvo, até onde a malha deixa. Falso se está encurralado (aí luta).</summary>
        protected bool TryRetreat(Vector3 toTarget, float dt)
        {
            Vector3 away = CombatMath.Flatten(-toTarget);
            if (away == Vector3.zero) return false;
            Vector3 wanted = transform.position + away * RetreatStep;
            if (!NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) return false;
            if ((hit.position - transform.position).sqrMagnitude < 1f) return false; // encurralado: luta
            MoveTo(hit.position, dt);
            return true;
        }

        protected void Halt()
        {
            if (!AgentUsable) return;
            agent.isStopped = true;
            agent.ResetPath();
            repathLeft = 0f;
        }

        protected void FaceTowards(Vector3 direction, float dt)
        {
            Vector3 flat = CombatMath.Flatten(direction);
            if (flat == Vector3.zero) return;
            Vector3 forward = Vector3.RotateTowards(CombatMath.Flatten(transform.forward), flat,
                tuning.turnSpeed * Mathf.Deg2Rad * dt, 0f);
            transform.rotation = Quaternion.LookRotation(forward);
        }

        protected float DistanceToTarget() =>
            Vector3.Distance(Flat(transform.position), Flat(target.transform.position));

        protected bool HasLineOfSight()
        {
            Vector3 eye = transform.position + Vector3.up;
            Vector3 targetEye = target.transform.position + Vector3.up;
            return !Physics.Linecast(eye, targetEye, sightBlockers, QueryTriggerInteraction.Ignore);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Tint(float warning)
        {
            if (self.Tint != null) self.Tint.SetWarning(warning);
        }

        void OnDamaged(HitResult result)
        {
            if (result.killed) return;
            bool armored = tuning.armoredWhileAttacking && attack.IsRunning && attack.Phase != AttackPhase.Recovery;
            if (armored) return;
            if (attack.IsRunning) FinishAttack();
            if (result.hit.direction.sqrMagnitude > 0.0001f) slamReported = false; // empurrão novo; o dano da batida vem sem direção
            knockback.Apply(result.hit.direction, result.hit.knockback * tuning.knockbackTaken);
            staggerLeft = tuning.staggerTime;
            Halt();
        }

        void OnDied()
        {
            attack.Cancel();
            if (warningVisual != null) warningVisual.SetActive(false);
            OnAttackEnded();
            if (self.Tint != null) self.Tint.SetDead();
            Halt();
            ready = false;
            agent.enabled = false;
            Defeated?.Invoke(this);
            Destroy(gameObject, corpseLinger);
        }
    }
}
