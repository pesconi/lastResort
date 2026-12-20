using UnityEngine;
using UnityEngine.UI;

namespace LastResort.Hud
{
    /// <summary>Cores, fonte e a montagem das peças da HUD em uGUI, sempre pelo canto de cima à esquerda do pai.</summary>
    public static class HudUi
    {
        public static readonly Color PanelFill = new Color(0.03f, 0.05f, 0.09f, 0.86f);
        public static readonly Color PanelEdge = new Color(0.3f, 0.44f, 0.57f, 1f);
        public static readonly Color Label = new Color(0.55f, 0.88f, 1f);
        public static readonly Color Dim = new Color(0.6f, 0.68f, 0.78f);
        public static readonly Color Cyan = new Color(0.38f, 0.82f, 1f);
        public static readonly Color Red = new Color(0.9f, 0.22f, 0.18f);
        public static readonly Color Boss = new Color(1f, 0.36f, 0.22f);
        public static readonly Color Gold = new Color(1f, 0.79f, 0.3f);
        public static readonly Color GoldDim = new Color(0.72f, 0.62f, 0.4f);

        static Font font;

        /// <summary>Fonte do sistema (Windows), condensada como no desenho aprovado. Nada é distribuído junto.</summary>
        public static Font Font
        {
            get
            {
                if (font == null) font = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "Segoe UI", "Arial" }, 32);
                return font;
            }
        }

        public static RectTransform Node(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            return rect;
        }

        /// <summary>Posiciona (x para a direita, y para baixo, a partir do canto de cima à esquerda do pai).</summary>
        public static void Place(RectTransform rect, Rect area)
        {
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = new Vector2(area.width, area.height);
        }

        public static T Add<T>(string name, Transform parent, Rect area, Color color) where T : Graphic
        {
            var rect = Node(name, parent);
            Place(rect, area);
            var graphic = rect.gameObject.AddComponent<T>();
            graphic.color = color;
            graphic.raycastTarget = false;
            return graphic;
        }

        public static CutPanel Panel(string name, Transform parent, Rect area, float cut = 18f)
        {
            var panel = Add<CutPanel>(name, parent, area, PanelFill);
            panel.Style(cut, 2f, PanelFill, PanelEdge);
            return panel;
        }

        public static Text Write(string name, Transform parent, Rect area, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleLeft, float spacing = 0f, bool bold = true)
        {
            var text = Add<Text>(name, parent, area, color);
            text.font = Font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (spacing != 0f) text.gameObject.AddComponent<LetterSpacing>().Spacing = spacing;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }
    }
}
