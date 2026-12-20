using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Feedback;
using LastResort.Hud;
using LastResort.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastResort.Room
{
    /// <summary>
    /// Tela de compra das melhorias do corpo, só na cápsula (fatia 4.1b). Abre com B (teclado) ou Y/triângulo (controle);
    /// quem quer ir direto à porta nem precisa vê-la (só uma linha de dica). Cima/baixo escolhe, Enter/A compra,
    /// Esc/B/Backspace fecha. Mostra o antes → depois dos números reais do corpo, no padrão da tela de escolha da 3.7c.
    /// </summary>
    public sealed class BodyShopScreen : MonoBehaviour
    {
        [SerializeField] private RoomDirector director;
        [SerializeField] private PlayerController player;

        int selected;
        int openedFrame;
        bool ownsTime;
        string message = "";
        float messageAt = -10f;
        readonly List<UpgradeLine> lines = new List<UpgradeLine>();
        GUIStyle hint;
        readonly ChoiceBackdrop backdrop = new ChoiceBackdrop();
        readonly BodyShopView view = new BodyShopView();
        Vector2 lastMouse;

        public bool IsShowing { get; private set; }
        public int Selected => selected;
        public string Message => message;
        public IReadOnlyList<UpgradeLine> Lines => lines;
        /// <summary>O desenho da tela (só leitura, para as fumaças e as capturas).</summary>
        public BodyShopView View => view;
        public bool HasBackdropBlur => backdrop.HasBlur;

        bool CanOpen =>
            !IsShowing && Time.timeScale > 0f && director != null && player != null && !player.IsDead
            && RunState.IsCapsule && director.Status == RoomDirector.Outcome.Cleared && BodyState.Catalog != null;

        public void Open()
        {
            if (!CanOpen) return;
            IsShowing = true;
            selected = 0;
            message = "";
            openedFrame = Time.frameCount;
            Time.timeScale = 0f;
            ownsTime = true;
            Refresh();
            var mouse = Mouse.current;
            lastMouse = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            backdrop.Show(transform);
            view.Show(transform, Snapshot(), Time.unscaledTime);
            AudioService.Play(SoundCue.MenuConfirm);
        }

        public void Close()
        {
            if (!IsShowing) return;
            IsShowing = false;
            view.Hide();
            backdrop.Hide();
            // O tempo volta no LateUpdate: a pausa (Esc) não abre no mesmo quadro em que esta tela fecha.
        }

        BodyUpgradeData[] Items => BodyState.Catalog.upgrades;

        void Refresh()
        {
            lines.Clear();
            var item = Items[selected];
            lines.AddRange(BodyShop.Describe(player.BaseTuningWithoutBody, BodyState.Catalog, BodyState.Data, item));
        }

        void Redraw(bool spin)
        {
            if (IsShowing) view.Render(Snapshot(), Time.unscaledTime, spin);
        }

        /// <summary>O quadro da tela de compra: a lista, a escolhida e os números dela, tudo pronto para o desenho.</summary>
        public BodyShopSnapshot Snapshot()
        {
            var snap = new BodyShopSnapshot { selected = selected, balance = BodyState.Currency + " " + BodyState.CurrencyName };
            foreach (var item in Items)
            {
                int cost = BodyShop.NextCost(item, BodyState.Data);
                snap.items.Add(new ShopItem
                {
                    name = item.displayName, level = BodyState.Level(item), maxLevel = item.MaxLevel,
                    price = cost < 0 ? "máx." : cost.ToString(), tone = cost < 0 ? 0 : BodyState.Currency >= cost ? 1 : 2,
                });
            }
            var sel = Items[selected];
            int next = BodyShop.NextCost(sel, BodyState.Data);
            int owned = BodyState.Level(sel);
            snap.detailName = sel.displayName;
            snap.detailLevel = owned >= sel.MaxLevel ? "Nível máximo (" + owned + "/" + sel.MaxLevel + ")" : "Nível " + owned + " → " + (owned + 1) + "  (de " + sel.MaxLevel + ")";
            snap.description = sel.description;
            snap.iconStat = sel.modifiersPerLevel != null && sel.modifiersPerLevel.Length > 0 ? sel.modifiersPerLevel[0].stat : UpgradeStat.MaxHealth;
            foreach (var line in lines) snap.rows.Add(ChoiceRow.From(line));
            snap.canBuy = next >= 0 && BodyState.Currency >= next;
            snap.buy = next < 0 ? "NÍVEL MÁXIMO" : "COMPRAR NÍVEL " + (owned + 1) + " · " + next;
            snap.message = Time.unscaledTime - messageAt < 3f ? message : "";
            return snap;
        }

        /// <summary>Compra o próximo nível da melhoria escolhida e aplica no corpo na hora.</summary>
        public BuyResult BuySelected()
        {
            var item = Items[selected];
            var result = BodyState.Buy(item.id);
            switch (result)
            {
                case BuyResult.Bought:
                    message = item.displayName + ": nível " + BodyState.Level(item) + " comprado";
                    AudioService.Play(SoundCue.UpgradeChosen);
                    player.ApplyBody(BodyState.Modifiers());
                    AttemptLog.BodyChanged();
                    break;
                case BuyResult.NoCurrency:
                    message = "Faltam " + (BodyShop.NextCost(item, BodyState.Data) - BodyState.Currency) + " " + BodyState.CurrencyName;
                    AudioService.Play(SoundCue.MenuMove);
                    break;
                case BuyResult.MaxLevel:
                    message = item.displayName + " já está no nível máximo";
                    break;
            }
            messageAt = Time.unscaledTime;
            Refresh();
            Redraw(false);
            return result;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if (!IsShowing)
            {
                bool open = (keyboard != null && keyboard.bKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame);
                if (open) Open();
                return;
            }
            if (Time.frameCount == openedFrame) return;
            if (MenuInput.Back || (keyboard != null && keyboard.bKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))
            {
                Close();
                return;
            }
            view.Tick(Time.unscaledTime);
            int before = selected;
            selected = MenuInput.Navigate(selected, Items.Length, null);
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var position = mouse.position.ReadValue();
                if ((position - lastMouse).sqrMagnitude > 4f)
                {
                    lastMouse = position;
                    int over = view.RowAt(position);
                    if (over >= 0) selected = over;
                }
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    int at = view.RowAt(position);
                    if (at >= 0) selected = at;
                    if (at < 0 && view.OverBuy(position)) BuySelected();
                }
            }
            if (selected != before)
            {
                Refresh();
                Redraw(true);
            }
            if (MenuInput.Confirm) BuySelected();
        }

        void LateUpdate()
        {
            if (IsShowing) Time.timeScale = 0f;
            else if (ownsTime)
            {
                ownsTime = false;
                Time.timeScale = 1f;
            }
        }

        void OnDisable()
        {
            if (ownsTime) Time.timeScale = 1f;
            ownsTime = false;
            IsShowing = false;
            view.Hide();
            backdrop.Hide();
        }

        void OnDestroy()
        {
            view.Destroy();
            backdrop.Destroy();
        }

        void OnGUI()
        {
            if (LastResort.Style.MemoryOverlay.AnyShowing) return; // a memória ocupa a tela inteira: sem HUD nem dicas por cima
            if (director == null || player == null || BodyState.Catalog == null) return;
            if (hint == null) hint = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };

            if (!IsShowing)
            {
                if (!RunState.IsCapsule || director.Status != RoomDirector.Outcome.Cleared || Time.timeScale <= 0f) return;
                string line = "B (controle: Y): melhorias do corpo  ·  " + BodyState.Currency + " " + BodyState.CurrencyName;
                var last = AttemptLog.Last;
                if (last != null && last.currencyEarned > 0 && Time.timeSinceLevelLoad < 12f)
                    line += "\nA tentativa anterior rendeu +" + last.currencyEarned + " " + BodyState.CurrencyName;
                var below = LastResort.Hud.HudLayout.SubBanner(LastResort.Hud.HudLayout.CanvasSize(Screen.width, Screen.height));
                GUI.Label(LastResort.Hud.HudLayout.ToScreen(below, Screen.width, Screen.height), line, hint); // logo abaixo do aviso da porta; a Voz fica embaixo
                return;
            }
            // Aberta, a tela é toda em uGUI (BodyShopView): nada em IMGUI.
        }
    }
}
