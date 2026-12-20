using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Etapa em que está uma barreira do chefão 2.</summary>
    public enum BarrierState { Warn, Up, Gone }

    /// <summary>
    /// Vida de uma barreira: aviso no chão, de pé, some. Se na hora de subir ainda há alguém dentro do espaço dela, espera
    /// (até <c>maxHold</c> segundos) e, passado o limite, é cancelada: ela nunca sobe em cima de ninguém. Sem Unity.
    /// </summary>
    public sealed class BarrierLife
    {
        readonly float warn, up, maxHold;
        float timer, held;

        public BarrierState State { get; private set; } = BarrierState.Warn;
        /// <summary>Foi cancelada sem nunca ter subido.</summary>
        public bool Cancelled { get; private set; }
        public float Progress => State == BarrierState.Warn ? 1f - timer / Math.Max(0.01f, warn) : State == BarrierState.Up ? 1f - timer / Math.Max(0.01f, up) : 1f;

        public BarrierLife(float warnSeconds, float upSeconds, float maxHoldSeconds)
        {
            warn = timer = Math.Max(0f, warnSeconds);
            up = Math.Max(0.01f, upSeconds);
            maxHold = Math.Max(0f, maxHoldSeconds);
        }

        /// <summary>Avança. <paramref name="occupied"/>: há alguém dentro do espaço dela agora. Devolve true se mudou de etapa.</summary>
        public bool Tick(float dt, bool occupied)
        {
            switch (State)
            {
                case BarrierState.Warn:
                    timer = Math.Max(0f, timer - dt);
                    if (timer > 0f) return false;
                    if (occupied)
                    {
                        held += dt;
                        if (held <= maxHold) return false;
                        Cancelled = true;
                        State = BarrierState.Gone;
                        return true;
                    }
                    State = BarrierState.Up;
                    timer = up;
                    return true;
                case BarrierState.Up:
                    timer -= dt;
                    if (timer > 0f) return false;
                    State = BarrierState.Gone;
                    return true;
            }
            return false;
        }

        public void Dismiss() => State = BarrierState.Gone;
    }

    /// <summary>
    /// Onde uma barreira pode ficar: uma parede é vista como uma fila de círculos no chão. É válida se não cai perto do jogador,
    /// da porta nem de outra barreira e se, com ela de pé, ainda se chega da porta a todo o resto (<see cref="WalkGrid"/>).
    /// Lógica pura, testada em EditMode.
    /// </summary>
    public static class BarrierRules
    {
        /// <summary>Círculos que cobrem uma parede de <paramref name="length"/> m centrada em <paramref name="center"/>, girada <paramref name="yawDegrees"/>.</summary>
        public static void Footprint(Vector2 center, float yawDegrees, float length, float radius, List<FireShape> into)
        {
            into.Clear();
            float yaw = yawDegrees * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            int steps = Mathf.Max(1, Mathf.CeilToInt(length / (radius * 1.2f)));
            for (int i = 0; i <= steps; i++)
                into.Add(new FireShape(center + along * (length * (i / (float)steps - 0.5f)), radius));
        }

        /// <summary>Algum círculo (com folga <paramref name="margin"/>) cobre o ponto.</summary>
        public static bool Covers(IReadOnlyList<FireShape> shapes, Vector2 point, float margin)
        {
            for (int i = 0; i < shapes.Count; i++)
                if ((point - shapes[i].center).sqrMagnitude <= (shapes[i].radius + margin) * (shapes[i].radius + margin)) return true;
            return false;
        }

        public static bool IsValid(IReadOnlyList<FireShape> candidate, IReadOnlyList<FireShape> existing, IReadOnlyList<Vector2> keepClear,
            float keepClearDistance, float minGap, WalkGrid grid, float playerMargin, float minReachFraction)
        {
            for (int i = 0; i < candidate.Count; i++)
            {
                for (int k = 0; k < keepClear.Count; k++)
                    if (Vector2.Distance(candidate[i].center, keepClear[k]) - candidate[i].radius < keepClearDistance) return false;
                for (int k = 0; k < existing.Count; k++)
                    if (Vector2.Distance(candidate[i].center, existing[k].center) < candidate[i].radius + existing[k].radius + minGap) return false;
            }
            if (grid == null) return true;
            var all = new List<FireShape>(existing);
            all.AddRange(candidate);
            return !grid.Blocks(all, playerMargin, keepClear, minReachFraction);
        }
    }
}
