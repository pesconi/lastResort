using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Os tempos da recusa: a mão chega, a arma lê a mão, acusa e repele. Curto o bastante para caber numa corrida por cima dela.
    /// </summary>
    public static class RefusalBeat
    {
        public const float TouchAt = 0.08f, AccuseAt = 0.3f, Seconds = 0.7f;
        const float PushSeconds = 0.09f;

        /// <summary>Quanto a leitura já correu da ponta dos dedos ao antebraço (0 a 1); fora dela, negativo.</summary>
        public static float Scan(float age) => age < TouchAt || age >= AccuseAt ? -1f : (age - TouchAt) / (AccuseAt - TouchAt);

        /// <summary>Quanto a mão já foi jogada para trás depois de acusada (0 a 1).</summary>
        public static float Push(float age) => Mathf.Clamp01((age - AccuseAt) / PushSeconds);

        /// <summary>Quanto o braço obedece ao gesto: entra depressa, segura até a mão ser repelida e devolve à corrida.</summary>
        public static float ArmWeight(float age)
        {
            float enter = Mathf.Clamp01(age / TouchAt), leave = Mathf.Clamp01((Seconds - age) / (Seconds - AccuseAt - PushSeconds));
            return Mathf.Min(enter, leave);
        }
    }
}
