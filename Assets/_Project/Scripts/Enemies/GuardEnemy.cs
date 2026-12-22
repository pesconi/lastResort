using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Room;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Enemies
{
    /// <summary>
    /// Guarda pesado de criogenia (4.7): grande e lento. Duas respostas ao jogador:
    /// <list type="bullet">
    /// <item><b>Golpe de perto</b>: com aviso (0,85 s), para quem fica colado nele.</item>
    /// <item><b>Salto</b>: de média distância, marca no chão a área da queda (anel + miolo que enche). A marca acompanha o jogador só no
    /// começo do aviso e depois fica fixa, com tempo de sair; ele voa, cai e fica aberto por 1,7 s. A queda só cai em ponto
    /// válido da malha (<see cref="GuardJump"/>): nunca em obstáculo, parede nem no vão da porta.</item>
    /// </list>
    /// Os números ficam em <c>EnemyTuning</c> (seções "Corpo a corpo" e "Salto").
    /// </summary>
    public sealed class GuardEnemy : EnemyBrain
    {
        public enum Mode { Slam, Jump }

        [SerializeField] private LayerMask targetMask;
        [Tooltip("Marca da queda: raiz com um anel fixo e um miolo que enche com o aviso.")]
        [SerializeField] private Transform marker;
        [SerializeField] private Transform markerRing;
        [SerializeField] private Transform markerFill;

        static readonly Color TrackingColor = new Color(1f, 0.55f, 0.1f);
        static readonly Color LockedColor = new Color(1f, 0.12f, 0.08f);
        const float MarkerHold = 0.3f;

        readonly MeleeSweep sweep = new MeleeSweep();
        readonly List<Vector2> keepClear = new List<Vector2>();
        MaterialPropertyBlock block;
        RoomDirector director;
        Mode mode;
        Vector2 landing;
        bool locked, flying;
        Vector3 flightStart;
        float nextJumpAt, markerHideAt;
        Transform markerHome;

        protected override AttackTiming AttackTiming => mode == Mode.Jump ? tuning.jumpTiming : tuning.melee.timing;
        protected override SoundCue WarningCue => SoundCue.GuardWarning;

        public Mode CurrentMode => mode;
        public override string StrikeClip => mode == Mode.Jump ? "salto" : null;
        public bool IsFlying => flying;
        /// <summary>A marca da queda está acesa (aviso ou impacto recente).</summary>
        public bool MarkerVisible => marker != null && marker.gameObject.activeSelf;
        /// <summary>Onde a queda vai cair (no plano), enquanto há salto em curso.</summary>
        public Vector2 Landing => landing;
        public bool LandingLocked => locked;

        protected override void Awake()
        {
            base.Awake();
            if (marker != null)
            {
                markerHome = marker.parent;
                float d = tuning.jumpRadius * 2f;
                if (markerRing != null) markerRing.localScale = new Vector3(d, 0.01f, d);
                if (markerFill != null) markerFill.localScale = new Vector3(0.01f, 0.012f, 0.01f);
                marker.gameObject.SetActive(false);
            }
        }

        void OnDestroy()
        {
            if (marker != null && marker.parent == null) Destroy(marker.gameObject);
        }

        bool Walkable(Vector2 p)
        {
            var origin = new Vector3(p.x, transform.position.y, p.y);
            const float Reach = 0.35f;
            return NavMesh.SamplePosition(origin, out var hit, Reach, NavMesh.AllAreas)
                && (new Vector2(hit.position.x, hit.position.z) - p).sqrMagnitude <= Reach * Reach + 0.001f;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        void RefreshKeepClear()
        {
            keepClear.Clear();
            if (director == null) director = FindAnyObjectByType<RoomDirector>();
            if (director != null && director.Exit != null) keepClear.Add(Flat(director.Exit.transform.position));
        }

        bool TryChooseLanding(out Vector2 point)
        {
            RefreshKeepClear();
            return GuardJump.TryChoose(Flat(transform.position), Flat(target.transform.position), tuning.jumpMinRange, tuning.jumpMaxRange,
                keepClear, tuning.jumpDoorClearance, Walkable, tuning.jumpClearance, out point);
        }

        protected override void Think(float dt)
        {
            float distance = DistanceToTarget();
            bool sees = HasLineOfSight();
            Vector3 toTarget = target.transform.position - transform.position;
            if (distance <= tuning.attackRange && sees && NavLine.IsWalkable(transform.position, target.transform.position))
            {
                FaceTowards(toTarget, dt);
                if (!CanStartAttack) { Halt(); return; }
                mode = Mode.Slam;
                BeginAttack();
                return;
            }
            if (sees && CanStartAttack && Time.time >= nextJumpAt && distance >= tuning.jumpMinRange && distance <= tuning.jumpMaxRange
                && TryChooseLanding(out var point))
            {
                mode = Mode.Jump;
                landing = point;
                locked = false;
                BeginAttack();
                var strip = transform.Find("Aviso"); // a tira do golpe de perto não vale no salto: o aviso é a marca no chão
                if (strip != null) strip.gameObject.SetActive(false);
                ShowMarker();
                return;
            }
            MoveTo(target.transform.position, dt);
        }

        void ShowMarker()
        {
            if (marker == null) return;
            marker.SetParent(null, true); // a marca fica no chão onde está; o Guarda sai de cima dela
            marker.gameObject.SetActive(true);
            PlaceMarker(0f);
            Paint(TrackingColor);
        }

        void PlaceMarker(float progress)
        {
            if (marker == null) return;
            marker.position = new Vector3(landing.x, (flying ? flightStart.y : transform.position.y) + 0.04f, landing.y);
            marker.rotation = Quaternion.identity;
            if (markerFill != null)
            {
                float d = Mathf.Max(0.01f, tuning.jumpRadius * 2f * Mathf.Clamp01(progress));
                markerFill.localScale = new Vector3(d, 0.012f, d);
            }
        }

        void Paint(Color color)
        {
            if (markerRing == null || markerFill == null) return;
            block ??= new MaterialPropertyBlock();
            Set(markerRing.GetComponent<Renderer>(), color * 0.55f);
            Set(markerFill.GetComponent<Renderer>(), color);

            void Set(Renderer r, Color c)
            {
                c.a = 1f;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", c);
                r.SetPropertyBlock(block);
            }
        }

        void HideMarker()
        {
            if (marker == null) return;
            if (marker.parent == null && markerHome != null) marker.SetParent(markerHome, false);
            marker.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (marker != null && marker.gameObject.activeSelf && Time.time >= markerHideAt
                && (!attack.IsRunning || attack.Phase == AttackPhase.Recovery)) HideMarker();
        }

        protected override void OnAttackTick(PhaseEvents events, float dt)
        {
            if (mode == Mode.Jump) JumpTick(events, dt);
            else SlamTick(events, dt);
        }

        void SlamTick(PhaseEvents events, float dt)
        {
            var melee = tuning.melee;
            if ((events & PhaseEvents.EnteredActive) != 0) sweep.Begin();
            if (attack.Phase != AttackPhase.Active && (events & PhaseEvents.EnteredActive) == 0) return;
            float activeTime = melee.timing.active;
            if (activeTime > 0f) agent.Move(transform.forward * (melee.lungeDistance / activeTime * dt));
            sweep.Sweep(transform, Team.Enemy, melee, targetMask);
        }

        void JumpTick(PhaseEvents events, float dt)
        {
            if (attack.Phase == AttackPhase.Windup)
            {
                if (!locked)
                {
                    if (GuardJump.IsLocked(attack.PhaseProgress, tuning.jumpLockFraction))
                    {
                        locked = true;
                        Paint(LockedColor);
                    }
                    else if (target != null && TryChooseLanding(out var point)) landing = point;
                }
                PlaceMarker(attack.PhaseProgress);
                Vector3 to = new Vector3(landing.x, transform.position.y, landing.y) - transform.position;
                FaceTowards(to, dt);
            }
            if ((events & PhaseEvents.EnteredActive) != 0) BeginFlight();
            if (flying && attack.Phase == AttackPhase.Active) Fly(attack.PhaseProgress);
            if ((events & PhaseEvents.EnteredRecovery) != 0 && flying) Land();
        }

        void BeginFlight()
        {
            flying = true;
            flightStart = transform.position;
            agent.updatePosition = false;
            if (!locked) { locked = true; Paint(LockedColor); }
            PlaceMarker(1f);
        }

        void Fly(float t)
        {
            var p = Vector2.Lerp(Flat(flightStart), landing, t);
            transform.position = new Vector3(p.x, flightStart.y + GuardJump.ArcHeight(t, tuning.jumpPeak), p.y);
        }

        void Land()
        {
            var ground = new Vector3(landing.x, flightStart.y, landing.y);
            transform.position = ground;
            EndFlight(ground);
            Feedback.AudioService.Play(SoundCue.GuardLand);
            markerHideAt = Time.time + MarkerHold;
            Paint(Color.white);
            if (target != null && !target.IsDead && GuardJump.InImpact(landing, Flat(target.transform.position), tuning.jumpRadius))
            {
                Vector3 push = CombatMath.Flatten(target.transform.position - ground);
                if (push == Vector3.zero) push = transform.forward;
                target.ReceiveHit(new HitInfo(Team.Enemy, tuning.jumpDamage, push.normalized, tuning.jumpKnockback, name));
            }
        }

        void EndFlight(Vector3 ground)
        {
            flying = false;
            agent.updatePosition = true;
            if (agent.isOnNavMesh) agent.Warp(ground);
            else if (NavMesh.SamplePosition(ground, out var hit, 2f, NavMesh.AllAreas)) agent.Warp(hit.position);
        }

        protected override void OnAttackEnded()
        {
            if (flying)
            {
                // Cortado no ar (morte): cai reto no lugar, sem deixar o agente solto.
                var ground = new Vector3(transform.position.x, flightStart.y, transform.position.z);
                transform.position = ground;
                EndFlight(ground);
            }
            if (mode == Mode.Jump) nextJumpAt = Time.time + tuning.jumpCooldown;
            if (marker != null && marker.gameObject.activeSelf && Time.time >= markerHideAt) HideMarker();
            locked = false;
            mode = Mode.Slam;
        }
    }
}
