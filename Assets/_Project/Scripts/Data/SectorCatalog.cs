using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Os setores do ciclo, na ordem em que o jogador os atravessa.</summary>
    [CreateAssetMenu(menuName = "LastResort/Catálogo de setores", fileName = "CatalogoSetores")]
    public sealed class SectorCatalog : ScriptableObject
    {
        public SectorDefinition[] sectors = new SectorDefinition[0];

        public SectorDefinition First => sectors.Length > 0 ? sectors[0] : null;

        public SectorDefinition Find(int number) => sectors.FirstOrDefault(s => s != null && s.number == number);

        /// <summary>O setor seguinte; nulo depois do último.</summary>
        public SectorDefinition After(SectorDefinition sector)
        {
            int i = System.Array.IndexOf(sectors, sector);
            return i >= 0 && i + 1 < sectors.Length ? sectors[i + 1] : null;
        }

        /// <summary>Gatilhos de memória de cada setor, na ordem do catálogo.</summary>
        public IReadOnlyList<SectorMemories> Memories() => sectors.Select(s => s.memories).ToArray();
    }
}
