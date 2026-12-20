using System.Collections;
using System.Collections.Generic;

namespace LastResort.Data
{
    /// <summary>Qualidade sorteada de uma carta (fatia 4.3c): multiplica o efeito do degrau (comum 1, rara +50%, fraca −30%).</summary>
    public enum UpgradeQuality { Common, Rare, Weak }

    /// <summary>
    /// Uma carta de melhoria: qual é, em que nível ela fica ao ser pega e com que qualidade. É o que a tela oferece,
    /// o que a tentativa guarda e o que a conta dos números lê. <see cref="strength"/> é o multiplicador da qualidade,
    /// gravado na hora do sorteio (vem de <see cref="UpgradeRules"/>), para a conta não depender do asset depois.
    /// </summary>
    public readonly struct UpgradePick
    {
        public readonly UpgradeData data;
        /// <summary>Nível que a melhoria passa a ter com esta carta (1 a 3).</summary>
        public readonly int level;
        public readonly UpgradeQuality quality;
        public readonly float strength;

        public UpgradePick(UpgradeData data, int level, UpgradeQuality quality = UpgradeQuality.Common, float strength = 1f)
        {
            this.data = data;
            this.level = level < 1 ? 1 : level;
            this.quality = quality;
            this.strength = strength;
        }

        public bool IsPact => data != null && data.isPact;
        public bool IsFusion => data != null && data.isFusion;
    }

    /// <summary>
    /// As melhorias pegas na tentativa, na ordem. Lê-se como lista de <see cref="UpgradeData"/> (uma entrada por carta,
    /// então a repetida é o nível mais alto, como a HUD e os efeitos já esperavam) e guarda também o nível e a qualidade
    /// de cada carta em <see cref="Picks"/>, que é o que a conta dos números usa.
    /// </summary>
    public sealed class UpgradeSelection : IReadOnlyList<UpgradeData>
    {
        readonly List<UpgradePick> picks = new List<UpgradePick>();

        public IReadOnlyList<UpgradePick> Picks => picks;
        public int Count => picks.Count;
        public UpgradeData this[int index] => picks[index].data;

        public void Add(UpgradePick pick)
        {
            if (pick.data != null) picks.Add(pick);
        }

        public void Clear() => picks.Clear();

        /// <summary>Nível atual de uma melhoria (0 se ainda não foi pega).</summary>
        public int LevelOf(UpgradeData data)
        {
            int level = 0;
            foreach (var p in picks) if (p.data == data && p.level > level) level = p.level;
            return level;
        }

        public IEnumerator<UpgradeData> GetEnumerator()
        {
            foreach (var p in picks) yield return p.data;
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
