using System;
using System.Collections.Generic;
using System.IO;
using LastResort.Core;
using LastResort.Room;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastResort.Player
{
    /// <summary>Qual conjunto de dispositivos uma tecla do jogo pertence (a tela de controles agrupa e checa conflito por ele).</summary>
    public enum ControlDevice { KeyboardMouse, Gamepad }

    /// <summary>Uma tecla ou botão que o jogador pode trocar.</summary>
    public sealed class ControlSlot
    {
        public readonly string Label, Action, DefaultPath;
        public readonly int Index;
        public readonly ControlDevice Device;

        public ControlSlot(string label, ControlDevice device, string action, int index, string defaultPath)
        {
            Label = label; Device = device; Action = action; Index = index; DefaultPath = defaultPath;
        }
    }

    /// <summary>
    /// Os controles do jogo: monta o mapa de ações (uma só fonte, usada pelo <see cref="PlayerInputReader"/> e pela tela
    /// de controles), guarda as trocas do jogador e as grava em <c>controles.json</c> (<see cref="ControlsStore"/>).
    /// Os padrões são os da etapa 1. Mover pelas setas, a mira (mouse e analógico direito), o analógico esquerdo, a
    /// pausa (Esc/Start), M e 1 a 3 são fixos.
    /// </summary>
    public static class ControlScheme
    {
        public const string MoveAction = "Mover", AimAction = "Mirar", PointerAction = "Ponteiro", AttackAction = "Atacar", DodgeAction = "Esquivar";

        // Índices de ligação dentro de cada ação (ver CreateMap): a ordem lá importa.
        public static readonly ControlSlot[] Slots =
        {
            new ControlSlot("Mover para cima", ControlDevice.KeyboardMouse, MoveAction, 1, "<Keyboard>/w"),
            new ControlSlot("Mover para baixo", ControlDevice.KeyboardMouse, MoveAction, 2, "<Keyboard>/s"),
            new ControlSlot("Mover para a esquerda", ControlDevice.KeyboardMouse, MoveAction, 3, "<Keyboard>/a"),
            new ControlSlot("Mover para a direita", ControlDevice.KeyboardMouse, MoveAction, 4, "<Keyboard>/d"),
            new ControlSlot("Atacar", ControlDevice.KeyboardMouse, AttackAction, 0, "<Mouse>/leftButton"),
            new ControlSlot("Esquivar", ControlDevice.KeyboardMouse, DodgeAction, 0, "<Keyboard>/space"),
            new ControlSlot("Esquivar (segunda opção)", ControlDevice.KeyboardMouse, DodgeAction, 1, "<Mouse>/rightButton"),
            new ControlSlot("Atacar", ControlDevice.Gamepad, AttackAction, 1, "<Gamepad>/buttonWest"),
            new ControlSlot("Atacar (segunda opção)", ControlDevice.Gamepad, AttackAction, 2, "<Gamepad>/rightShoulder"),
            new ControlSlot("Esquivar", ControlDevice.Gamepad, DodgeAction, 2, "<Gamepad>/buttonSouth"),
            new ControlSlot("Esquivar (segunda opção)", ControlDevice.Gamepad, DodgeAction, 3, "<Gamepad>/leftShoulder"),
        };

        static readonly List<ControlOverride> overrides = new List<ControlOverride>();

        /// <summary>Avisa quando as trocas mudam (o leitor de entrada do jogo reaplica no mapa dele).</summary>
        public static event Action Changed;

        public static LoadStatus LastLoadStatus { get; private set; } = LoadStatus.Missing;

        /// <summary>Arquivo das trocas: na mesma pasta do progresso (<see cref="Persistence.Folder"/>).</summary>
        public static string FilePath => Path.Combine(Persistence.Folder, ControlsStore.FileName);

        public static IReadOnlyList<ControlOverride> Overrides => overrides;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            overrides.Clear();
            Changed = null;
            LastLoadStatus = LoadStatus.Missing;
        }

        /// <summary>Carrega as trocas do disco ao iniciar o jogo (também ao abrir uma cena de jogo direto no Editor).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LoadAtStartup() => Load();

        /// <summary>Lê o arquivo e passa a valer. Ausente ou ilegível = padrão (o ilegível ganha cópia <c>.corrompido</c>).</summary>
        public static void Load()
        {
            var list = ControlsStore.Load(FilePath, out var status);
            LastLoadStatus = status;
            if (status == LoadStatus.Corrupted)
                Debug.LogWarning("[ControlScheme] controles.json ilegível; usando os controles padrão.");
            overrides.Clear();
            foreach (var entry in list)
                if (FindSlot(entry.action, entry.index) != null && !(Same(entry.path, DefaultFor(entry))))
                    Put(entry.action, entry.index, entry.path);
            Changed?.Invoke();
        }

        /// <summary>Grava as trocas atuais. Sem nenhuma troca, o arquivo é apagado (padrão = sem arquivo).</summary>
        public static bool Save()
        {
            try
            {
                if (overrides.Count == 0)
                {
                    if (File.Exists(FilePath)) File.Delete(FilePath);
                    return true;
                }
            }
            catch (Exception) { return false; }
            return ControlsStore.Save(FilePath, overrides);
        }

        /// <summary>Esquece as trocas só na memória (não mexe no disco). Usado por testes e fumaças.</summary>
        public static void ClearMemory()
        {
            overrides.Clear();
            Changed?.Invoke();
        }

        /// <summary>Volta tudo ao padrão (na memória; chame <see cref="Save"/> para gravar).</summary>
        public static void RestoreDefaults() => ClearMemory();

        public static ControlSlot FindSlot(string action, int index)
        {
            foreach (var slot in Slots)
                if (slot.Action == action && slot.Index == index) return slot;
            return null;
        }

        static string DefaultFor(ControlOverride entry) => FindSlot(entry.action, entry.index).DefaultPath;

        static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        /// <summary>Caminho em vigor da tecla (a troca do jogador ou o padrão).</summary>
        public static string GetPath(ControlSlot slot)
        {
            foreach (var entry in overrides)
                if (entry.action == slot.Action && entry.index == slot.Index) return entry.path;
            return slot.DefaultPath;
        }

        static void Put(string action, int index, string path)
        {
            overrides.RemoveAll(e => e.action == action && e.index == index);
            overrides.Add(new ControlOverride { action = action, index = index, path = path });
        }

        /// <summary>
        /// Põe <paramref name="path"/> na tecla. Se outra tecla do mesmo tipo de dispositivo já usa o caminho, as duas
        /// trocam de lugar (nada fica sem tecla e nada se repete). Devolve a outra tecla trocada, ou nulo.
        /// </summary>
        public static ControlSlot Assign(ControlSlot slot, string path)
        {
            string old = GetPath(slot);
            ControlSlot swapped = null;
            foreach (var other in Slots)
            {
                if (other == slot || other.Device != slot.Device || !Same(GetPath(other), path)) continue;
                swapped = other;
                SetOrClear(other, old);
                break;
            }
            SetOrClear(slot, path);
            Changed?.Invoke();
            return swapped;
        }

        static void SetOrClear(ControlSlot slot, string path)
        {
            if (Same(path, slot.DefaultPath)) overrides.RemoveAll(e => e.action == slot.Action && e.index == slot.Index);
            else Put(slot.Action, slot.Index, path);
        }

        /// <summary>O mapa de ações do combate, com os padrões e as trocas aplicadas.</summary>
        public static InputActionMap CreateMap()
        {
            var map = new InputActionMap("Combate");

            // Índices: 0 composto WASD, 1..4 suas partes, 5 composto das setas, 6..9 partes, 10 analógico.
            var move = map.AddAction(MoveAction, InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            map.AddAction(AimAction, InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");
            map.AddAction(PointerAction, InputActionType.PassThrough, "<Pointer>/position", expectedControlLayout: "Vector2");

            var attack = map.AddAction(AttackAction, InputActionType.Button, "<Mouse>/leftButton");
            attack.AddBinding("<Gamepad>/buttonWest");
            attack.AddBinding("<Gamepad>/rightShoulder");

            var dodge = map.AddAction(DodgeAction, InputActionType.Button, "<Keyboard>/space");
            dodge.AddBinding("<Mouse>/rightButton");
            dodge.AddBinding("<Gamepad>/buttonSouth");
            dodge.AddBinding("<Gamepad>/leftShoulder");

            Apply(map);
            return map;
        }

        /// <summary>Põe as trocas atuais num mapa (primeiro limpa as anteriores).</summary>
        public static void Apply(InputActionMap map)
        {
            map.RemoveAllBindingOverrides();
            foreach (var entry in overrides)
            {
                var action = map.FindAction(entry.action);
                if (action == null || entry.index >= action.bindings.Count) continue;
                action.ApplyBindingOverride(entry.index, entry.path);
            }
        }

        /// <summary>Texto curto, em português, de um caminho do Input System ("<Keyboard>/w" vira "W").</summary>
        public static string Describe(string path)
        {
            if (string.IsNullOrEmpty(path)) return "-";
            switch (path)
            {
                case "<Mouse>/leftButton": return "Botão esquerdo do mouse";
                case "<Mouse>/rightButton": return "Botão direito do mouse";
                case "<Mouse>/middleButton": return "Botão do meio do mouse";
                case "<Keyboard>/space": return "Espaço";
                case "<Gamepad>/buttonSouth": return "A / X (baixo)";
                case "<Gamepad>/buttonEast": return "B / O (direita)";
                case "<Gamepad>/buttonWest": return "X / Quadrado (esquerda)";
                case "<Gamepad>/buttonNorth": return "Y / Triângulo (cima)";
                case "<Gamepad>/leftShoulder": return "LB / L1";
                case "<Gamepad>/rightShoulder": return "RB / R1";
                case "<Gamepad>/leftTrigger": return "LT / L2";
                case "<Gamepad>/rightTrigger": return "RT / R2";
                case "<Gamepad>/leftStickPress": return "Clique do analógico esquerdo";
                case "<Gamepad>/rightStickPress": return "Clique do analógico direito";
            }
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }
    }
}
