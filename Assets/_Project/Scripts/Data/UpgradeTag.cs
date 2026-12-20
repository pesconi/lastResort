using System.Collections.Generic;

namespace LastResort.Data
{
    /// <summary>Etiqueta de uma melhoria (fatia 4.3d): de que parte do jogador ela cuida. Uma fusão junta duas melhorias certas.</summary>
    public enum UpgradeTag { Strike, Movement, Dodge, Body }

    public static class UpgradeTags
    {
        public static string Label(UpgradeTag tag)
        {
            switch (tag)
            {
                case UpgradeTag.Strike: return "GOLPE";
                case UpgradeTag.Movement: return "MOVIMENTO";
                case UpgradeTag.Dodge: return "ESQUIVA";
                default: return "CORPO";
            }
        }

        /// <summary>As etiquetas escritas, sem repetir: "GOLPE + ESQUIVA".</summary>
        public static string Join(IReadOnlyList<UpgradeTag> tags)
        {
            if (tags == null || tags.Count == 0) return "";
            var seen = new List<UpgradeTag>();
            var parts = new List<string>();
            foreach (var t in tags)
            {
                if (seen.Contains(t)) continue;
                seen.Add(t);
                parts.Add(Label(t));
            }
            return string.Join(" + ", parts);
        }
    }
}
