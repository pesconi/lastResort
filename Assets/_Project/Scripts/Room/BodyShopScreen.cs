using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using LastResort.Feedback;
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
        const float Row = 34f;

        [SerializeField] private RoomDirector director;
        [SerializeField] private PlayerController player;

        int selected;
        int openedFrame;
        bool ownsTime;
        string message = "";
        float messageAt = -10f;
        readonly List<UpgradeLine> lines = new List<UpgradeLine>();
        GUIStyle title, rowStyle, rowSelected, big, text, lineStyle, hint, small;

        public bool IsShowing { get; private set; }
        public int Selected => selected;
        public string Message => message;
        public IReadOnlyList<UpgradeLine> Lines => lines;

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
            AudioService.Play(SoundCue.MenuConfirm);
        }

        public void Close()
        {
            if (!IsShowing) return;
            IsShowing = false;
            // O tempo volta no LateUpdate: a pausa (Esc) não abre no mesmo quadro em que esta tela fecha.
        }

        BodyUpgradeData[] Items => BodyState.Catalog.upgrades;

        void Refresh()
        {
            lines.Clear();
            var item = Items[selected];
            lines.AddRange(BodyShop.Describe(player.BaseTuningWithoutBody, BodyState.Catalog, BodyState.Data, item));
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
            int before = selected;
            selected = MenuInput.Navigate(selected, Items.Length, null);
            if (selected != before) Refresh();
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
        }

        void OnGUI()
        {
            if (LastResort.Style.MemoryOverlay.AnyShowing) return; // a memória ocupa a tela inteira: sem HUD nem dicas por cima
            if (director == null || player == null || BodyState.Catalog == null) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                rowStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.MiddleLeft, richText = true };
                rowSelected = new GUIStyle(rowStyle) { fontStyle = FontStyle.Bold };
                big = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperLeft, wordWrap = true };
                text = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.UpperLeft, wordWrap = true };
                lineStyle = new GUIStyle(GUI.skin.label) { fontSize = 17, alignment = TextAnchor.UpperLeft, richText = true };
                hint = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
                small = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter, richText = true };
            }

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

            GUI.depth = -100; // por cima das linhas do HUD
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.78f));
            GUI.Label(new Rect(0, Screen.height * 0.06f, Screen.width, 44), "Melhorias do corpo", title);
            GUI.Label(new Rect(0, Screen.height * 0.06f + 40, Screen.width, 26),
                "Saldo: <b>" + BodyState.Currency + " " + BodyState.CurrencyName + "</b>  ·  valem desde o começo de toda tentativa", small);

            float listW = Mathf.Min(430f, Screen.width * 0.46f), detailW = Mathf.Min(430f, Screen.width * 0.4f);
            float x = (Screen.width - listW - detailW - 30f) * 0.5f, y = Screen.height * 0.06f + 84f;
            var items = Items;
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var area = new Rect(x, y + i * Row, listW, Row - 2f);
                bool active = i == selected;
                Fill(area, active ? new Color(0.95f, 0.55f, 0.2f, 0.85f) : new Color(0.12f, 0.14f, 0.17f, 0.9f));
                int level = BodyState.Level(item), cost = BodyShop.NextCost(item, BodyState.Data);
                string price = cost < 0 ? "máx." : cost + "";
                bool afford = cost >= 0 && BodyState.Currency >= cost;
                string tone = cost < 0 ? "#AAAAAA" : afford ? "#8CFF9E" : "#FF9A9A";
                GUI.Label(new Rect(area.x + 8, area.y, area.width * 0.58f, area.height), item.displayName, active ? rowSelected : rowStyle);
                GUI.Label(new Rect(area.x + area.width * 0.6f, area.y, area.width * 0.18f, area.height), level + "/" + item.MaxLevel, rowStyle);
                GUI.Label(new Rect(area.x + area.width * 0.78f, area.y, area.width * 0.2f, area.height), "<color=" + tone + ">" + price + "</color>", rowStyle);
                if (GUI.Button(area, GUIContent.none, GUIStyle.none) && selected != i) { selected = i; Refresh(); AudioService.Play(SoundCue.MenuMove); }
            }

            var detail = new Rect(x + listW + 30f, y, detailW, items.Length * Row);
            Fill(detail, new Color(0.12f, 0.14f, 0.17f, 0.95f));
            var sel = items[selected];
            var stat = sel.modifiersPerLevel != null && sel.modifiersPerLevel.Length > 0 ? sel.modifiersPerLevel[0].stat : UpgradeStat.MaxHealth;
            GUI.DrawTexture(new Rect(detail.x + 14, detail.y + 14, 48, 48), UpgradeIcons.For(stat), ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(detail.x + 74, detail.y + 14, detail.width - 88, 56), sel.displayName, big);
            GUI.Label(new Rect(detail.x + 14, detail.y + 80, detail.width - 28, 80), sel.description, text);
            float ly = detail.y + 170;
            for (int l = 0; l < lines.Count; l++)
            {
                string tone = lines[l].better ? "#8CFF9E" : "#FF9A9A";
                GUI.Label(new Rect(detail.x + 14, ly + l * 26f, detail.width - 28, 26),
                    lines[l].label + ": " + lines[l].before + " → <color=" + tone + "><b>" + lines[l].after + "</b></color>", lineStyle);
            }
            int next = BodyShop.NextCost(sel, BodyState.Data);
            string buy = next < 0 ? "Nível máximo" : "Comprar nível " + (BodyState.Level(sel) + 1) + " por " + next;
            if (GUI.Button(new Rect(detail.x + 14, detail.yMax - 56, detail.width - 28, 42), buy)) BuySelected();
            if (Time.unscaledTime - messageAt < 3f)
                GUI.Label(new Rect(x, y + items.Length * Row + 8, listW + detailW + 30f, 26), message, hint);
            GUI.Label(new Rect(0, Screen.height - 54, Screen.width, 24),
                "Cima/baixo escolhe · Enter ou A/X compra · Esc, B ou Y fecha · as compras ficam depois de morrer", hint);
        }

        static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
