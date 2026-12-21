using System;
using UnityEngine;

namespace LastResort.Hud
{
    /// <summary>
    /// Onde fica o aviso de uma arma que recusa: perto dela, sem encostar nela nem no jogador, dentro da tela, fora dos painéis da HUD e,
    /// se der, sobre o chão da sala em vez da parede iluminada. Coordenadas do canvas (y para baixo).
    /// </summary>
    public static class RefusalSpot
    {
        public const float Width = 430f, Height = 74f, Margin = 16f;
        const float Gap = 14f, KeepBonus = 3f;
        /// <summary>Metade do espaço que a arma no chão e o corpo do jogador ocupam na tela.</summary>
        static readonly Vector2 WeaponHalf = new Vector2(62f, 44f), BodyHalf = new Vector2(48f, 92f);

        public const int Count = 8;

        public static Rect WeaponArea(Vector2 weapon) => Around(weapon, WeaponHalf);
        /// <param name="self">O meio do corpo do jogador na tela.</param>
        public static Rect BodyArea(Vector2 self) => Around(self, BodyHalf);

        static Rect Around(Vector2 middle, Vector2 half) => new Rect(middle - half, half * 2f);

        /// <summary>O lugar <paramref name="index"/> em volta da arma, já trazido para dentro da tela.</summary>
        public static Rect Candidate(Vector2 canvas, Vector2 weapon, int index)
        {
            float side = WeaponHalf.x + Gap, away = WeaponHalf.y + Gap;
            Vector2 at = index switch
            {
                0 => new Vector2(weapon.x - Width * 0.5f, weapon.y + away),
                1 => new Vector2(weapon.x - Width * 0.5f, weapon.y - away - Height),
                2 => new Vector2(weapon.x + side, weapon.y - Height * 0.5f),
                3 => new Vector2(weapon.x - side - Width, weapon.y - Height * 0.5f),
                4 => new Vector2(weapon.x, weapon.y + away),
                5 => new Vector2(weapon.x - Width, weapon.y + away),
                6 => new Vector2(weapon.x, weapon.y - away - Height),
                _ => new Vector2(weapon.x - Width, weapon.y - away - Height),
            };
            at.x = Mathf.Clamp(at.x, Margin, canvas.x - Width - Margin);
            at.y = Mathf.Clamp(at.y, Margin, canvas.y - Height - Margin);
            return new Rect(at.x, at.y, Width, Height);
        }

        /// <param name="onFloor">Se aquele ponto da tela cai no chão da sala.</param>
        /// <param name="current">O lugar em uso (-1: nenhum): só troca quando outro é bem melhor, para o aviso não pular.</param>
        public static int Choose(Vector2 canvas, Vector2 weapon, Vector2 self, Func<Vector2, bool> onFloor, int current)
        {
            int best = 0;
            float lowest = float.MaxValue;
            for (int i = 0; i < Count; i++)
            {
                float cost = Cost(canvas, Candidate(canvas, weapon, i), weapon, self, onFloor) + i * 0.1f - (i == current ? KeepBonus : 0f);
                if (cost >= lowest) continue;
                (lowest, best) = (cost, i);
            }
            return best;
        }

        static float Cost(Vector2 canvas, Rect area, Vector2 weapon, Vector2 self, Func<Vector2, bool> onFloor)
        {
            float cost = 0f;
            if (area.Overlaps(WeaponArea(weapon))) cost += 40f;
            if (area.Overlaps(BodyArea(self))) cost += 40f; // mais caro que sair inteiro do chão: o jogador nunca some atrás do aviso
            if (area.Overlaps(HudLayout.Health(canvas)) || area.Overlaps(HudLayout.Weapon(canvas)) || area.Overlaps(HudLayout.Sector(canvas))) cost += 40f;
            if (area.Overlaps(HudLayout.Upgrades(canvas)) || area.Overlaps(HudLayout.Voice(canvas)) || area.Overlaps(HudLayout.Banner(canvas))) cost += 10f;
            for (int x = 0; x <= 4; x++)
                for (int y = 0; y <= 2; y++)
                    if (!onFloor(new Vector2(area.x + area.width * x / 4f, area.y + area.height * y / 2f))) cost += 1f;
            return cost;
        }
    }
}
