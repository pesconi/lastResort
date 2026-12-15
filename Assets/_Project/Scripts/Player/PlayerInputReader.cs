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

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 AimStick => aimStick.ReadValue<Vector2>();
        public Vector2 PointerPosition => pointer.ReadValue<Vector2>();

        /// <summary>Verdadeiro quando o último dispositivo de mira usado foi o mouse.</summary>
        public bool AimingWithPointer { get; private set; } = true;

        void Awake()
        {
            map = new InputActionMap("Combate");

            move = map.AddAction("Mover", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            aimStick = map.AddAction("Mirar", InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");
            pointer = map.AddAction("Ponteiro", InputActionType.PassThrough, "<Pointer>/position", expectedControlLayout: "Vector2");

            attack = map.AddAction("Atacar", InputActionType.Button, "<Mouse>/leftButton");
            attack.AddBinding("<Gamepad>/buttonWest");
            attack.AddBinding("<Gamepad>/rightShoulder");

            dodge = map.AddAction("Esquivar", InputActionType.Button, "<Keyboard>/space");
            dodge.AddBinding("<Mouse>/rightButton");
            dodge.AddBinding("<Gamepad>/buttonSouth");
            dodge.AddBinding("<Gamepad>/leftShoulder");

            attack.performed += OnAttack;
            dodge.performed += OnDodge;
            pointer.performed += OnPointerMoved;
        }

        void OnEnable() => map.Enable();
        void OnDisable() => map.Disable();

        void OnDestroy()
        {
            attack.performed -= OnAttack;
            dodge.performed -= OnDodge;
            pointer.performed -= OnPointerMoved;
            map.Dispose();
        }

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
