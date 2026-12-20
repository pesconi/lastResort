using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Regras puras do salto do Guarda pesado (4.7): onde a queda pode cair e como o salto anda no ar. A área só vale se o chão
    /// ali é andável (nunca obstáculo nem parede), com folga em volta, longe do vão da porta e a uma distância saltável.
    /// Testada em EditMode; quem fornece o "andável" é a NavMesh da sala.
    /// </summary>
    public static class GuardJump
    {
        const int RingDirections = 8;

        /// <summary>O ponto serve de queda? <paramref name="walkable"/> diz se há chão andável num ponto do plano.</summary>
        public static bool IsValid(Vector2 point, Vector2 from, float minRange, float maxRange, IReadOnlyList<Vector2> keepClear,
            float keepClearDistance, Func<Vector2, bool> walkable, float clearance)
        {
            float d = Vector2.Distance(point, from);
            if (d < minRange || d > maxRange) return false;
            for (int i = 0; i < keepClear.Count; i++)
                if (Vector2.Distance(point, keepClear[i]) < keepClearDistance) return false;
            if (!walkable(point)) return false;
            // Folga: nada de queda colada em parede ou obstáculo (os quatro lados também têm chão).
            return walkable(point + Vector2.right * clearance) && walkable(point - Vector2.right * clearance)
                && walkable(point + Vector2.up * clearance) && walkable(point - Vector2.up * clearance);
        }

        /// <summary>
        /// Escolhe o ponto de queda: o mais perto de <paramref name="aim"/> (onde o jogador está) que seja válido, procurando em
        /// anéis de 1, 2 e 3 m em volta. Falso se nada serve (o Guarda então anda em vez de saltar).
        /// </summary>
        public static bool TryChoose(Vector2 from, Vector2 aim, float minRange, float maxRange, IReadOnlyList<Vector2> keepClear,
            float keepClearDistance, Func<Vector2, bool> walkable, float clearance, out Vector2 landing)
        {
            if (IsValid(aim, from, minRange, maxRange, keepClear, keepClearDistance, walkable, clearance)) { landing = aim; return true; }
            for (int ring = 1; ring <= 3; ring++)
            for (int k = 0; k < RingDirections; k++)
            {
                float a = k * Mathf.PI * 2f / RingDirections;
                var p = aim + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ring;
                if (!IsValid(p, from, minRange, maxRange, keepClear, keepClearDistance, walkable, clearance)) continue;
                landing = p;
                return true;
            }
            landing = aim;
            return false;
        }

        /// <summary>A marca já está fixa? Até a fração <paramref name="lockFraction"/> do aviso ela ainda acompanha o jogador.</summary>
        public static bool IsLocked(float windupProgress, float lockFraction) => windupProgress >= lockFraction;

        /// <summary>Altura no ar (parábola): 0 ao sair e ao cair, <paramref name="peak"/> no meio.</summary>
        public static float ArcHeight(float t, float peak)
        {
            t = Mathf.Clamp01(t);
            return 4f * t * (1f - t) * peak;
        }

        /// <summary>Quem está dentro da área de queda leva o golpe (distância no plano).</summary>
        public static bool InImpact(Vector2 landing, Vector2 who, float radius) => Vector2.Distance(landing, who) <= radius;
    }
}
