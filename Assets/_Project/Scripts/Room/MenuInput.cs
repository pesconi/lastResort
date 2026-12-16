using LastResort.Core;
using LastResort.Feedback;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// Navegação das telas de menu por teclado e controle (o mouse vai pelos botões IMGUI).
    /// Teclado: setas ou W/S, Enter ou Espaço, Esc. Controle: direcional ou analógico, A/X (sul), B/O (leste), Start.
    /// </summary>
    public static class MenuInput
    {
        static Keyboard Keys => Keyboard.current;
        static Gamepad Pad => Gamepad.current;

        public static bool Up =>
            (Keys != null && (Keys.upArrowKey.wasPressedThisFrame || Keys.wKey.wasPressedThisFrame))
            || (Pad != null && (Pad.dpad.up.wasPressedThisFrame || Pad.leftStick.up.wasPressedThisFrame));

        public static bool Down =>
            (Keys != null && (Keys.downArrowKey.wasPressedThisFrame || Keys.sKey.wasPressedThisFrame))
            || (Pad != null && (Pad.dpad.down.wasPressedThisFrame || Pad.leftStick.down.wasPressedThisFrame));

        public static bool Left =>
            (Keys != null && Keys.leftArrowKey.wasPressedThisFrame)
            || (Pad != null && Pad.dpad.left.wasPressedThisFrame);

        public static bool Right =>
            (Keys != null && Keys.rightArrowKey.wasPressedThisFrame)
            || (Pad != null && Pad.dpad.right.wasPressedThisFrame);

        public static bool Confirm =>
            (Keys != null && (Keys.enterKey.wasPressedThisFrame || Keys.numpadEnterKey.wasPressedThisFrame || Keys.spaceKey.wasPressedThisFrame))
            || (Pad != null && Pad.buttonSouth.wasPressedThisFrame);

        public static bool Back =>
            (Keys != null && (Keys.escapeKey.wasPressedThisFrame || Keys.backspaceKey.wasPressedThisFrame))
            || (Pad != null && Pad.buttonEast.wasPressedThisFrame);

        /// <summary>Abrir ou fechar a pausa.</summary>
        public static bool Pause =>
            (Keys != null && Keys.escapeKey.wasPressedThisFrame)
            || (Pad != null && Pad.startButton.wasPressedThisFrame);

        /// <summary>Move a seleção numa lista de <paramref name="count"/> itens, pulando os desabilitados.</summary>
        public static int Navigate(int selected, int count, System.Func<int, bool> enabled)
        {
            int step = Up ? -1 : Down ? 1 : 0;
            if (step == 0 || count <= 0) return selected;
            AudioService.Play(SoundCue.MenuMove);
            int next = selected;
            for (int i = 0; i < count; i++)
            {
                next = (next + step + count) % count;
                if (enabled == null || enabled(next)) return next;
            }
            return selected;
        }
    }
}
