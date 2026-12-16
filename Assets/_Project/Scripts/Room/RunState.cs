using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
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
        /// <summary>Sala do chefão, a última de toda tentativa; negativo = setor sem chefão.</summary>
        public static int BossRoom { get; private set; } = -1;
        /// <summary>Quantas tentativas começaram desde que o jogo abriu.</summary>
        public static int Runs { get; private set; }

        static readonly List<UpgradeData> upgrades = new List<UpgradeData>();
        /// <summary>Melhorias escolhidas nesta tentativa, na ordem. Zeram quando uma tentativa nova começa.</summary>
        public static IReadOnlyList<UpgradeData> Upgrades => upgrades;

        /// <summary>Guarda uma melhoria escolhida; vale até o fim da tentativa.</summary>
        public static void AddUpgrade(UpgradeData upgrade)
        {
            if (upgrade != null) upgrades.Add(upgrade);
        }

        public static bool HasRun => Sequence != null;
        public static int CurrentRoom => HasRun ? Sequence[Index] : SectorGenerator.Capsule;
        public static bool IsLastRoom => HasRun && Index >= Sequence.Length - 1;

        /// <summary>Volta ao estado de antes de qualquer tentativa (para testes).</summary>
        public static void ResetForTests() => ResetStatics();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Sequence = null;
            Index = 0;
            Seed = 0;
            PoolSize = 0;
            BossRoom = -1;
            Runs = 0;
            CarriedHealth = -1;
            upgrades.Clear();
        }

        /// <summary>Garante uma tentativa com este conjunto de salas (começa uma se não houver).</summary>
        public static void Ensure(int poolSize, int bossRoom = -1)
        {
            if (HasRun && PoolSize == poolSize && BossRoom == bossRoom) return;
            BossRoom = bossRoom;
            NewRun(poolSize);
        }

        /// <summary>Larga a tentativa em curso (volta ao menu): a próxima cena do setor sorteia uma nova.</summary>
        public static void Abandon()
        {
            Sequence = null;
            Index = 0;
            CarriedHealth = -1;
            upgrades.Clear();
        }

        /// <summary>A sala atual é a do chefão.</summary>
        public static bool IsBossRoom => HasRun && BossRoom >= 0 && CurrentRoom == BossRoom;

        /// <summary>Sorteia uma sequência nova e volta para a cápsula, com vida cheia.</summary>
        public static void NewRun(int poolSize) => NewRun(poolSize, Random.Range(0, int.MaxValue));

        /// <summary>Tentativa nova com uma semente escolhida (a mesma semente dá a mesma sequência).</summary>
        public static void NewRun(int poolSize, int seed)
        {
            PoolSize = poolSize;
            Seed = seed;
            Sequence = BossRoom >= 0 ? SectorGenerator.GenerateWithBoss(Seed, poolSize, BossRoom) : SectorGenerator.Generate(Seed, poolSize);
            Index = 0;
            CarriedHealth = -1;
            upgrades.Clear();
            Runs++;
        }

        /// <summary>Reimpressão depois da morte: tentativa nova, de volta à cápsula.</summary>
        public static void Reprint() => NewRun(PoolSize > 0 ? PoolSize : 1);

        /// <summary>Passa para a sala seguinte. Depois da última (sem chefão), começa outra tentativa.</summary>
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
