using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Ícones das melhorias desenhados por código (sem arte de terceiros), em linha fina dentro de um hexágono com brilho
    /// (tela de escolha refinada, 4.3e): um desenho por número do jogador que a melhoria muda, na cor da categoria (golpe,
    /// esquiva ou corpo). A mesma textura serve à carta e à coluna da HUD. Criadas uma vez e guardadas.
    /// </summary>
    public static class UpgradeIcons
    {
        const int Size = 128;
        const float HexRadius = 0.8f, HexHalfWidth = 0.022f, GlyphHalfWidth = 0.032f, Soft = 0.014f;
        static readonly Dictionary<UpgradeStat, Texture2D> cache = new Dictionary<UpgradeStat, Texture2D>();

        /// <summary>Ícone da melhoria (desenho do primeiro número que ela muda). Nunca devolve nulo.</summary>
        public static Texture2D For(UpgradeData upgrade)
        {
            if (upgrade != null && upgrade.isFusion) return ForFusion(upgrade.fusionEffect);
            var stat = upgrade != null && upgrade.modifiers != null && upgrade.modifiers.Length > 0
                ? upgrade.modifiers[0].stat : UpgradeStat.Damage;
            return For(stat);
        }

        /// <summary>Cor das fusões: dourado (o mesmo da faixa FUSÃO da tela de escolha).</summary>
        public static readonly Color FusionColor = new Color(1f, 0.82f, 0.32f);

        static readonly Dictionary<FusionEffect, Texture2D> fusionCache = new Dictionary<FusionEffect, Texture2D>();

        /// <summary>Ícone dourado da fusão: um desenho próprio por efeito.</summary>
        public static Texture2D ForFusion(FusionEffect effect)
        {
            if (fusionCache.TryGetValue(effect, out var existing) && existing != null) return existing;
            var tex = Render(FusionGlyph(effect), FusionColor, "Icone fusao " + effect);
            fusionCache[effect] = tex;
            return tex;
        }

        public static Texture2D For(UpgradeStat stat)
        {
            if (cache.TryGetValue(stat, out var existing) && existing != null) return existing;
            var tex = Draw(stat);
            cache[stat] = tex;
            return tex;
        }

        /// <summary>Quantos pixels do ícone estão acesos (para testes: ícone vazio é erro).</summary>
        public static int LitPixels(Texture2D tex)
        {
            int n = 0;
            foreach (var c in tex.GetPixels32()) if (c.a > 0) n++;
            return n;
        }

        /// <summary>Quantos pixels do desenho (linha forte, sem o brilho de fundo) estão acesos: o desenho não pode sair vazio.</summary>
        public static int StrongPixels(Texture2D tex)
        {
            int n = 0;
            foreach (var c in tex.GetPixels32()) if (c.a > 150) n++;
            return n;
        }

        static Texture2D Draw(UpgradeStat stat) =>
            Render(GlyphOf(stat), UpgradeInfo.ColorOf(UpgradeInfo.CategoryOf(stat)), "Icone " + stat);

        static Texture2D Render(Func<float, float, float> glyph, Color color, string name)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = name, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size * 2f - 1f, v = (y + 0.5f) / Size * 2f - 1f;
                    float radius = Mathf.Sqrt(u * u + v * v);
                    float alpha = Mathf.Clamp01(1f - radius / 0.99f) * 0.2f;              // brilho redondo atrás do hexágono
                    if (Inside(u, v, HexRadius)) alpha = Mathf.Max(alpha, 0.1f);             // vidro do hexágono
                    alpha = Mathf.Max(alpha, Line(HexDistance(u, v, HexRadius), HexHalfWidth));
                    alpha = Mathf.Max(alpha, Line(glyph(u, v), GlyphHalfWidth));
                    pixels[y * Size + x] = alpha > 0.004f ? (Color32)new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha)) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return tex;
        }

        // Cobertura de uma linha de meia-espessura w a uma distância d (borda suave de um pixel).
        static float Line(float d, float w) => Mathf.Clamp01((w + Soft - d) / (2f * Soft));

        // ---- geometria: todas as formas viram "distância até o traço mais próximo" (u e v vão de -1 a 1, v para cima)

        static float Seg(float u, float v, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay, t = Mathf.Clamp01(((u - ax) * dx + (v - ay) * dy) / (dx * dx + dy * dy));
            float px = ax + t * dx - u, py = ay + t * dy - v;
            return Mathf.Sqrt(px * px + py * py);
        }

        static float Poly(float u, float v, bool closed, params float[] p)
        {
            float d = 99f;
            int n = p.Length / 2;
            for (int i = 0; i + 1 < n; i++) d = Mathf.Min(d, Seg(u, v, p[2 * i], p[2 * i + 1], p[2 * i + 2], p[2 * i + 3]));
            if (closed) d = Mathf.Min(d, Seg(u, v, p[2 * n - 2], p[2 * n - 1], p[0], p[1]));
            return d;
        }

        static float Ring(float u, float v, float cx, float cy, float r) =>
            Mathf.Abs(Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)) - r);

        // Arco do ângulo a0 ao a1 (graus, sentido anti-horário).
        static float Arc(float u, float v, float cx, float cy, float r, float a0, float a1)
        {
            float angle = Mathf.Atan2(v - cy, u - cx) * Mathf.Rad2Deg;
            float mid = (a0 + a1) * 0.5f, half = (a1 - a0) * 0.5f;
            if (Mathf.Abs(Mathf.DeltaAngle(angle, mid)) <= half) return Ring(u, v, cx, cy, r);
            float r0 = a0 * Mathf.Deg2Rad, r1 = a1 * Mathf.Deg2Rad;
            return Mathf.Min(Point(u, v, cx + r * Mathf.Cos(r0), cy + r * Mathf.Sin(r0)), Point(u, v, cx + r * Mathf.Cos(r1), cy + r * Mathf.Sin(r1)));
        }

        static float Point(float u, float v, float x, float y) => Mathf.Sqrt((u - x) * (u - x) + (v - y) * (v - y));

        static float[] Hex(float r)
        {
            var p = new float[12];
            for (int i = 0; i < 6; i++)
            {
                float a = (90f + 60f * i) * Mathf.Deg2Rad;
                p[2 * i] = r * Mathf.Cos(a);
                p[2 * i + 1] = r * Mathf.Sin(a);
            }
            return p;
        }

        static float HexDistance(float u, float v, float r) => Poly(u, v, true, Hex(r));

        static bool Inside(float u, float v, float r)
        {
            // Hexágono de ponta para cima: dentro quando está abaixo das três faixas de meia-largura r·√3/2.
            float apothem = r * 0.8660254f;
            return Mathf.Abs(u) <= apothem && Mathf.Abs(u * 0.5f + v * 0.8660254f) <= apothem && Mathf.Abs(u * 0.5f - v * 0.8660254f) <= apothem;
        }

        static Func<float, float, float> FusionGlyph(FusionEffect effect)
        {
            switch (effect)
            {
                case FusionEffect.Corrida: // raio com seta para a frente
                    return (u, v) => Mathf.Min(Poly(u, v, false, .1f, .46f, -.2f, .04f, .08f, .04f, -.16f, -.46f), Poly(u, v, false, .2f, -.1f, .42f, -.3f, .2f, -.5f));
                case FusionEffect.Ariete: // empurrão contra parede
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, -.42f, 0f, .16f, 0f), Poly(u, v, false, -.04f, .2f, .16f, 0f, -.04f, -.2f)), Seg(u, v, .38f, -.44f, .38f, .44f));
                case FusionEffect.Armadura: // cicatriz: risco com pontos atravessados
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, -.38f, -.38f, .38f, .38f), Seg(u, v, -.38f, -.06f, -.06f, -.38f)),
                        Mathf.Min(Seg(u, v, -.16f, .16f, .16f, -.16f), Seg(u, v, .06f, .38f, .38f, .06f)));
                case FusionEffect.LaminaFantasma: // rastro: uma pessoa e o que ela deixa para trás
                    return (u, v) => Mathf.Min(Mathf.Min(Ring(u, v, .2f, .28f, .14f), Mathf.Min(Arc(u, v, .2f, -.36f, .28f, 0f, 180f), Seg(u, v, -.08f, -.36f, .48f, -.36f))),
                        Mathf.Min(Seg(u, v, -.44f, .28f, -.12f, .28f), Mathf.Min(Seg(u, v, -.34f, -.02f, -.12f, -.02f), Seg(u, v, -.48f, -.32f, -.24f, -.32f))));
                case FusionEffect.Eco: // golpe que se repete: o punho e duas ondas à frente dele
                    return (u, v) => Mathf.Min(Mathf.Min(Poly(u, v, true, -.46f, -.17f, -.46f, .17f, -.12f, .17f, -.12f, -.17f), Seg(u, v, -.29f, 0f, -.12f, 0f)),
                        Mathf.Min(Arc(u, v, -.3f, 0f, .42f, -42f, 42f), Arc(u, v, -.3f, 0f, .68f, -42f, 42f)));
                case FusionEffect.Ceifa: // varredura: braço que gira e o arco que ele faz
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, -.06f, -.42f, .27f, .02f), Ring(u, v, .34f, .11f, .12f)), Arc(u, v, -.06f, -.42f, .76f, 72f, 138f));
                case FusionEffect.Combo: // setas encadeadas
                    return (u, v) => Mathf.Min(Poly(u, v, false, -.44f, .2f, -.22f, 0f, -.44f, -.2f), Mathf.Min(Poly(u, v, false, -.08f, .2f, .14f, 0f, -.08f, -.2f), Poly(u, v, false, .28f, .2f, .5f, 0f, .28f, -.2f)));
                case FusionEffect.Revide: // onda saindo do centro
                    return (u, v) => Mathf.Min(Mathf.Min(Ring(u, v, 0f, 0f, .16f), Ring(u, v, 0f, 0f, .3f)), Ring(u, v, 0f, 0f, .44f));
            }
            return (u, v) => Ring(u, v, 0f, 0f, .3f);
        }

        static Func<float, float, float> GlyphOf(UpgradeStat stat)
        {
            switch (stat)
            {
                case UpgradeStat.Damage: // punho fechado, de frente
                    return (u, v) => Mathf.Min(Mathf.Min(Poly(u, v, true, -.4f, .3f, .4f, .3f, .4f, -.12f, .22f, -.3f, .22f, -.46f, -.22f, -.46f, -.22f, -.3f, -.4f, -.12f), Seg(u, v, -.4f, -.02f, .4f, -.02f)),
                        Mathf.Min(Seg(u, v, 0f, .3f, 0f, -.02f), Mathf.Min(Seg(u, v, -.2f, .3f, -.2f, -.02f), Seg(u, v, .2f, .3f, .2f, -.02f))));
                case UpgradeStat.MoveSpeed: // « como no desenho
                    return (u, v) => Mathf.Min(Poly(u, v, false, .1f, .3f, -.12f, 0f, .1f, -.3f), Poly(u, v, false, .34f, .3f, .12f, 0f, .34f, -.3f));
                case UpgradeStat.MaxHealth:
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, 0f, -.42f, 0f, .42f), Seg(u, v, -.42f, 0f, .42f, 0f)), Ring(u, v, 0f, 0f, .2f));
                case UpgradeStat.AttackWindup: // ampulheta
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, -.32f, .42f, .32f, .42f), Seg(u, v, -.32f, -.42f, .32f, -.42f)),
                        Mathf.Min(Seg(u, v, -.28f, .42f, .28f, -.42f), Seg(u, v, .28f, .42f, -.28f, -.42f)));
                case UpgradeStat.AttackActive:
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, -.45f, 0f, .45f, 0f), Seg(u, v, -.45f, -.18f, -.45f, .18f)), Seg(u, v, .45f, -.18f, .45f, .18f));
                case UpgradeStat.AttackRecovery: // seta de volta
                    return (u, v) => Mathf.Min(Seg(u, v, .42f, 0f, -.4f, 0f), Poly(u, v, false, -.14f, .24f, -.4f, 0f, -.14f, -.24f));
                case UpgradeStat.Reach: // seta para cima, como no desenho
                    return (u, v) => Mathf.Min(Seg(u, v, 0f, -.42f, 0f, .42f), Poly(u, v, false, -.22f, .2f, 0f, .42f, .22f, .2f));
                case UpgradeStat.Radius:
                    return (u, v) => Mathf.Min(Ring(u, v, 0f, 0f, .4f), Point(u, v, 0f, 0f));
                case UpgradeStat.ArcDegrees: // leque
                    return (u, v) => Mathf.Min(Poly(u, v, false, -.4f, .22f, 0f, -.4f, .4f, .22f), Arc(u, v, 0f, -.4f, .72f, 58f, 122f));
                case UpgradeStat.Knockback:
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, -.2f, 0f, .42f, 0f), Poly(u, v, false, .2f, .22f, .42f, 0f, .2f, -.22f)), Seg(u, v, -.42f, -.38f, -.42f, .38f));
                case UpgradeStat.Lunge:
                    return (u, v) => Mathf.Min(Poly(u, v, false, -.4f, .26f, -.16f, 0f, -.4f, -.26f),
                        Mathf.Min(Poly(u, v, false, -.12f, .26f, .12f, 0f, -.12f, -.26f), Poly(u, v, false, .16f, .26f, .4f, 0f, .16f, -.26f)));
                case UpgradeStat.DodgeSpeed: // raio
                    return (u, v) => Poly(u, v, false, .14f, .48f, -.18f, .02f, .14f, .02f, -.14f, -.48f);
                case UpgradeStat.DodgeDuration: // trilho tracejado
                    return (u, v) => Mathf.Min(Mathf.Min(Seg(u, v, -.45f, 0f, -.26f, 0f), Seg(u, v, -.1f, 0f, .1f, 0f)),
                        Mathf.Min(Seg(u, v, .26f, 0f, .45f, 0f), Mathf.Min(Seg(u, v, -.45f, -.16f, -.45f, .16f), Seg(u, v, .45f, -.16f, .45f, .16f))));
                case UpgradeStat.DodgeInvulnerable: // escudo
                    return (u, v) => Poly(u, v, true, 0f, .46f, .34f, .32f, .3f, -.1f, 0f, -.46f, -.3f, -.1f, -.34f, .32f);
                case UpgradeStat.DodgeCooldown: // relógio
                    return (u, v) => Mathf.Min(Ring(u, v, 0f, 0f, .4f), Mathf.Min(Seg(u, v, 0f, 0f, 0f, .26f), Seg(u, v, 0f, 0f, .18f, -.06f)));
                case UpgradeStat.InvulnerableAfterHit: // escudo com escudo dentro
                    return (u, v) => Mathf.Min(Poly(u, v, true, 0f, .46f, .34f, .32f, .3f, -.1f, 0f, -.46f, -.3f, -.1f, -.34f, .32f),
                        Poly(u, v, true, 0f, .22f, .16f, .15f, .14f, -.05f, 0f, -.22f, -.14f, -.05f, -.16f, .15f));
                case UpgradeStat.StaggerTime: // estrela de impacto
                    return (u, v) =>
                    {
                        float d = 99f;
                        for (int i = 0; i < 4; i++)
                        {
                            float a = i * 45f * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                            d = Mathf.Min(d, Seg(u, v, .1f * c, .1f * s, .44f * c, .44f * s));
                            d = Mathf.Min(d, Seg(u, v, -.1f * c, -.1f * s, -.44f * c, -.44f * s));
                        }
                        return d;
                    };
            }
            return (u, v) => Ring(u, v, 0f, 0f, .3f);
        }
    }
}
