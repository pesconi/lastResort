using UnityEngine;
using UnityEngine.InputSystem;

namespace LastResort.Player
{
    /// <summary>
    /// Entrada do jogador pelo Input System: teclado e mouse ou controle.
    /// Ataque e esquiva ficam guardados por um instante (buffer) para o aperto antecipado contar.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        const float StickDeadZone = 0.25f;

        InputActionMap map;
        InputAction move, aimStick, pointer, attack, dodge;
        float attackPressedAt = float.NegativeInfinity;
        float dodgePressedAt = float.NegativeInfinity;

        Vector2 scriptedMove, scriptedAim;

        /// <summary>Entrada de um piloto automático (só ferramenta de teste: <c>Diagnostics.AutoPlay</c>); sem ela vale o teclado e o controle.</summary>
        public bool Scripted { get; private set; }

        public Vector2 Move => Scripted ? scriptedMove : move.ReadValue<Vector2>();
        public Vector2 AimStick => Scripted ? scriptedAim : aimStick.ReadValue<Vector2>();
        public Vector2 PointerPosition => pointer.ReadValue<Vector2>();

        /// <summary>Verdadeiro quando o último dispositivo de mira usado foi o mouse.</summary>
        public bool AimingWithPointer { get; private set; } = true;

        void Awake()
        {
            map = ControlScheme.CreateMap();
            move = map.FindAction(ControlScheme.MoveAction);
            aimStick = map.FindAction(ControlScheme.AimAction);
            pointer = map.FindAction(ControlScheme.PointerAction);
            attack = map.FindAction(ControlScheme.AttackAction);
            dodge = map.FindAction(ControlScheme.DodgeAction);

            attack.performed += OnAttack;
            dodge.performed += OnDodge;
            pointer.performed += OnPointerMoved;
        }

        void OnEnable()
        {
            ControlScheme.Apply(map);
            ControlScheme.Changed += ReapplyBindings;
            map.Enable();
        }

        void OnDisable()
        {
            ControlScheme.Changed -= ReapplyBindings;
            map.Disable();
        }

        /// <summary>O jogador trocou uma tecla (pela pausa): vale já.</summary>
        void ReapplyBindings() => ControlScheme.Apply(map);

        void OnDestroy()
        {
            attack.performed -= OnAttack;
            dodge.performed -= OnDodge;
            pointer.performed -= OnPointerMoved;
            map.Dispose();
        }

        /// <summary>Piloto automático: anda e mira como se fossem o direcional e o analógico de mira (espaço da tela).</summary>
        public void Script(Vector2 moveInput, Vector2 aimInput)
        {
            Scripted = true;
            scriptedMove = moveInput;
            scriptedAim = aimInput;
            AimingWithPointer = false;
        }

        /// <summary>Piloto automático: aperta o ataque (entra no buffer como um aperto de verdade).</summary>
        public void ScriptAttack() => attackPressedAt = Time.time;

        /// <summary>Piloto automático: aperta a esquiva (entra no buffer como um aperto de verdade).</summary>
        public void ScriptDodge() => dodgePressedAt = Time.time;

        public void EndScript() => Scripted = false;

        void Update()
        {
            if (AimStick.sqrMagnitude > StickDeadZone * StickDeadZone) AimingWithPointer = false;
        }

        void OnAttack(InputAction.CallbackContext _) => attackPressedAt = Time.time;
        void OnDodge(InputAction.CallbackContext _) => dodgePressedAt = Time.time;

        void OnPointerMoved(InputAction.CallbackContext ctx)
        {
            if (ctx.control.device is Mouse mouse && mouse.delta.ReadValue().sqrMagnitude > 0f) AimingWithPointer = true;
        }

        /// <summary>Consome um ataque apertado dentro da janela de buffer.</summary>
        public bool ConsumeAttack(float buffer) => Consume(ref attackPressedAt, buffer);

        /// <summary>Consome uma esquiva apertada dentro da janela de buffer.</summary>
        public bool ConsumeDodge(float buffer) => Consume(ref dodgePressedAt, buffer);

        static bool Consume(ref float pressedAt, float buffer)
        {
            if (Time.time - pressedAt > buffer) return false;
            pressedAt = float.NegativeInfinity;
            return true;
        }
    }
}
