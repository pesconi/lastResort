using System;

namespace LastResort.Core
{
    /// <summary>
    /// Até onde uma tentativa foi no ciclo: o setor (1, 2, 3...) e a sala dentro dele (índice na sequência). Compara
    /// primeiro o setor: a entrada do setor 2 é mais funda que qualquer sala do setor 1, seja qual for o tamanho sorteado.
    /// </summary>
    public readonly struct CycleDepth : IComparable<CycleDepth>, IEquatable<CycleDepth>
    {
        /// <summary>Nenhuma tentativa terminou ainda.</summary>
        public static readonly CycleDepth None = new CycleDepth(0, -1);

        public CycleDepth(int sector, int room)
        {
            Sector = sector;
            Room = room;
        }

        public int Sector { get; }
        public int Room { get; }
        public bool IsNone => Sector <= 0;

        public int CompareTo(CycleDepth other) => Sector != other.Sector ? Sector.CompareTo(other.Sector) : Room.CompareTo(other.Room);
        public static bool operator >(CycleDepth a, CycleDepth b) => a.CompareTo(b) > 0;
        public static bool operator <(CycleDepth a, CycleDepth b) => a.CompareTo(b) < 0;

        public bool Equals(CycleDepth other) => Sector == other.Sector && Room == other.Room;
        public override bool Equals(object obj) => obj is CycleDepth other && Equals(other);
        public override int GetHashCode() => unchecked(Sector * 397 ^ Room);
        public override string ToString() => IsNone ? "nenhuma" : "setor " + Sector + ", sala " + Room;
    }
}
