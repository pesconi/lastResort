using System.Collections.Generic;
using LastResort.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>
    /// O desenho da tela de compra do corpo (4.3e), no mesmo visual da escolha: lista de melhorias com nível e preço à
    /// esquerda, detalhe com ícone em hexágono, números com barrinha antes/depois e o botão de compra à direita.
    /// Refaz o quadro quando algo muda (escolha, compra, mensagem); o giro dos números e a entrada da lista usam tempo real.
    /// </summary>
    public sealed class BodyShopView
    {
        public const int SortingOrder = 60;

        GameObject root;
        RectTransform content;
        BodyShopSnapshot snapshot;
        readonly List<RectTransform> listRows = new List<RectTransform>();
        readonly List<CanvasGroup> listGroups = new List<CanvasGroup>();
        readonly List<Rect> listAreas = new List<Rect>();
        readonly List<ChoiceWidgets.Row> detailRows = new List<ChoiceWidgets.Row>();
        Rect buyArea;
        float openedAt, selectedAt = -10f;
        Vector2 builtFor;

        public bool Visible => root != null && root.activeSelf;
        public string TitleText { get; private set; } = "";
        public string BuyText => snapshot == null ? "" : snapshot.buy;
        public IEnumerable<string> RowTexts { get { foreach (var r in detailRows) yield return r.value.text; } }
        public float OpenedAt => openedAt;

        public void Show(Transform parent, BodyShopSnapshot data, float now)
        {
            openedAt = now;
            selectedAt = -10f;
            if (root == null)
            {
                root = new GameObject("CompraCorpo", typeof(Canvas), typeof(CanvasScaler));
                root.transform.SetParent(parent, false);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(HudLayout.RefWidth, HudLayout.RefHeight);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            root.SetActive(true);
            Render(data, now, false);
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        public void Destroy()
        {
            if (root != null) Object.Destroy(root);
            root = null;
        }

        public bool AnimationDone(float now) => now - openedAt >= ChoiceMotion.ListEntryEnd(listAreas.Count, 0f) + ChoiceMotion.SpinDuration;

        public int RowAt(Vector2 mouse)
        {
            var point = new Vector2(mouse.x, Screen.height - mouse.y);
            for (int i = 0; i < listAreas.Count; i++)
                if (HudLayout.ToScreen(listAreas[i], Screen.width, Screen.height).Contains(point)) return i;
            return -1;
        }

        public bool OverBuy(Vector2 mouse) =>
            HudLayout.ToScreen(buyArea, Screen.width, Screen.height).Contains(new Vector2(mouse.x, Screen.height - mouse.y));

        /// <summary>Refaz a tela com o estado novo. <paramref name="spin"/>: o número do detalhe gira (a escolha mudou).</summary>
        public void Render(BodyShopSnapshot data, float now, bool spin)
        {
            snapshot = data;
            if (spin) selectedAt = now;
            if (content != null) Object.Destroy(content.gameObject);
            listRows.Clear(); listGroups.Clear(); listAreas.Clear(); detailRows.Clear();
            content = HudUi.Node("Conteudo", root.transform);
            content.anchorMin = Vector2.zero;
            content.anchorMax = Vector2.one;
            content.offsetMin = content.offsetMax = Vector2.zero;
            var canvas = HudLayout.CanvasSize(Screen.width, Screen.height);
            builtFor = canvas;
            var layout = HudLayout.BodyShop(canvas, data.items.Count);

            BuildTitle(layout, data);
            for (int i = 0; i < data.items.Count; i++) BuildListRow(data.items[i], layout.rows[i], i == data.selected);
            BuildDetail(layout.detail, data);
            if (!string.IsNullOrEmpty(data.message))
                HudUi.Write("Mensagem", content, layout.message, 22, ChoiceStyles.Soft, TextAnchor.MiddleCenter, bold: false).text = data.message;
            BuildHint(layout.hint);
            Tick(now);
        }

        void BuildTitle(HudLayout.ShopLayout layout, BodyShopSnapshot data)
        {
            var eyebrow = HudUi.Write("Sobretitulo", content, layout.Eyebrow, 24, new Color(0.45f, 0.82f, 1f), TextAnchor.MiddleCenter, spacing: 10f);
            eyebrow.text = "SALDO  " + data.balance.ToUpperInvariant();
            float half = (eyebrow.preferredWidth + 10f * eyebrow.text.Length) * 0.5f + 24f;
            float cx = layout.Eyebrow.center.x, y = layout.Eyebrow.center.y;
            var lineColor = new Color(0.3f, 0.6f, 0.85f, 0.8f);
            HudUi.Add<Image>("LinhaE", content, new Rect(cx - half - 120f, y, 120f, 2f), lineColor);
            HudUi.Add<Image>("LinhaD", content, new Rect(cx + half, y, 120f, 2f), lineColor);
            var title = HudUi.Write("Titulo", content, layout.Heading, 50, Color.white, TextAnchor.MiddleCenter, spacing: 1.5f);
            title.text = "Melhorias do corpo";
            TitleText = title.text;
        }

        void BuildListRow(ShopItem item, Rect area, bool active)
        {
            var node = HudUi.Node("Linha", content);
            HudUi.Place(node, area);
            var group = node.gameObject.AddComponent<CanvasGroup>();
            var tone = ChoiceStyles.Common;
            var edge = active ? new Color(0.3f, 0.82f, 1f) : tone.edge * 0.75f;
            var panel = HudUi.Panel("Corpo", node, new Rect(0, 0, area.width, area.height), 12f);
            panel.Style(12f, active ? 3f : 2f, active ? new Color(0.06f, 0.14f, 0.22f, 0.95f) : ChoiceStyles.GlassFill, edge);
            HudUi.Write("Nome", node, new Rect(22f, 0, area.width * 0.52f, area.height), 25, active ? Color.white : ChoiceStyles.Soft, TextAnchor.MiddleLeft, bold: active);
            node.Find("Nome").GetComponent<Text>().text = item.name;
            // nível em quadradinhos (cheios = comprados)
            for (int i = 0; i < item.maxLevel; i++)
            {
                var square = new Rect(area.width * 0.58f + i * 22f, area.height * 0.5f - 8f, 16f, 16f);
                if (i < item.level) HudUi.Add<Image>("Nivel", node, square, edge);
                else
                {
                    HudUi.Add<Image>("Nivel", node, square, new Color(1f, 1f, 1f, 0.05f));
                    ChoiceWidgets.Frame(node, square, new Color(edge.r, edge.g, edge.b, 0.5f), 2f);
                }
            }
            var color = item.tone == 0 ? new Color(0.62f, 0.68f, 0.76f) : item.tone == 1 ? ChoiceStyles.Gain : ChoiceStyles.Cost;
            HudUi.Write("Preco", node, new Rect(area.width - 120f, 0, 100f, area.height), 25, color, TextAnchor.MiddleRight).text = item.price;
            listRows.Add(node);
            listGroups.Add(group);
            listAreas.Add(area);
        }

        void BuildDetail(Rect area, BodyShopSnapshot data)
        {
            var node = HudUi.Node("Detalhe", content);
            HudUi.Place(node, area);
            var panel = HudUi.Panel("Corpo", node, new Rect(0, 0, area.width, area.height), 24f);
            panel.Style(24f, 2f, ChoiceStyles.GlassFill, ChoiceStyles.Rare.edge * 0.85f);
            var parts = HudLayout.ShopDetail(area.size, data.rows.Count);
            HudUi.Add<RawImage>("Icone", node, parts.icon, Color.white).texture = LastResort.Data.UpgradeIcons.For(data.iconStat);
            HudUi.Write("Nome", node, parts.name, 36, Color.white, TextAnchor.MiddleLeft, spacing: 0.5f).text = data.detailName;
            HudUi.Write("Nivel", node, parts.level, 21, ChoiceStyles.Rare.label, TextAnchor.MiddleLeft, spacing: 1f, bold: false).text = data.detailLevel;
            var description = HudUi.Write("Descricao", node, parts.description, 22, ChoiceStyles.Soft, TextAnchor.UpperLeft, bold: false);
            description.horizontalOverflow = HorizontalWrapMode.Wrap;
            description.text = data.description;
            for (int i = 0; i < data.rows.Count; i++) detailRows.Add(ChoiceWidgets.BuildRow(node, data.rows[i], parts.rows[i], parts.rowHeight));
            var buy = HudUi.Panel("Comprar", node, parts.buy, 14f);
            buy.Style(14f, 2f, data.canBuy ? new Color(0.06f, 0.2f, 0.13f, 0.95f) : new Color(0.07f, 0.09f, 0.13f, 0.95f),
                data.canBuy ? ChoiceStyles.Gain : new Color(0.4f, 0.45f, 0.52f));
            HudUi.Write("TextoComprar", node, parts.buy, 25, data.canBuy ? ChoiceStyles.Gain : ChoiceStyles.Soft * 0.75f, TextAnchor.MiddleCenter, spacing: 2f).text = data.buy;
            buyArea = new Rect(area.x + parts.buy.x, area.y + parts.buy.y, parts.buy.width, parts.buy.height);
        }

        void BuildHint(Rect area)
        {
            var pieces = new List<ChoiceHint.Piece>
            {
                new ChoiceHint.Piece("↑", true), new ChoiceHint.Piece("↓", true), new ChoiceHint.Piece("escolhe", false),
                new ChoiceHint.Piece("ENTER", true), new ChoiceHint.Piece("compra", false),
                new ChoiceHint.Piece("ESC", true), new ChoiceHint.Piece("ou", false), new ChoiceHint.Piece("B", true), new ChoiceHint.Piece("fecha", false),
                new ChoiceHint.Piece("· controle: direcional, A / X compra, B / Y fecha · as compras ficam depois de morrer", false),
            };
            ChoiceWidgets.Hint(content, area, pieces);
        }

        public void Tick(float now)
        {
            if (root == null || !root.activeSelf) return;
            if (HudLayout.CanvasSize(Screen.width, Screen.height) != builtFor && snapshot != null) { Render(snapshot, now, false); return; }
            float elapsed = now - openedAt;
            for (int i = 0; i < listRows.Count; i++)
            {
                float entry = ChoiceMotion.ListEntry(elapsed, i);
                listGroups[i].alpha = entry;
                var at = listAreas[i];
                at.x -= 40f * (1f - entry);
                HudUi.Place(listRows[i], at);
            }
            float spin = ChoiceMotion.SpinFrom(now - Mathf.Max(selectedAt, openedAt + ChoiceMotion.ListEntryEnd(listAreas.Count, 0f) * 0.4f));
            foreach (var row in detailRows) ChoiceWidgets.ApplyRow(row, spin);
        }
    }
}
