using System;

namespace LastResort.Core
{
    /// <summary>
    /// O que o sorteio precisa saber de um setor (sai do <c>SectorDefinition</c>). A sala 0 é a entrada (a cápsula, no
    /// setor 1), as salas 1..<see cref="PoolSize"/> são de combate e <see cref="BossRoom"/> é a do chefão (negativo = sem chefão).
    /// </summary>
    public readonly struct SectorPlan : IEquatable<SectorPlan>
    {
        public SectorPlan(int number, int poolSize, int bossRoom = -1,
            int minRooms = SectorGenerator.DefaultMinRooms, int maxRooms = SectorGenerator.DefaultMaxRooms)
        {
            Number = number;
            PoolSize = poolSize;
            BossRoom = bossRoom;
            MinRooms = minRooms;
            MaxRooms = maxRooms;
        }

        public int Number { get; }
        public int PoolSize { get; }
        public int BossRoom { get; }
        /// <summary>Menor e maior tamanho da sequência, contando a entrada e o chefão.</summary>
        public int MinRooms { get; }
        public int MaxRooms { get; }
        public bool HasBoss => BossRoom >= 0;

        public bool Equals(SectorPlan o) => Number == o.Number && PoolSize == o.PoolSize && BossRoom == o.BossRoom
                                            && MinRooms == o.MinRooms && MaxRooms == o.MaxRooms;
        public override bool Equals(object obj) => obj is SectorPlan other && Equals(other);
        public override int GetHashCode() => unchecked((Number * 397 ^ PoolSize) * 397 ^ BossRoom);
    }
}
