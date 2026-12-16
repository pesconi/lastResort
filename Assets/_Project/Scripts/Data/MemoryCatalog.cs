using UnityEngine;

namespace LastResort.Data
{
    /// <summary>As memórias do jogo em ordem de número. A tela de memória procura aqui pelo número liberado.</summary>
    [CreateAssetMenu(menuName = "LastResort/Catálogo de memórias", fileName = "CatalogoMemorias")]
    public sealed class MemoryCatalog : ScriptableObject
    {
        public MemoryData[] memories = new MemoryData[0];

        public MemoryData Find(int number)
        {
            foreach (var memory in memories)
                if (memory != null && memory.number == number) return memory;
            return null;
        }
    }
}
