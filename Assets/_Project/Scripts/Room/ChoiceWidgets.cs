using System.Collections.Generic;
using LastResort.Hud;
using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Room
{
    /// <summary>Peças compartilhadas pela tela de escolha e pela tela de compra do corpo (4.3e): quadradinhos de nível, número com barrinha antes/depois, contorno.</summary>
    public static class ChoiceWidgets
    {
        public sealed class Row
        {
            public ChoiceRow data;
            public Text value;
            public Image bar, delta;
            public Rect barArea;
            public string shown = "";
        }

        public static void Squares(Transform parent, ChoiceCardModel model, Rect area, Color tone)
        {
            for (int i = 0; i < model.squares; i++)
            {
                var square = new Rect(area.x + i * 26f, area.y, 20f, 20f);
                var state = model.SquareAt(i);
                if (state == ChoiceCardModel.Square.Owned) HudUi.Add<Image>("Nivel", parent, square, tone);
                else
                {
                    HudUi.Add<Image>("Nivel", parent, square, state == ChoiceCardModel.Square.Gained ? new Color(tone.r, tone.g, tone.b, 0.4f) : new Color(1f, 1f, 1f, 0.05f));
                    Frame(parent, square, state == ChoiceCardModel.Square.Gained ? Color.white : new Color(tone.r, tone.g, tone.b, 0.45f), 2f);
                }
            }
        }

        public static void Frame(Transform parent, Rect r, Color color, float t)
        {
            HudUi.Add<Image>("Contorno", parent, new Rect(r.x, r.y, r.width, t), color);
            HudUi.Add<Image>("Contorno", parent, new Rect(r.x, r.yMax - t, r.width, t), color);
            HudUi.Add<Image>("Contorno", parent, new Rect(r.x, r.y, t, r.height), color);
            HudUi.Add<Image>("Contorno", parent, new Rect(r.xMax - t, r.y, t, r.height), color);
        }

        public static Row BuildRow(Transform parent, ChoiceRow data, Rect area, float rowHeight)
        {
            var row = new Row { data = data };
            float text = rowHeight - 12f;
            int size = Mathf.RoundToInt(Mathf.Clamp(text * 0.72f, 17f, 23f));
            HudUi.Write("Numero", parent, new Rect(area.x, area.y, area.width * 0.5f, text), size, ChoiceStyles.Soft, TextAnchor.MiddleLeft, bold: false).text = data.line.label;
            row.value = HudUi.Write("Valor", parent, new Rect(area.x + area.width * 0.4f, area.y, area.width * 0.6f, text), size + 1, Color.white, TextAnchor.MiddleRight);
            row.barArea = new Rect(area.x, area.y + rowHeight - 9f, area.width, 6f);
            HudUi.Add<Image>("Trilho", parent, row.barArea, new Color(0.16f, 0.22f, 0.3f, 0.9f));
            row.bar = HudUi.Add<Image>("Base", parent, row.barArea, new Color(0.62f, 0.7f, 0.8f, 0.9f));
            row.delta = HudUi.Add<Image>("Muda", parent, row.barArea, data.Better ? ChoiceStyles.Gain : ChoiceStyles.Cost);
            return row;
        }

        /// <summary>Mostra o número no ponto do giro (0 = valor antigo, 1 = novo) e estica a barrinha até lá.</summary>
        public static void ApplyRow(Row row, float progress)
        {
            string current = row.data.Shown(progress);
            string tone = row.data.Better ? "#5CF291" : "#FF6B61";
            string text = "<color=#9FB0C4>" + row.data.line.before + " →</color> <b><color=" + tone + ">" + current + "</color></b>";
            if (text != row.shown)
            {
                row.shown = text;
                row.value.text = text;
            }
            float from = row.data.beforeFill, to = Mathf.Lerp(row.data.beforeFill, row.data.afterFill, progress);
            float low = Mathf.Min(from, to), high = Mathf.Max(from, to);
            HudUi.Place(row.bar.rectTransform, new Rect(row.barArea.x, row.barArea.y, row.barArea.width * low, row.barArea.height));
            HudUi.Place(row.delta.rectTransform, new Rect(row.barArea.x + row.barArea.width * low, row.barArea.y, row.barArea.width * (high - low), row.barArea.height));
        }

        /// <summary>A linha de ajuda de baixo: texto e as teclas desenhadas em caixinha, centrada em <paramref name="area"/>.</summary>
        public static void Hint(Transform parent, Rect area, List<ChoiceHint.Piece> pieces)
        {
            var texts = new List<(Text text, bool key, float width)>();
            float total = 0f;
            foreach (var piece in pieces)
            {
                var text = HudUi.Write("Dica", parent, new Rect(0, area.y, 10, area.height), 21, piece.key ? Color.white : ChoiceStyles.Soft, TextAnchor.MiddleCenter, bold: piece.key);
                text.text = piece.text;
                float width = piece.key ? Mathf.Max(34f, text.preferredWidth + 18f) : text.preferredWidth;
                texts.Add((text, piece.key, width));
                total += width + 10f;
            }
            float x = area.center.x - (total - 10f) * 0.5f;
            foreach (var (text, key, width) in texts)
            {
                if (key)
                {
                    var chip = HudUi.Panel("Chave", parent, new Rect(x, area.y + 1f, width, area.height - 2f), 6f);
                    chip.Style(6f, 2f, new Color(0.04f, 0.07f, 0.13f, 0.9f), new Color(0.35f, 0.55f, 0.75f));
                    chip.transform.SetSiblingIndex(text.transform.GetSiblingIndex());
                }
                HudUi.Place(text.rectTransform, new Rect(x, area.y, width, area.height));
                x += width + 10f;
            }
        }
    }
}
