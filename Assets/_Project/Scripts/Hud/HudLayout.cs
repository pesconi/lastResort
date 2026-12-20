using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Hud
{
    /// <summary>
    /// Onde cada peça da HUD fica, em unidades de desenho (tela de referência 1920 x 1080, origem no canto de cima à
    /// esquerda). A escala é a menor das duas razões (o mesmo que o modo Expand do CanvasScaler): telas mais largas ou
    /// mais altas só ganham espaço livre, nunca apertam as peças. É a única fonte de posições: o Canvas da HUD e as
    /// telas em IMGUI (legenda da Voz, dicas) usam estas mesmas contas, e os testes provam que nada se sobrepõe.
    /// </summary>
    public static class HudLayout
    {
        public const float RefWidth = 1920f, RefHeight = 1080f;
        public const float UpgradeGap = 10f, UpgradeTitleHeight = 34f;
        const float Edge = 28f, Bottom = 30f, UpgradeTop = 262f;
        const int UpgradeColumns = 2;
        static readonly float[] TileSizes = { 72f, 60f, 48f, 40f, 32f };

        public static float Scale(float screenWidth, float screenHeight) =>
            Mathf.Max(0.01f, Mathf.Min(screenWidth / RefWidth, screenHeight / RefHeight));

        public static Vector2 CanvasSize(float screenWidth, float screenHeight)
        {
            float s = Scale(screenWidth, screenHeight);
            return new Vector2(screenWidth / s, screenHeight / s);
        }

        public static Rect Health(Vector2 canvas) => new Rect(Edge, canvas.y - Bottom - 108f, 450f, 108f);
        public static Rect Weapon(Vector2 canvas) => new Rect(canvas.x - 22f - 260f, canvas.y - Bottom - 100f, 260f, 100f);
        public static Rect Sector(Vector2 canvas) => new Rect(canvas.x - 22f - 394f, 22f, 394f, 108f);
        public static Rect Boss(Vector2 canvas) => new Rect((canvas.x - 816f) * 0.5f, 8f, 816f, 104f);
        /// <summary>Aviso de uma linha abaixo do chefão (porta aberta, sala limpa).</summary>
        public static Rect Banner(Vector2 canvas) => new Rect((canvas.x - 900f) * 0.5f, 134f, 900f, 46f);
        /// <summary>Linha de apoio abaixo do aviso (melhorias do corpo na cápsula).</summary>
        public static Rect SubBanner(Vector2 canvas) => new Rect((canvas.x - 900f) * 0.5f, 184f, 900f, 66f);

        /// <summary>Área reservada à legenda da Voz: entre o painel de vida e o seu espelho do outro lado.</summary>
        public static Rect Voice(Vector2 canvas)
        {
            float width = canvas.x - 2f * (Health(canvas).xMax + 20f);
            return new Rect((canvas.x - width) * 0.5f, canvas.y - 22f - 150f, width, 150f);
        }

        /// <summary>Coluna das melhorias: do título até logo acima da vida.</summary>
        public static Rect Upgrades(Vector2 canvas)
        {
            float maxWidth = UpgradeColumns * TileSizes[0] + (UpgradeColumns - 1) * UpgradeGap;
            return new Rect(32f, UpgradeTop, maxWidth, Health(canvas).y - 16f - UpgradeTop);
        }

        /// <summary>
        /// Os quadros das melhorias (relativos ao canto de cima à esquerda de <see cref="Upgrades"/>): uma coluna enquanto
        /// couber no tamanho cheio; depois duas; quando não cabem, os quadros encolhem. Nunca passam da área.
        /// </summary>
        public static List<Rect> UpgradeTiles(Vector2 canvas, int count)
        {
            var tiles = new List<Rect>(count);
            if (count <= 0) return tiles;
            float available = Upgrades(canvas).height - UpgradeTitleHeight;
            float size = TileSizes[0];
            int rows = 1;
            foreach (float candidate in TileSizes)
            {
                size = candidate;
                rows = Mathf.Max(1, Mathf.FloorToInt((available + UpgradeGap) / (candidate + UpgradeGap)));
                if (rows * UpgradeColumns >= count) break;
            }
            for (int i = 0; i < count; i++)
                tiles.Add(new Rect((i / rows) * (size + UpgradeGap), UpgradeTitleHeight + (i % rows) * (size + UpgradeGap), size, size));
            return tiles;
        }

        /// <summary>Onde ficam o título (a linha pequena de cima e o título grande), as cartas e a linha de ajuda da tela de escolha.</summary>
        public readonly struct ChoiceLayout
        {
            public readonly Rect title, hint;
            public readonly Rect[] cards;
            public ChoiceLayout(Rect title, Rect[] cards, Rect hint) { this.title = title; this.cards = cards; this.hint = hint; }

            /// <summary>A linha pequena de cima ("SALA LIMPA") e o título grande, dentro de <see cref="title"/>.</summary>
            public Rect Eyebrow => new Rect(title.x, title.y, title.width, 26f);
            public Rect Heading => new Rect(title.x, title.y + 30f, title.width, 56f);
        }

        public const float CardMaxWidth = 420f, CardMaxHeight = 520f, CardGap = 30f, ChoiceTitleHeight = 86f, ChoiceHintHeight = 32f;

        /// <summary>
        /// A tela de escolha: no meio da tela, entre a coluna das melhorias (à esquerda e, espelhada, à direita), abaixo do
        /// aviso do chefão e do painel do setor e acima da legenda da Voz, para não cobrir a HUD que o jogador usa para escolher.
        /// As cartas ganham a largura que couber (até <see cref="CardMaxWidth"/>) e a altura que sobrar.
        /// </summary>
        public static ChoiceLayout UpgradeChoice(Vector2 canvas, int count)
        {
            count = Mathf.Max(1, count);
            float margin = Upgrades(canvas).xMax + 24f;
            float areaWidth = Mathf.Max(200f, canvas.x - 2f * margin);
            float top = UpgradeTop;
            float bottom = Voice(canvas).y - 12f;
            var title = new Rect(margin, top, areaWidth, ChoiceTitleHeight);
            var hint = new Rect(margin, bottom - ChoiceHintHeight, areaWidth, ChoiceHintHeight);
            float cardTop = title.yMax + 30f;
            float cardHeight = Mathf.Max(200f, Mathf.Min(CardMaxHeight, hint.y - 10f - cardTop));
            float cardWidth = Mathf.Min(CardMaxWidth, (areaWidth - (count - 1) * CardGap) / count);
            float total = count * cardWidth + (count - 1) * CardGap;
            float x = (canvas.x - total) * 0.5f;
            var cards = new Rect[count];
            for (int i = 0; i < count; i++) cards[i] = new Rect(x + i * (cardWidth + CardGap), cardTop, cardWidth, cardHeight);
            return new ChoiceLayout(title, cards, hint);
        }

        /// <summary>As peças dentro de uma carta (relativas ao canto de cima à esquerda dela).</summary>
        public readonly struct CardParts
        {
            public readonly Rect header, label, squares, glow, icon, name, level, description, preview, key;
            public readonly Rect[] rows, sections;
            /// <summary>Altura de uma linha de número (a linha de texto em cima e a barrinha embaixo).</summary>
            public readonly float rowHeight;

            public CardParts(Rect header, Rect label, Rect squares, Rect glow, Rect icon, Rect name, Rect level, Rect description,
                Rect preview, Rect key, Rect[] rows, Rect[] sections, float rowHeight)
            {
                this.header = header; this.label = label; this.squares = squares; this.glow = glow; this.icon = icon; this.name = name;
                this.level = level; this.description = description; this.preview = preview; this.key = key;
                this.rows = rows; this.sections = sections; this.rowHeight = rowHeight;
            }
        }

        public const float RowMax = 46f, RowMin = 28f, SectionHeight = 18f;

        /// <summary>
        /// Posições das peças de uma carta de <paramref name="size"/>, com <paramref name="rowCount"/> números e
        /// <paramref name="sectionCount"/> rótulos de grupo (GANHO/CUSTO do pacto). As linhas ocupam o espaço entre a descrição e
        /// a prévia do próximo nível; se faltar espaço, encolhem (nunca saem da carta).
        /// </summary>
        public static CardParts ChoiceCard(Vector2 size, int rowCount, int sectionCount, int[] sectionBefore = null, bool hasPreview = true)
        {
            float w = size.x, h = size.y, pad = 24f;
            var header = new Rect(0, 0, w, 38f);
            var label = new Rect(pad - 4f, 0, w * 0.55f, 38f);
            var squares = new Rect(w - pad - 3f * 20f - 2f * 6f, 9f, 3f * 20f + 2f * 6f, 20f);
            var glow = new Rect(w * 0.5f - 56f, 40f, 112f, 112f);
            var icon = glow;
            var name = new Rect(pad - 8f, 154f, w - 2f * pad + 16f, 40f);
            var level = new Rect(pad, 194f, w - 2f * pad, 24f);
            var description = new Rect(pad - 4f, 224f, w - 2f * pad + 8f, 84f);
            float keyHeight = 30f;
            var key = new Rect(w * 0.5f - 22f, h - keyHeight - 12f, 44f, keyHeight);
            var preview = new Rect(pad, key.y - 28f, w - 2f * pad, 22f);
            float rowsTop = description.yMax + 6f, rowsBottom = (hasPreview ? preview.y : key.y) - 6f;
            float available = rowsBottom - rowsTop - sectionCount * SectionHeight;
            float rowHeight = rowCount > 0 ? Mathf.Clamp(available / rowCount, RowMin, RowMax) : RowMax;
            var rows = new Rect[rowCount];
            var sections = new Rect[sectionCount];
            float y = rowsTop;
            int nextSection = 0;
            for (int i = 0; i < rowCount; i++)
            {
                if (sectionBefore != null && nextSection < sectionCount && Array.IndexOf(sectionBefore, i) >= 0)
                {
                    sections[nextSection++] = new Rect(pad, y, w - 2f * pad, SectionHeight);
                    y += SectionHeight;
                }
                rows[i] = new Rect(pad, y, w - 2f * pad, rowHeight);
                y += rowHeight;
            }
            return new CardParts(header, label, squares, glow, icon, name, level, description, preview, key, rows, sections, rowHeight);
        }

        // ---------------------------------------------------------------- tela de compra do corpo (4.3e)

        public const float ShopRow = 52f, ShopRowGap = 4f, ShopListWidth = 560f, ShopDetailWidth = 520f, ShopGap = 40f, ShopTop = 96f;

        public readonly struct ShopLayout
        {
            public readonly Rect title, list, detail, message, hint;
            public readonly Rect[] rows;
            public ShopLayout(Rect title, Rect list, Rect detail, Rect message, Rect hint, Rect[] rows)
            {
                this.title = title; this.list = list; this.detail = detail; this.message = message; this.hint = hint; this.rows = rows;
            }
            public Rect Eyebrow => new Rect(title.x, title.y, title.width, 26f);
            public Rect Heading => new Rect(title.x, title.y + 30f, title.width, 56f);
        }

        /// <summary>A tela de compra: título, a lista das melhorias à esquerda, o detalhe à direita, a mensagem e a ajuda; acima da legenda da Voz.</summary>
        public static ShopLayout BodyShop(Vector2 canvas, int count)
        {
            count = Mathf.Max(1, count);
            float width = ShopListWidth + ShopGap + ShopDetailWidth;
            float x = (canvas.x - width) * 0.5f;
            var title = new Rect(x, ShopTop, width, ChoiceTitleHeight);
            float top = title.yMax + 14f;
            float height = count * ShopRow + (count - 1) * ShopRowGap;
            var list = new Rect(x, top, ShopListWidth, height);
            var detail = new Rect(x + ShopListWidth + ShopGap, top, ShopDetailWidth, height);
            var message = new Rect(x, list.yMax + 10f, width, 30f);
            var hint = new Rect(x, Voice(canvas).y - 12f - ChoiceHintHeight, width, ChoiceHintHeight);
            var rows = new Rect[count];
            for (int i = 0; i < count; i++) rows[i] = new Rect(list.x, list.y + i * (ShopRow + ShopRowGap), list.width, ShopRow);
            return new ShopLayout(title, list, detail, message, hint, rows);
        }

        public readonly struct ShopDetailParts
        {
            public readonly Rect icon, name, level, description, buy;
            public readonly Rect[] rows;
            public readonly float rowHeight;
            public ShopDetailParts(Rect icon, Rect name, Rect level, Rect description, Rect buy, Rect[] rows, float rowHeight)
            {
                this.icon = icon; this.name = name; this.level = level; this.description = description; this.buy = buy; this.rows = rows; this.rowHeight = rowHeight;
            }
        }

        /// <summary>As peças do detalhe de <paramref name="size"/> (relativas ao canto dele): ícone, nome, nível, descrição, números e o botão de comprar.</summary>
        public static ShopDetailParts ShopDetail(Vector2 size, int rowCount)
        {
            float w = size.x, h = size.y, pad = 26f;
            var icon = new Rect(pad - 6f, 22f, 120f, 120f);
            var name = new Rect(pad + 126f, 34f, w - pad * 2f - 126f, 52f);
            var level = new Rect(pad + 126f, 88f, w - pad * 2f - 126f, 30f);
            var description = new Rect(pad, 156f, w - pad * 2f, 66f);
            var buy = new Rect(pad, h - 78f, w - pad * 2f, 56f);
            float rowsTop = description.yMax + 14f, rowsBottom = buy.y - 14f;
            float rowHeight = rowCount > 0 ? Mathf.Clamp((rowsBottom - rowsTop) / rowCount, RowMin, RowMax) : RowMax;
            var rows = new Rect[rowCount];
            for (int i = 0; i < rowCount; i++) rows[i] = new Rect(pad, rowsTop + i * rowHeight, w - pad * 2f, rowHeight);
            return new ShopDetailParts(icon, name, level, description, buy, rows, rowHeight);
        }

        /// <summary>Converte um retângulo de desenho em pixels da tela (para as peças em IMGUI).</summary>
        public static Rect ToScreen(Rect area, float screenWidth, float screenHeight)
        {
            float s = Scale(screenWidth, screenHeight);
            return new Rect(area.x * s, area.y * s, area.width * s, area.height * s);
        }
    }
}
