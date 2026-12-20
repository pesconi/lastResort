using System.Collections.Generic;
using LastResort.Data;

namespace LastResort.Hud
{
    /// <summary>Uma melhoria da tentativa na coluna da HUD e o nível dela (cada carta pega sobe um nível).</summary>
    public readonly struct UpgradeStack
    {
        public readonly UpgradeData Upgrade;
        public readonly int Count;

        public UpgradeStack(UpgradeData upgrade, int count)
        {
            Upgrade = upgrade;
            Count = count;
        }

        /// <summary>O nível quando passa do primeiro ("II", "III"); vazio no nível I (4.3c: era "×n").</summary>
        public string Badge => Count > 1 ? UpgradeInfo.Roman(Count) : "";
    }

    /// <summary>Situação de uma sala nos tracinhos do painel do setor.</summary>
    public enum RoomPip { Done, Current, Pending }

    /// <summary>Os textos e valores que a HUD mostra, separados do desenho para serem testados.</summary>
    public static class HudText
    {
        public const string Provisional = "(provisório)";

        public static string HealthCurrent(int current) => current < 0 ? "0" : current.ToString();
        public static string HealthMax(int max) => "/ " + max;
        public static string Dodge(float readiness) => readiness >= 1f ? "pronta" : "";

        public static string SectorTitle(int number, string place) =>
            "SETOR " + number + (string.IsNullOrEmpty(place) ? "" : " · " + place.ToUpperInvariant());

        /// <summary>Nome do chefão na barra: em maiúsculas, sem o selo interno de texto provisório (como no desenho aprovado).</summary>
        public static string BossName(string name) =>
            string.IsNullOrEmpty(name) ? "CHEFÃO" : name.Replace(Provisional, "").Trim().ToUpperInvariant();

        public static string PauseStats(int clears, int deaths) => "Salas limpas: " + clears + "    Mortes: " + deaths;

        public static List<UpgradeStack> Stack(IReadOnlyList<UpgradeData> picked)
        {
            var stacks = new List<UpgradeStack>();
            if (picked == null) return stacks;
            foreach (var upgrade in picked)
            {
                if (upgrade == null) continue;
                int at = stacks.FindIndex(s => s.Upgrade == upgrade);
                if (at < 0) stacks.Add(new UpgradeStack(upgrade, 1));
                else stacks[at] = new UpgradeStack(upgrade, stacks[at].Count + 1);
            }
            return stacks;
        }

        /// <summary>
        /// Tracinhos das salas de combate e, por último, a do chefão (a entrada fica fora).
        /// <paramref name="index"/> é a posição na sequência; <paramref name="cleared"/>, se a sala atual já está limpa.
        /// </summary>
        public static RoomPip[] Pips(int sequenceLength, int index, bool cleared)
        {
            var pips = new RoomPip[sequenceLength > 1 ? sequenceLength - 1 : 0];
            for (int i = 0; i < pips.Length; i++)
            {
                int room = i + 1;
                pips[i] = room < index || (room == index && cleared) ? RoomPip.Done : room == index ? RoomPip.Current : RoomPip.Pending;
            }
            return pips;
        }
    }
}
