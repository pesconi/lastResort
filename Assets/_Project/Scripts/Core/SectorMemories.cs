using System;
using System.Collections.Generic;

namespace LastResort.Core
{
    /// <summary>
    /// Quais memórias um setor libera e por qual gatilho da bíblia. 0 = sem memória nesse gatilho. É dado do setor
    /// (<c>SectorDefinition</c>); um número só deve entrar aqui quando a memória existir no catálogo.
    /// </summary>
    [Serializable]
    public sealed class SectorMemories
    {
        /// <summary>Entrar no setor pela porta do anterior.</summary>
        public int entry;
        /// <summary>Metade do setor.</summary>
        public int midpoint;
        /// <summary>Vencer o chefão.</summary>
        public int boss;
        /// <summary>"Avanço", na ordem; só saem em tentativas que chegaram a este setor.</summary>
        public int[] advance = new int[0];

        /// <summary>Só o setor 1 (para quem usa a história sem carregar a campanha).</summary>
        public static IReadOnlyList<SectorMemories> FirstSectorOnly() => new[]
        {
            new SectorMemories { midpoint = StoryProgress.MidpointMemory, boss = StoryProgress.BossMemory, advance = new[] { 2, 3, 5, 6 } },
        };
    }
}
