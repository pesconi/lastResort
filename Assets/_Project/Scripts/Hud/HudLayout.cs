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

        /// <summary>Onde ficam o título, as cartas e a dica da tela de escolha de melhoria.</summary>
        public readonly struct ChoiceLayout
        {
            public readonly Rect title, hint;
            public readonly Rect[] cards;
            public ChoiceLayout(Rect title, Rect[] cards, Rect hint) { this.title = title; this.cards = cards; this.hint = hint; }
        }

        public const float CardMaxWidth = 440f, CardGap = 26f;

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
            var title = new Rect(margin, top, areaWidth, 54f);
            var hint = new Rect(margin, bottom - 34f, areaWidth, 34f);
            float cardTop = title.yMax + 8f;
            float cardHeight = Mathf.Max(200f, Mathf.Min(450f, hint.y - 10f - cardTop));
            float cardWidth = Mathf.Min(CardMaxWidth, (areaWidth - (count - 1) * CardGap) / count);
            float total = count * cardWidth + (count - 1) * CardGap;
            float x = (canvas.x - total) * 0.5f;
            var cards = new Rect[count];
            for (int i = 0; i < count; i++) cards[i] = new Rect(x + i * (cardWidth + CardGap), cardTop, cardWidth, cardHeight);
            return new ChoiceLayout(title, cards, hint);
        }

        /// <summary>Converte um retângulo de desenho em pixels da tela (para as peças em IMGUI).</summary>
        public static Rect ToScreen(Rect area, float screenWidth, float screenHeight)
        {
            float s = Scale(screenWidth, screenHeight);
            return new Rect(area.x * s, area.y * s, area.width * s, area.height * s);
        }
    }
}
