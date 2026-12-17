using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Formações de projéteis do chefão, todas feitas do mesmo projétil.</summary>
    public enum PatternKind { Fan, Ring, Cross, Curtain }

    /// <summary>Uma formação e seus números (ficam em <c>Dados/AjustesPadroesChefe</c>).</summary>
    [Serializable]
    public struct PatternSpec
    {
        public PatternKind kind;
        [Tooltip("Leque: linhas. Anel: posições na volta (a brecha sai delas). Cruz: braços. Cortina: faixas.")]
        [Min(1)] public int count;
        [Tooltip("Leque: abertura em graus.")]
        [Range(0f, 300f)] public float spreadDegrees;
        [Tooltip("Anel: posições vazias seguidas que formam a brecha (no mínimo 1).")]
        [Min(0)] public int gapSlots;
        [Tooltip("Cruz: projéteis em fila em cada braço.")]
        [Min(1)] public int perArm;
        [Tooltip("Cortina: largura total, em metros.")]
        [Min(0f)] public float width;
        [Tooltip("Cortina: largura da brecha, em metros.")]
        [Min(0f)] public float gapWidth;
        [Tooltip("Quantas vezes a mesma formação sai, sempre nas linhas avisadas.")]
        [Min(1)] public int waves;
        [Tooltip("Segundos entre uma saída e a seguinte.")]
        [Min(0.05f)] public float waveInterval;
        [Tooltip("Multiplica a velocidade do projétil; o alcance fica o mesmo.")]
        [Range(0.2f, 2f)] public float speedScale;

        public static PatternSpec Fan(int lines, float spread, int waves = 1, float interval = 0.35f, float speed = 1f) =>
            new PatternSpec { kind = PatternKind.Fan, count = lines, spreadDegrees = spread, perArm = 1, waves = waves, waveInterval = interval, speedScale = speed };

        public static PatternSpec Ring(int slots, int gap, int waves = 1, float interval = 0.4f, float speed = 0.7f) =>
            new PatternSpec { kind = PatternKind.Ring, count = slots, gapSlots = gap, perArm = 1, waves = waves, waveInterval = interval, speedScale = speed };

        public static PatternSpec Cross(int arms, int perArm, int waves = 1, float interval = 0.45f, float speed = 0.75f) =>
            new PatternSpec { kind = PatternKind.Cross, count = arms, perArm = perArm, waves = waves, waveInterval = interval, speedScale = speed };

        public static PatternSpec Curtain(int lanes, float width, float gapWidth, int waves = 1, float interval = 0.45f, float speed = 0.6f) =>
            new PatternSpec { kind = PatternKind.Curtain, count = lanes, width = width, gapWidth = gapWidth, perArm = 1, waves = waves, waveInterval = interval, speedScale = speed };

        public int Waves => Mathf.Max(1, waves);
        public float Speed => speedScale <= 0f ? 1f : speedScale;
    }

    /// <summary>
    /// Um disparo da formação, no espaço do atirador (sem escala): <see cref="origin"/>.x = lado (direita +),
    /// .y = frente; <see cref="angle"/> em graus em volta do eixo vertical (0 = frente, + = direita).
    /// </summary>
    public readonly struct Shot
    {
        public readonly Vector2 origin;
        public readonly float angle;

        public Shot(Vector2 origin, float angle)
        {
            this.origin = origin;
            this.angle = angle;
        }

        public Vector3 LocalDirection => Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
        public Vector3 LocalOrigin => new Vector3(origin.x, 0f, origin.y);
    }

    /// <summary>
    /// Monta as formações (leque, anel, linhas cruzadas, cortina com brecha) como uma lista de disparos. O aviso no chão
    /// e o tiro usam a mesma lista: o que se vê é o que sai. <see cref="LargestGap"/> mede a maior brecha para garantir
    /// que toda formação tem por onde passar.
    /// </summary>
    public static class BulletPattern
    {
        /// <summary>Distância da origem dos disparos radiais ao centro do atirador.</summary>
        public const float RadialOrigin = 0.9f;
        /// <summary>Espaço entre os projéteis em fila de um braço da cruz.</summary>
        public const float ArmSpacing = 0.9f;

        /// <param name="seed">0 a 1: onde fica a brecha (anel, cortina) e o giro da cruz. Sorteado a cada ataque.</param>
        public static void Build(in PatternSpec spec, float seed, List<Shot> into)
        {
            into.Clear();
            seed = Mathf.Repeat(seed, 1f);
            switch (spec.kind)
            {
                case PatternKind.Fan:
                {
                    int n = Mathf.Max(1, spec.count);
                    for (int i = 0; i < n; i++)
                    {
                        float t = n == 1 ? 0.5f : i / (float)(n - 1);
                        float angle = Mathf.Lerp(-spec.spreadDegrees * 0.5f, spec.spreadDegrees * 0.5f, t);
                        into.Add(Radial(angle, RadialOrigin));
                    }
                    break;
                }
                case PatternKind.Ring:
                {
                    int n = Mathf.Max(3, spec.count);
                    int gap = RingGap(spec, n);
                    int start = Mathf.Min(n - 1, Mathf.FloorToInt(seed * n));
                    float step = 360f / n;
                    for (int i = 0; i < n; i++)
                    {
                        if ((i - start + n) % n < gap) continue;
                        into.Add(Radial(i * step, RadialOrigin));
                    }
                    break;
                }
                case PatternKind.Cross:
                {
                    int arms = Mathf.Max(2, spec.count);
                    int perArm = Mathf.Max(1, spec.perArm);
                    float turn = seed < 0.5f ? 0f : 180f / arms;
                    for (int a = 0; a < arms; a++)
                    {
                        float angle = turn + a * 360f / arms;
                        for (int k = 0; k < perArm; k++) into.Add(Radial(angle, RadialOrigin + k * ArmSpacing));
                    }
                    break;
                }
                case PatternKind.Curtain:
                {
                    int n = Mathf.Max(2, spec.count);
                    CurtainShape(spec, out float half, out float gapWidth);
                    float gapCenter = Mathf.Lerp(-half + gapWidth * 0.5f, half - gapWidth * 0.5f, seed);
                    for (int i = 0; i < n; i++)
                    {
                        float x = Mathf.Lerp(-half, half, i / (float)(n - 1));
                        if (Mathf.Abs(x - gapCenter) < gapWidth * 0.5f) continue;
                        into.Add(new Shot(new Vector2(x, RadialOrigin), 0f));
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// A maior brecha da formação, em metros. Radiais: o maior vão entre direções vizinhas, medido em
        /// <paramref name="referenceDistance"/> do atirador. Cortina: o maior vão entre faixas vizinhas (as bordas da
        /// cortina contam como faixas). Sem disparos, infinita.
        /// </summary>
        public static float LargestGap(in PatternSpec spec, List<Shot> shots, float referenceDistance)
        {
            if (shots == null || shots.Count == 0) return float.PositiveInfinity;
            if (spec.kind == PatternKind.Curtain)
            {
                CurtainShape(spec, out float half, out _);
                var xs = new List<float>(shots.Count + 2) { -half, half };
                foreach (var s in shots) xs.Add(s.origin.x);
                xs.Sort();
                float best = 0f;
                for (int i = 1; i < xs.Count; i++) best = Mathf.Max(best, xs[i] - xs[i - 1]);
                return best;
            }

            var angles = new List<float>(shots.Count);
            foreach (var s in shots) angles.Add(Mathf.Repeat(s.angle, 360f));
            angles.Sort();
            float widest = 360f - angles[angles.Count - 1] + angles[0];
            for (int i = 1; i < angles.Count; i++) widest = Mathf.Max(widest, angles[i] - angles[i - 1]);
            return widest * Mathf.Deg2Rad * referenceDistance;
        }

        /// <summary>Há por onde passar: a maior brecha, menos o tamanho de um projétil de cada lado, é pelo menos <paramref name="minGap"/>.</summary>
        public static bool HasGap(in PatternSpec spec, List<Shot> shots, float referenceDistance, float minGap, float projectileRadius) =>
            LargestGap(spec, shots, referenceDistance) - 2f * projectileRadius >= minGap;

        /// <summary>Origem e direção no mundo de um disparo, com o atirador em <paramref name="position"/> virado para <paramref name="yaw"/>.</summary>
        public static void ToWorld(in Shot shot, Vector3 position, float yaw, float height, out Vector3 origin, out Vector3 direction)
        {
            var rotation = Quaternion.Euler(0f, yaw, 0f);
            origin = position + rotation * shot.LocalOrigin + Vector3.up * height;
            direction = rotation * shot.LocalDirection;
        }

        /// <summary>
        /// A linha do aviso de um disparo: começa onde o projétil sai e segue na direção dele por <paramref name="length"/>
        /// metros, rente ao chão. Devolve o centro e a rotação (o eixo z da linha é a direção do tiro).
        /// </summary>
        public static void WarningLine(in Shot shot, Vector3 position, float yaw, float length, out Vector3 center, out Quaternion rotation)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 direction = shot.LocalDirection;
            center = position + turn * (shot.LocalOrigin + direction * (length * 0.5f)) + Vector3.up * 0.03f;
            rotation = turn * Quaternion.LookRotation(direction);
        }

        static Shot Radial(float angle, float distance)
        {
            Vector3 d = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            return new Shot(new Vector2(d.x, d.z) * distance, angle);
        }

        static int RingGap(in PatternSpec spec, int slots) => Mathf.Clamp(spec.gapSlots, 1, slots - 1);

        static void CurtainShape(in PatternSpec spec, out float half, out float gapWidth)
        {
            gapWidth = Mathf.Max(0f, spec.gapWidth);
            float width = Mathf.Max(spec.width, gapWidth + 1f);
            gapWidth = Mathf.Min(gapWidth, width * 0.8f);
            half = width * 0.5f;
        }
    }
}
