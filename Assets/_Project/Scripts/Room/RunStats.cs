using UnityEngine;

namespace LastResort.Room
{
    /// <summary>Contagem da sessão de jogo (sobrevive ao reinício da sala, zera ao sair do Play).</summary>
    public static class RunStats
    {
        public static int Deaths { get; private set; }
        public static int Clears { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Deaths = 0;
            Clears = 0;
        }

        public static void AddDeath() => Deaths++;
        public static void AddClear() => Clears++;
    }
}
