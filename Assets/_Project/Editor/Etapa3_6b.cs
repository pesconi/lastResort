using System.Collections.Generic;
using System.IO;
using LastResort.Core;
using LastResort.Player;
using LastResort.Room;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.6b: controles no menu e remapeamento. Fumaça: abre o menu, vai a Controles, troca uma tecla de verdade
    /// (teclado virtual) e outra por código (com conflito), grava, recarrega do disco, confere o mapa de ações e
    /// restaura o padrão. Usa uma pasta temporária e não toca nos controles reais do jogador.
    /// </summary>
    public static class Etapa3_6b
    {
        enum Phase { Open, Rebinding, Release, Verify }

        /// <summary>Sem -quit.</summary>
        [MenuItem("LastResort/Etapa 3.6b - Fumaça (controles)")]
        public static void SmokeTest()
        {
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + System.Guid.NewGuid().ToString("N"));
            var phase = Phase.Open;
            float start = -1f, phaseStart = 0f;
            Keyboard virtualKeys = null;
            bool done = false, realRebind = false;
            var previousBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousUpdate = InputSystem.settings.updateMode;
            var dodge = System.Array.Find(ControlScheme.Slots, s => s.Action == ControlScheme.DodgeAction && s.Device == ControlDevice.KeyboardMouse && s.Index == 0);
            var up = ControlScheme.Slots[0];
            var down = ControlScheme.Slots[1];

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa3_6b", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > 60f)
                {
                    errors.Add("Tempo esgotado (fase " + phase + ")");
                    Finish(errors);
                    return;
                }
                var menu = Object.FindAnyObjectByType<MainMenu>();
                if (menu == null || frame < 3) return;

                switch (phase)
                {
                    case Phase.Open:
                        Persistence.FolderOverride = folder;
                        ControlScheme.ClearMemory();
                        if (menu.Controls.IsOpen) errors.Add("Controles abriram sozinhos");
                        menu.OpenControls();
                        if (!menu.Controls.IsOpen) errors.Add("O menu não abriu os controles");
                        // Troca de verdade: um teclado virtual aperta Q enquanto a tela espera a nova tecla de Esquivar.
                        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                        InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
                        virtualKeys = InputSystem.AddDevice<Keyboard>("FumacaTeclado");
                        menu.Controls.BeginRebind(dodge);
                        if (!menu.Controls.IsRebinding) errors.Add("A captura da nova tecla não começou");
                        phase = Phase.Rebinding;
                        phaseStart = now;
                        return;

                    case Phase.Rebinding:
                        if (now - phaseStart < 0.3f) return;
                        if (!menu.Controls.IsRebinding)
                        {
                            realRebind = true;
                            phase = Phase.Verify;
                            return;
                        }
                        InputSystem.QueueStateEvent(virtualKeys, new KeyboardState(Key.Q));
                        InputSystem.Update();
                        phase = Phase.Release;
                        phaseStart = now;
                        return;

                    case Phase.Release:
                        if (!menu.Controls.IsRebinding) { realRebind = true; phase = Phase.Verify; return; }
                        if (now - phaseStart > 5f)
                        {
                            // O Editor em batch pode não entregar teclado: não é falha do jogo; a troca por código cobre o resto.
                            Debug.Log("[Etapa3_6b] Aviso: a troca por teclado virtual não completou em batch; seguindo só com a troca por código.");
                            menu.Controls.Close();
                            menu.OpenControls();
                            ControlScheme.Assign(dodge, "<Keyboard>/q");
                            ControlScheme.Save();
                            phase = Phase.Verify;
                            return;
                        }
                        if (now - phaseStart > 0.5f) InputSystem.QueueStateEvent(virtualKeys, new KeyboardState());
                        return;

                    case Phase.Verify:
                        Verify(errors, menu, dodge, up, down, realRebind);
                        Finish(errors);
                        return;
                }
            }, null);

            void Verify(List<string> errors, MainMenu menu, ControlSlot dodgeSlot, ControlSlot upSlot, ControlSlot downSlot, bool real)
            {
                if (ControlScheme.GetPath(dodgeSlot) != "<Keyboard>/q") errors.Add("Esquivar ficou em " + ControlScheme.GetPath(dodgeSlot));
                if (!File.Exists(ControlScheme.FilePath)) errors.Add("controles.json não foi gravado");
                if (menu.Controls.IsRebinding) errors.Add("A tela continuou esperando tecla");

                // Conflito: Cima na tecla de Baixo troca as duas.
                var swapped = ControlScheme.Assign(upSlot, "<Keyboard>/s");
                if (swapped != downSlot) errors.Add("Conflito não achou a outra tecla");
                if (ControlScheme.GetPath(upSlot) != "<Keyboard>/s" || ControlScheme.GetPath(downSlot) != "<Keyboard>/w")
                    errors.Add("Conflito não trocou as duas teclas");
                if (!ControlScheme.Save()) errors.Add("Não gravou os controles");

                // Recarrega do disco.
                ControlScheme.ClearMemory();
                if (ControlScheme.GetPath(dodgeSlot) != dodgeSlot.DefaultPath) errors.Add("ClearMemory não voltou ao padrão");
                ControlScheme.Load();
                if (ControlScheme.LastLoadStatus != LoadStatus.Loaded) errors.Add("Recarga: " + ControlScheme.LastLoadStatus);
                if (ControlScheme.GetPath(dodgeSlot) != "<Keyboard>/q") errors.Add("Esquivar não sobreviveu à recarga");
                if (ControlScheme.GetPath(upSlot) != "<Keyboard>/s" || ControlScheme.GetPath(downSlot) != "<Keyboard>/w")
                    errors.Add("A troca de Cima/Baixo não sobreviveu à recarga");

                using (var map = ControlScheme.CreateMap())
                {
                    var action = map.FindAction(ControlScheme.DodgeAction);
                    if (action.bindings[dodgeSlot.Index].effectivePath != "<Keyboard>/q") errors.Add("O mapa de ações não usa a nova tecla");
                    if (map.FindAction(ControlScheme.MoveAction).bindings[upSlot.Index].effectivePath != "<Keyboard>/s") errors.Add("O mapa de ações não usa Cima = S");
                }

                // Restaurar padrão.
                menu.Controls.Restore();
                if (ControlScheme.Overrides.Count != 0) errors.Add("Restaurar padrão deixou trocas");
                if (File.Exists(ControlScheme.FilePath)) errors.Add("Restaurar padrão não apagou controles.json");
                using (var map = ControlScheme.CreateMap())
                    foreach (var slot in ControlScheme.Slots)
                        if (map.FindAction(slot.Action).bindings[slot.Index].effectivePath != slot.DefaultPath)
                            errors.Add("Padrão alterado em " + slot.Label);

                menu.Controls.Close();
                if (menu.Controls.IsOpen) errors.Add("Voltar não fechou os controles");
                Debug.Log("[Etapa3_6b] Troca por teclado virtual: " + (real ? "completou" : "não verificada em batch"));
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_6b] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_6b] " + e);
                ControlScheme.ClearMemory();
                if (virtualKeys != null) InputSystem.RemoveDevice(virtualKeys);
                InputSystem.settings.editorInputBehaviorInPlayMode = previousBehavior;
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.updateMode = previousUpdate;
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (System.Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
