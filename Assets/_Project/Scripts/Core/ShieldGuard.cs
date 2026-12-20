using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Regra do escudo (4.4): bloqueia o que vem de dentro do arco da frente, com a guarda fechada.</summary>
    public static class ShieldGuard
    {
        /// <param name="forward">Para onde o escudo aponta.</param>
        /// <param name="hitDirection">Direção do empurrão do golpe (de quem bateu para quem apanha).</param>
        /// <param name="arcDegrees">Arco total da frente; 0 desliga o escudo.</param>
        /// <param name="open">Guarda aberta (recuperação do golpe do próprio escudeiro): não bloqueia nada.</param>
        public static bool Blocks(Vector3 forward, Vector3 hitDirection, float arcDegrees, bool open)
        {
            if (open || arcDegrees <= 0f) return false;
            Vector3 incoming = -CombatMath.Flatten(hitDirection);
            Vector3 front = CombatMath.Flatten(forward);
            if (incoming == Vector3.zero || front == Vector3.zero) return false;
            return Vector3.Angle(front, incoming) <= arcDegrees * 0.5f;
        }
    }

    /// <summary>Hesitação do Civil armado (4.4): o que fazer antes de atacar.</summary>
    public enum HesitationKind { None, Pause, Retreat }

    public static class Hesitation
    {
        /// <summary>Sorteio puro: <paramref name="roll"/> e <paramref name="kindRoll"/> em [0,1).</summary>
        public static HesitationKind Roll(float roll, float kindRoll, float chance, float retreatShare)
        {
            if (chance <= 0f || roll >= chance) return HesitationKind.None;
            return kindRoll < retreatShare ? HesitationKind.Retreat : HesitationKind.Pause;
        }
    }

    /// <summary>Vagas de ataque de um bando (4.4): no máximo <c>max</c> atacam ao mesmo tempo, os outros cercam.</summary>
    public sealed class SwarmGroup
    {
        public int Max { get; }
        public int Attacking { get; private set; }
        public int Members { get; private set; }
        public SwarmGroup(int max) { Max = max < 1 ? 1 : max; }

        public int Join() => Members++;
        public bool TryAcquire()
        {
            if (Attacking >= Max) return false;
            Attacking++;
            return true;
        }
        public void Release() { if (Attacking > 0) Attacking--; }
    }
}
