using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using UnityEngine;

namespace LastResort.Style
{
    /// <summary>
    /// Acertos do modelo do comandante com o combate, só visuais: o passo manco do clipe anda junto com o tranco da velocidade
    /// (<see cref="LimpGait.Cycle"/>, em que zero é a perna boa tocando o chão) e, na varredura, o desenho gira o que faltar para a muleta
    /// apontar para onde o facho está batendo. Lê o combate e mexe apenas no filho visual; a raiz, os alcances e os tempos não mudam.
    /// </summary>
    [DefaultExecutionOrder(210)] // depois do CharacterAnimator, que escolhe o estado e o ritmo do clipe
    [RequireComponent(typeof(CharacterAnimator))]
    public sealed class CommanderPose : MonoBehaviour
    {
        const string MoveClip = "correr";
        static readonly int MoveState = Animator.StringToHash(MoveClip);
        /// <summary>Parte final do aviso em que o giro entra e parte da recuperação em que ele sai.</summary>
        const float TurnIn = 0.35f, TurnOut = 0.22f;
        /// <summary>Quanto o ritmo do clipe corrige por ciclo de atraso, e o teto da correção.</summary>
        const float PhaseGain = 2.5f, PhaseCorrection = 0.6f;

        [Tooltip("Osso que leva a muleta.")]
        [SerializeField] private Transform crutch;
        [Tooltip("Ponta de baixo da muleta, no espaço do osso (medida na montagem).")]
        [SerializeField] private Vector3 tip;

        CharacterAnimator body;
        CommanderEnemy enemy;
        LimpGait gait;

        /// <summary>Giro do desenho em relação à raiz agora, em graus (conferência).</summary>
        public float Turn { get; private set; }
        /// <summary>Ângulo entre a muleta e o facho agora, em graus, só durante a varredura (conferência).</summary>
        public float SweepError { get; private set; }
        /// <summary>Atraso do passo do clipe em relação ao manco do combate, de -0,5 a 0,5 ciclo (conferência).</summary>
        public float StepError { get; private set; }
        public Vector3 Tip => crutch.TransformPoint(tip);

        public void Set(Transform bone, Vector3 localTip)
        {
            crutch = bone;
            tip = localTip;
        }

        void Awake()
        {
            body = GetComponent<CharacterAnimator>();
            enemy = GetComponentInParent<CommanderEnemy>();
            gait = GetComponentInParent<LimpGait>();
            if (gait != null) body.MoveOffset = () => Mathf.Repeat(gait.Cycle, 1f);
        }

        void Update()
        {
            StepError = 0f;
            if (enemy == null || gait == null || body.Act != CharacterAct.Move) return;
            var animator = body.Animator;
            var state = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            if (state.shortNameHash != MoveState) return;
            StepError = Mathf.Repeat(gait.Cycle - state.normalizedTime + 0.5f, 1f) - 0.5f;
            float rate = animator.GetFloat(CharacterAnimator.MoveRate);
            animator.SetFloat(CharacterAnimator.MoveRate, rate * (1f + Mathf.Clamp(StepError * PhaseGain, -PhaseCorrection, PhaseCorrection)));
        }

        void LateUpdate()
        {
            if (enemy == null || transform.parent == null) return; // morto: o corpo já se soltou e fica como caiu
            transform.localRotation = Quaternion.identity;
            Turn = SweepError = 0f;
            float weight = Weight();
            if (weight <= 0f) return;
            Vector3 to = transform.parent.InverseTransformPoint(Tip);
            float missing = Mathf.DeltaAngle(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, enemy.SweepAngle);
            Turn = missing * weight;
            SweepError = missing - Turn;
            transform.localRotation = Quaternion.Euler(0f, Turn, 0f);
        }

        float Weight()
        {
            if (enemy.Combatant.IsDead || enemy.Current != CommanderMove.Sweep) return 0f;
            EnemyBrain brain = enemy; // no chefão, Phase é a fase da luta; a do golpe é a da base
            float at = brain.PhaseProgress;
            return brain.Phase switch
            {
                AttackPhase.Windup => Mathf.SmoothStep(0f, 1f, (at - 1f + TurnIn) / TurnIn),
                AttackPhase.Active => 1f,
                AttackPhase.Recovery => 1f - Mathf.SmoothStep(0f, 1f, at / TurnOut),
                _ => 0f,
            };
        }
    }
}
