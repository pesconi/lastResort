using LastResort.Core;
using LastResort.Feedback;
using LastResort.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// Tela "Controles" (menu e pausa): lista as teclas e botões atuais e deixa trocar cada uma (Input System,
    /// <c>PerformInteractiveRebinding</c>). Esc (teclado) ou Start (controle) cancela a captura. Tecla repetida
    /// troca de lugar com a outra (<see cref="ControlScheme.Assign"/>). As trocas são gravadas na hora.
    /// Não é um componente: o dono (<see cref="MainMenu"/> ou <see cref="PauseScreen"/>) chama
    /// <see cref="Update"/> e <see cref="Draw"/> enquanto <see cref="IsOpen"/>. IMGUI provisório, como o resto.
    /// </summary>
    public sealed class ControlsScreen
    {
        float RowHeight => Screen.height < 900 ? 26f : 31f;

        InputActionMap map;
        InputActionRebindingExtensions.RebindingOperation operation;
        int selected, openedFrame, endedFrame = -1;
        string message = string.Empty;
        GUIStyle title, button, selectedButton, small, header;

        public bool IsOpen { get; private set; }
        /// <summary>Esperando o jogador apertar a nova tecla.</summary>
        public bool IsRebinding => operation != null;
        public string Message => message;

        const float VolumeStep = 0.1f;

        int RowCount => ControlScheme.Slots.Length + 5;
        int VolumeRow => ControlScheme.Slots.Length;
        int TakenRow => ControlScheme.Slots.Length + 1;
        int DealtRow => ControlScheme.Slots.Length + 2;
        int RestoreRow => ControlScheme.Slots.Length + 3;
        int BackRow => ControlScheme.Slots.Length + 4;

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            selected = 0;
            message = string.Empty;
            openedFrame = Time.frameCount;
            map = ControlScheme.CreateMap();
        }

        public void Close()
        {
            CancelRebind();
            IsOpen = false;
            if (map != null) map.Dispose();
            map = null;
        }

        public void Update()
        {
            if (!IsOpen || Time.frameCount == openedFrame || IsRebinding || Time.frameCount == endedFrame) return;
            if (MenuInput.Back) { Close(); return; }
            selected = MenuInput.Navigate(selected, RowCount, null);
            if (selected == VolumeRow)
            {
                if (MenuInput.Left) ChangeVolume(-VolumeStep);
                else if (MenuInput.Right) ChangeVolume(VolumeStep);
            }
            if (selected == TakenRow || selected == DealtRow)
            {
                if (MenuInput.Left) SetDamageNumber(selected == TakenRow, false);
                else if (MenuInput.Right) SetDamageNumber(selected == TakenRow, true);
            }
            if (MenuInput.Confirm) Activate(selected);
        }

        /// <summary>Liga ou desliga o número de dano tomado (<paramref name="taken"/>) ou causado, e grava em <c>opcoes.json</c>.</summary>
        public void SetDamageNumber(bool taken, bool on)
        {
            if (taken) DisplayOptions.SetShowTaken(on);
            else DisplayOptions.SetShowDealt(on);
            message = (taken ? "Dano tomado" : "Dano causado") + " na tela: " + (on ? "ligado" : "desligado") + ".";
        }

        void Activate(int row)
        {
            AudioService.Play(SoundCue.MenuConfirm);
            if (row == BackRow) Close();
            else if (row == VolumeRow) ChangeVolume(AudioService.Master >= 0.995f ? -1f : VolumeStep);
            else if (row == TakenRow) SetDamageNumber(true, !DisplayOptions.ShowTaken);
            else if (row == DealtRow) SetDamageNumber(false, !DisplayOptions.ShowDealt);
            else if (row == RestoreRow) Restore();
            else BeginRebind(ControlScheme.Slots[row]);
        }

        /// <summary>Soma <paramref name="delta"/> ao volume mestre (em passos de 10%), grava e toca um exemplo.</summary>
        public void ChangeVolume(float delta)
        {
            float volume = Mathf.Round(Mathf.Clamp01(AudioService.Master + delta) * 10f) / 10f;
            AudioService.SetMaster(volume);
            AudioService.Play(SoundCue.EnemyHit);
            message = "Volume: " + Mathf.RoundToInt(AudioService.Master * 100f) + "%.";
        }

        public void Restore()
        {
            ControlScheme.RestoreDefaults();
            ControlScheme.Save();
            message = "Controles restaurados para o padrão.";
        }

        /// <summary>Espera a próxima tecla ou botão do dispositivo da tecla e a coloca nela.</summary>
        public void BeginRebind(ControlSlot slot)
        {
            if (!IsOpen || IsRebinding) return;
            var action = map.FindAction(slot.Action);
            bool pad = slot.Device == ControlDevice.Gamepad;
            var op = action.PerformInteractiveRebinding(slot.Index)
                .WithControlsExcluding("<Pointer>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithMatchingEventsBeingSuppressed()
                .OnMatchWaitForAnother(0.1f)
                .WithCancelingThrough(pad ? "<Gamepad>/start" : "<Keyboard>/escape");
            if (pad)
            {
                op.WithControlsHavingToMatchPath("<Gamepad>/<Button>");
            }
            else
            {
                op.WithControlsHavingToMatchPath("<Keyboard>/<Key>")
                    .WithControlsHavingToMatchPath("<Mouse>/leftButton")
                    .WithControlsHavingToMatchPath("<Mouse>/rightButton")
                    .WithControlsHavingToMatchPath("<Mouse>/middleButton");
            }
            op.OnComplete(o =>
            {
                string path = action.bindings[slot.Index].overridePath;
                EndRebind();
                var swapped = ControlScheme.Assign(slot, path);
                ControlScheme.Save();
                message = slot.Label + ": " + ControlScheme.Describe(path) +
                          (swapped != null ? ". Era de \"" + swapped.Label + "\": as duas trocaram de lugar." : ".");
            });
            op.OnCancel(o =>
            {
                EndRebind();
                message = "Troca cancelada.";
            });
            operation = op;
            message = string.Empty;
            op.Start();
        }

        void EndRebind()
        {
            operation?.Dispose();
            operation = null;
            endedFrame = Time.frameCount;
        }

        void CancelRebind()
        {
            if (operation == null) return;
            operation.Cancel();
        }

        public void Draw()
        {
            if (!IsOpen) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                header = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
                small = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                button = new GUIStyle(GUI.skin.button) { fontSize = 16, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(14, 14, 2, 2) };
                selectedButton = new GUIStyle(button) { fontStyle = FontStyle.Bold };
                selectedButton.normal = selectedButton.hover;
            }

            Color previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.82f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;

            float width = Mathf.Min(560f, Screen.width - 40f), x = (Screen.width - width) * 0.5f;
            float y = Mathf.Max(8f, Screen.height * 0.04f);
            GUI.Label(new Rect(0, y, Screen.width, 44), "Controles", title);
            y += 48f;

            var shownDevice = (ControlDevice)(-1);
            for (int i = 0; i < ControlScheme.Slots.Length; i++)
            {
                var slot = ControlScheme.Slots[i];
                if (slot.Device != shownDevice)
                {
                    shownDevice = slot.Device;
                    GUI.Label(new Rect(x, y, width, 24), slot.Device == ControlDevice.KeyboardMouse ? "Teclado e mouse" : "Controle", header);
                    y += 24f;
                }
                string value = IsRebinding && i == selected ? "pressione a nova tecla..." : ControlScheme.Describe(ControlScheme.GetPath(slot));
                DrawRow(new Rect(x, y, width, RowHeight - 3f), i, slot.Label + ":  " + value);
                y += RowHeight;
            }
            y += 6f;
            GUI.Label(new Rect(x, y, width, 24), "Som e tela", header);
            y += 24f;
            DrawRow(new Rect(x, y, width, RowHeight - 3f), VolumeRow, "Volume:  " + Mathf.RoundToInt(AudioService.Master * 100f) + "%   (setas esquerda e direita ajustam)");
            y += RowHeight;
            DrawRow(new Rect(x, y, width, RowHeight - 3f), TakenRow, "Número do dano que você toma:  " + (DisplayOptions.ShowTaken ? "ligado" : "desligado"));
            y += RowHeight;
            DrawRow(new Rect(x, y, width, RowHeight - 3f), DealtRow, "Número do dano que você causa:  " + (DisplayOptions.ShowDealt ? "ligado" : "desligado"));
            y += RowHeight + 6f;
            DrawRow(new Rect(x, y, width, RowHeight - 3f), RestoreRow, "Restaurar teclas padrão");
            y += RowHeight;
            DrawRow(new Rect(x, y, width, RowHeight - 3f), BackRow, "Voltar");
            y += RowHeight + 6f;

            string status = IsRebinding
                ? "Aperte a nova tecla ou botão. Esc (teclado) ou Start (controle) cancela."
                : message;
            GUI.Label(new Rect(x, y, width, 40), status, small);
            GUI.Label(new Rect(x, y + 40f, width, 60),
                "Fixos: mover também pelas setas · mirar com mouse ou analógico direito · mover com o analógico esquerdo · pausa: Esc ou Start · rever memórias: M · melhorias: 1, 2, 3.\n" +
                "Setas ou direcional escolhem · Enter ou A troca · Esc ou B volta.", small);
        }

        void DrawRow(Rect area, int row, string text)
        {
            if (IsRebinding) GUI.enabled = false;
            bool on = row == selected;
            if (GUI.Button(area, on ? "> " + text : text, on ? selectedButton : button))
            {
                selected = row;
                Activate(row);
            }
            GUI.enabled = true;
        }
    }
}
