using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Ícones das melhorias desenhados por código (sem arte de terceiros): uma forma por número do jogador que a melhoria
    /// muda, na cor da categoria (golpe, esquiva ou corpo). Texturas pequenas, criadas uma vez e guardadas.
    /// </summary>
    public static class UpgradeIcons
    {
        const int Size = 48;
        static readonly Dictionary<UpgradeStat, Texture2D> cache = new Dictionary<UpgradeStat, Texture2D>();

        /// <summary>Ícone da melhoria (forma do primeiro número que ela muda). Nunca devolve nulo.</summary>
        public static Texture2D For(UpgradeData upgrade)
        {
            var stat = upgrade != null && upgrade.modifiers != null && upgrade.modifiers.Length > 0
                ? upgrade.modifiers[0].stat : UpgradeStat.Damage;
            return For(stat);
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

        static Texture2D Draw(UpgradeStat stat)
        {
            var shape = ShapeOf(stat);
            var color = UpgradeInfo.ColorOf(UpgradeInfo.CategoryOf(stat));
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = "Icone " + stat, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = (x + 0.5f) / Size * 2f - 1f, v = (y + 0.5f) / Size * 2f - 1f;
                    float a = shape(u, v);
                    pixels[y * Size + x] = a > 0f ? (Color32)new Color(color.r, color.g, color.b, Mathf.Clamp01(a)) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(pixels);
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply();
            return tex;
        }

        // Cada forma devolve 1 dentro, 0 fora (u e v vão de -1 a 1).
        static Func<float, float, float> ShapeOf(UpgradeStat stat)
        {
            switch (stat)
            {
                case UpgradeStat.Damage: return (u, v) => Mathf.Abs(u) + Mathf.Abs(v) < 0.85f && Mathf.Abs(u) < 0.45f ? 1f : 0f; // lâmina
                case UpgradeStat.MoveSpeed: return (u, v) => Chevron(u, v, -0.35f) + Chevron(u, v, 0.15f) > 0f ? 1f : 0f;
                case UpgradeStat.MaxHealth: return (u, v) => (Mathf.Abs(u) < 0.2f && Mathf.Abs(v) < 0.75f) || (Mathf.Abs(v) < 0.2f && Mathf.Abs(u) < 0.75f) ? 1f : 0f;
                case UpgradeStat.AttackWindup: return (u, v) => Mathf.Abs(v) < 0.8f && Mathf.Abs(u) < Mathf.Abs(v) * 0.9f + 0.05f ? 1f : 0f; // ampulheta
                case UpgradeStat.AttackActive: return (u, v) => Mathf.Abs(u) < 0.8f && Mathf.Abs(v) < 0.25f ? 1f : 0f; // barra
                case UpgradeStat.AttackRecovery: return (u, v) => Arrow(-u, v);
                case UpgradeStat.Reach: return (u, v) => Arrow(v, u);
                case UpgradeStat.Radius: return (u, v) => { float d = Mathf.Sqrt(u * u + v * v); return d < 0.8f && d > 0.5f ? 1f : 0f; }; // anel
                case UpgradeStat.ArcDegrees: return (u, v) => { float d = Mathf.Sqrt(u * u + v * v); return d < 0.85f && d > 0.1f && v > Mathf.Abs(u) * 0.7f - 0.1f ? 1f : 0f; }; // leque
                case UpgradeStat.Knockback: return (u, v) => Arrow(u, v) + Mathf.Max(0f, Mathf.Abs(u + 0.65f) < 0.08f && Mathf.Abs(v) < 0.55f ? 1f : 0f) > 0f ? 1f : 0f;
                case UpgradeStat.Lunge: return (u, v) => Chevron(u, v, -0.45f) + Chevron(u, v, -0.05f) + Chevron(u, v, 0.35f) > 0f ? 1f : 0f;
                case UpgradeStat.DodgeSpeed: return (u, v) => Mathf.Abs(v) < 0.8f - Mathf.Abs(u) * 0.8f && Mathf.Abs(v - (u > 0 ? 0.15f : -0.15f)) < 0.2f + Mathf.Abs(u) * 0.2f ? 1f : 0f; // raio
                case UpgradeStat.DodgeDuration: return (u, v) => Mathf.Abs(v) < 0.18f && Mathf.Abs(u) < 0.85f || Mathf.Abs(u) > 0.7f && Mathf.Abs(u) < 0.85f && Mathf.Abs(v) < 0.5f ? 1f : 0f; // trilho longo
                case UpgradeStat.DodgeInvulnerable: return (u, v) => { float d = Mathf.Sqrt(u * u + v * v); return d < 0.8f && (d > 0.6f || (Mathf.Abs(u) < 0.12f && Mathf.Abs(v) < 0.5f)) ? 1f : 0f; }; // escudo
                case UpgradeStat.DodgeCooldown: return (u, v) => { float d = Mathf.Sqrt(u * u + v * v); return d < 0.8f && d > 0.6f && !(u > 0f && v > 0f) || (Mathf.Abs(u) < 0.1f && v > 0f && v < 0.55f) ? 1f : 0f; }; // relógio
                case UpgradeStat.InvulnerableAfterHit: return (u, v) => Mathf.Abs(u) < 0.7f && v > -0.8f && v < 0.6f - u * u * 0.6f && !(Mathf.Abs(u) < 0.3f && v > -0.4f && v < 0.3f) ? 1f : 0f; // escudo vazado
                case UpgradeStat.StaggerTime: return (u, v) => { float d = Mathf.Sqrt(u * u + v * v); return d < 0.8f && Mathf.Abs(Mathf.Repeat(Mathf.Atan2(v, u) * 2f, Mathf.PI) - Mathf.PI * 0.5f) < 0.3f && d > 0.15f ? 1f : 0f; }; // estrela
            }
            return (u, v) => 0.5f;
        }

        static float Chevron(float u, float v, float offset) =>
            Mathf.Abs(u - offset - Mathf.Abs(v) * 0.6f) < 0.1f && Mathf.Abs(v) < 0.7f ? 1f : 0f;

        // Seta apontando para +u.
        static float Arrow(float u, float v) =>
            (Mathf.Abs(v) < 0.12f && u > -0.8f && u < 0.6f) || (u > 0.2f && u < 0.85f && Mathf.Abs(v) < (0.85f - u) * 0.8f) ? 1f : 0f;
    }
}
