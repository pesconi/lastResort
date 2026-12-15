using LastResort.Core;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// A tentativa em andamento: a sequência sorteada de salas, em qual delas o jogador está e a vida que ele
    /// leva para a próxima. Vive entre recargas de cena (estático, como <see cref="RunStats"/>). Morrer
    /// começa uma tentativa nova, que volta à cápsula de impressão.
    /// </summary>
    public static class RunState
    {
        /// <summary>Vida a levar para a próxima sala; negativo = vida cheia.</summary>
        public static int CarriedHealth { get; set; } = -1;
        public static int Seed { get; private set; }
        public static int[] Sequence { get; private set; }
        public static int Index { get; private set; }
        public static int PoolSize { get; private set; }
        /// <summary>Quantas tentativas começaram desde que o jogo abriu.</summary>
        public static int Runs { get; private set; }

        public static bool HasRun => Sequence != null;
        public static int CurrentRoom => HasRun ? Sequence[Index] : SectorGenerator.Capsule;
        public static bool IsLastRoom => HasRun && Index >= Sequence.Length - 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Sequence = null;
            Index = 0;
            Seed = 0;
            PoolSize = 0;
            Runs = 0;
            CarriedHealth = -1;
        }

        /// <summary>Garante uma tentativa com este conjunto de salas (começa uma se não houver).</summary>
        public static void Ensure(int poolSize)
        {
            if (!HasRun || PoolSize != poolSize) NewRun(poolSize);
        }

        /// <summary>Sorteia uma sequência nova e volta para a cápsula, com vida cheia.</summary>
        public static void NewRun(int poolSize)
        {
            PoolSize = poolSize;
            Seed = Random.Range(0, int.MaxValue);
            Sequence = SectorGenerator.Generate(Seed, poolSize);
            Index = 0;
            CarriedHealth = -1;
            Runs++;
        }

        /// <summary>Reimpressão depois da morte: tentativa nova, de volta à cápsula.</summary>
        public static void Reprint() => NewRun(PoolSize > 0 ? PoolSize : 1);

        /// <summary>Passa para a sala seguinte. Depois da última, começa outra tentativa (o chefão chega na 3.3).</summary>
        public static void Advance(int healthLeft)
        {
            if (!HasRun) return;
            if (IsLastRoom)
            {
                NewRun(PoolSize);
                return;
            }
            Index++;
            CarriedHealth = healthLeft;
        }
    }
}
