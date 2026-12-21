using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Contas de plano do chão usadas por controle, mira e golpes.</summary>
    public static class CombatMath
    {
        /// <summary>Converte a entrada 2D (x = direita, y = frente) em direção no chão relativa à câmera.</summary>
        public static Vector3 CameraRelative(Vector2 input, Vector3 cameraForward)
        {
            Vector3 forward = Flatten(cameraForward);
            if (forward == Vector3.zero) forward = Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 world = right * input.x + forward * input.y;
            return world.sqrMagnitude > 1f ? world.normalized : world;
        }

        /// <summary>Tira a altura e normaliza; zero se a direção não tem componente no chão.</summary>
        public static Vector3 Flatten(Vector3 v)
        {
            v.y = 0f;
            float sq = v.sqrMagnitude;
            return sq < 0.000001f ? Vector3.zero : v / Mathf.Sqrt(sq);
        }

        /// <summary>O alvo está dentro do arco (ângulo total, em graus) à frente?</summary>
        public static bool IsInsideArc(Vector3 forward, Vector3 toTarget, float arcDegrees)
        {
            Vector3 f = Flatten(forward);
            Vector3 t = Flatten(toTarget);
            if (t == Vector3.zero) return true;
            if (f == Vector3.zero) return false;
            return Vector3.Angle(f, t) <= arcDegrees * 0.5f;
        }

        /// <summary>Até onde a esfera do golpe (raio <paramref name="radius"/>, centro a <paramref name="reach"/> à frente) chega neste ângulo, em radianos.</summary>
        public static float StrikeEdge(float reach, float radius, float angle)
        {
            float side = reach * Mathf.Sin(angle);
            return Mathf.Max(0f, reach * Mathf.Cos(angle) + Mathf.Sqrt(Mathf.Max(0f, radius * radius - side * side)));
        }
    }
}
