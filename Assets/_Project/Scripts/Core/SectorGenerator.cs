using System;
using System.Collections.Generic;

namespace LastResort.Core
{
    /// <summary>
    /// Sorteia a sequência de salas de um setor a partir de um conjunto feito à mão. O índice 0 é a cápsula de
    /// impressão: sempre a primeira e só uma vez. As salas de combate (1..poolSize) saem de um "saco": todas
    /// aparecem antes de alguma repetir, e a mesma sala nunca vem duas vezes seguidas. Mesma semente, mesma sequência.
    /// </summary>
    public static class SectorGenerator
    {
        public const int Capsule = 0;
        public const int DefaultMinRooms = 8;
        public const int DefaultMaxRooms = 10;

        /// <param name="seed">Semente do sorteio.</param>
        /// <param name="poolSize">Quantas salas de combate existem (índices 1..poolSize).</param>
        /// <param name="minRooms">Mínimo de salas, contando a cápsula.</param>
        /// <param name="maxRooms">Máximo de salas, contando a cápsula.</param>
        public static int[] Generate(int seed, int poolSize, int minRooms = DefaultMinRooms, int maxRooms = DefaultMaxRooms)
        {
            if (poolSize < 1) throw new ArgumentOutOfRangeException(nameof(poolSize), "É preciso ao menos uma sala de combate.");
            if (minRooms < 2 || maxRooms < minRooms) throw new ArgumentOutOfRangeException(nameof(minRooms));

            var random = new Random(seed);
            int count = random.Next(minRooms, maxRooms + 1);
            var rooms = new int[count];
            rooms[0] = Capsule;

            var bag = new List<int>(poolSize);
            for (int i = 1; i < count; i++)
            {
                if (bag.Count == 0) Refill(bag, poolSize);
                int pick = random.Next(bag.Count);
                // Com mais de uma sala, evita repetir a anterior (só acontece na virada do saco).
                if (bag[pick] == rooms[i - 1] && bag.Count > 1) pick = (pick + 1 + random.Next(bag.Count - 1)) % bag.Count;
                else if (bag[pick] == rooms[i - 1] && poolSize > 1)
                {
                    // Saco com só a sala repetida: troca pela próxima de um saco novo.
                    int last = bag[pick];
                    bag.Clear();
                    Refill(bag, poolSize);
                    bag.Remove(last);
                    pick = random.Next(bag.Count);
                    rooms[i] = bag[pick];
                    bag.RemoveAt(pick);
                    bag.Add(last);
                    continue;
                }
                rooms[i] = bag[pick];
                bag.RemoveAt(pick);
            }
            return rooms;
        }

        /// <summary>
        /// Como <see cref="Generate"/>, mas a última sala do sorteio vira a sala do chefão (<paramref name="bossRoom"/>,
        /// fora do conjunto 1..poolSize). O tamanho do setor não muda.
        /// </summary>
        public static int[] GenerateWithBoss(int seed, int poolSize, int bossRoom,
            int minRooms = DefaultMinRooms, int maxRooms = DefaultMaxRooms)
        {
            if (bossRoom <= poolSize || bossRoom <= Capsule)
                throw new ArgumentOutOfRangeException(nameof(bossRoom), "A sala do chefão fica fora da cápsula e do conjunto.");
            var rooms = Generate(seed, poolSize, minRooms, maxRooms);
            rooms[rooms.Length - 1] = bossRoom;
            return rooms;
        }

        /// <summary>Sequência de salas do setor descrito por <paramref name="plan"/>.</summary>
        public static int[] Generate(int seed, in SectorPlan plan) => plan.HasBoss
            ? GenerateWithBoss(seed, plan.PoolSize, plan.BossRoom, plan.MinRooms, plan.MaxRooms)
            : Generate(seed, plan.PoolSize, plan.MinRooms, plan.MaxRooms);

        static void Refill(List<int> bag, int poolSize)
        {
            for (int room = 1; room <= poolSize; room++) bag.Add(room);
        }
    }
}
