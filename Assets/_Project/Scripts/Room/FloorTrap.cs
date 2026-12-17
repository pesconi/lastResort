using System.Collections.Generic;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// Placa de armadilha no chão da sala do chefão 1 (3.7d). Parada fica escura; no aviso pisca em laranja; ativa fica
    /// vermelha e fere o jogador que estiver em cima (um golpe por ativação; a esquiva atravessa). Só roda com o chefe
    /// vivo; a sala só está ativa quando é a atual, então fora dela não faz nada. Números em <see cref="TrapTuning"/>.
    /// </summary>
    public sealed class FloorTrap : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly List<FloorTrap> all = new List<FloorTrap>();

        [SerializeField] private TrapTuning tuning;
        [Tooltip("Número da placa: escolhe o atraso do primeiro aviso.")]
        [SerializeField] private int index;
        [SerializeField] private Renderer plate;
        [SerializeField] private LayerMask targets = 1 << 8;

        readonly Collider[] found = new Collider[8];
        readonly HashSet<Combatant> hitThisActivation = new HashSet<Combatant>();
        MaterialPropertyBlock block;
        TrapCycle cycle;

        /// <summary>Placas vivas na cena (para a fumaça).</summary>
        public static IReadOnlyList<FloorTrap> All => all;
        public TrapState State => cycle != null ? cycle.State : TrapState.Idle;
        public int Activations => cycle != null ? cycle.Activations : 0;
        /// <summary>Golpes que a placa acertou.</summary>
        public int HitsDealt { get; private set; }
        /// <summary>Vezes que a placa entrou em aviso.</summary>
        public int Warnings { get; private set; }
        public float Size => tuning != null ? tuning.plateSize : 2f;

        void OnEnable()
        {
            all.Add(this);
            cycle = new TrapCycle(tuning != null ? tuning.FirstIdle(index) : 3f);
            Paint(TrapState.Idle, 0f);
        }

        void OnDisable() => all.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        void Update()
        {
            if (tuning == null) return;
            var boss = BossEnemy.Active;
            if (boss == null || boss.Combatant.IsDead || !boss.gameObject.activeInHierarchy)
            {
                if (cycle.State != TrapState.Idle) cycle = new TrapCycle(tuning.FirstIdle(index));
                Paint(TrapState.Idle, 0f);
                return;
            }

            if (cycle.Tick(Time.deltaTime, tuning.IdleSeconds(boss.Phase), tuning.warnSeconds, tuning.activeSeconds))
            {
                hitThisActivation.Clear();
                if (cycle.State == TrapState.Warn) Warnings++;
            }
            if (cycle.State == TrapState.Active) Strike();
            Paint(cycle.State, cycle.Progress);
        }

        void Strike()
        {
            float half = tuning.plateSize * 0.5f;
            int n = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up * 0.9f, new Vector3(half, 0.9f, half), found,
                transform.rotation, targets, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (!CombatantRegistry.TryGet(found[i], out var target) || target.Team != Team.Player) continue;
                if (hitThisActivation.Contains(target)) continue;
                Vector3 away = target.transform.position - transform.position;
                away.y = 0f;
                var hit = new HitInfo(Team.Enemy, tuning.damage, away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.forward,
                    tuning.knockback, "Armadilha");
                if (target.ReceiveHit(hit))
                {
                    hitThisActivation.Add(target);
                    HitsDealt++;
                }
            }
        }

        void Paint(TrapState state, float progress)
        {
            if (plate == null) return;
            block ??= new MaterialPropertyBlock();
            Color color;
            float glow;
            switch (state)
            {
                case TrapState.Warn:
                    // Pisca cada vez mais rápido até ferir.
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * Mathf.Lerp(8f, 22f, progress));
                    color = Color.Lerp(tuning.idleColor, tuning.warnColor, Mathf.Lerp(0.35f, 1f, pulse));
                    glow = tuning.glow * pulse;
                    break;
                case TrapState.Active:
                    color = tuning.activeColor;
                    glow = tuning.glow * 1.5f;
                    break;
                default:
                    color = tuning != null ? tuning.idleColor : Color.gray;
                    glow = 0f;
                    break;
            }
            plate.GetPropertyBlock(block);
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissionId, color * glow);
            plate.SetPropertyBlock(block);
        }
    }
}
