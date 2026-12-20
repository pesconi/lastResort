using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>
    /// Resumo da medição (fatia 3.7b): lê as linhas de um ou mais <c>tentativas.jsonl</c> e conta tempo por setor e por sala,
    /// morte por sala, causa da morte e melhoria escolhida. Lógica pura (sem Unity além do JsonUtility): linha ilegível é ignorada.
    /// </summary>
    public sealed class AttemptSummary
    {
        public sealed class SectorStat
        {
            public int sector;
            /// <summary>Tentativas que entraram no setor, e quantas o venceram ou morreram nele.</summary>
            public int visits, clears, deaths;
            public float clearSeconds;
            public float bestClearSeconds;
            public float AverageClearSeconds => clears > 0 ? clearSeconds / clears : 0f;
        }

        public sealed class RoomStat
        {
            public int sector;
            public string name;
            public int visits;
            public int clears;
            public float clearSeconds;
            public int deaths;
            public int damage;
            public float AverageClearSeconds => clears > 0 ? clearSeconds / clears : 0f;
            public float DeathRate => visits > 0 ? (float)deaths / visits : 0f;
        }

        readonly List<AttemptReport> attempts = new List<AttemptReport>();
        readonly Dictionary<string, RoomStat> rooms = new Dictionary<string, RoomStat>();
        readonly SortedDictionary<int, SectorStat> sectors = new SortedDictionary<int, SectorStat>();
        readonly Dictionary<string, int> deathCauses = new Dictionary<string, int>();
        readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();

        public int Attempts => attempts.Count;
        public int Skipped { get; private set; }
        static bool IsWin(AttemptReport a) => a.outcome == AttemptReport.SectorComplete || a.outcome == AttemptReport.CycleComplete;

        /// <summary>Partidas vencidas: ciclo inteiro ou, nas linhas antigas, o setor 1 (que era o fim).</summary>
        public int Wins => attempts.Count(IsWin);
        public int CycleWins => attempts.Count(a => a.outcome == AttemptReport.CycleComplete);
        public int Deaths => attempts.Count(a => a.outcome == AttemptReport.Death);
        public int Abandoned => attempts.Count(a => a.outcome == AttemptReport.Abandoned);
        /// <summary>Por nome de sala; fora do setor 1 a chave leva o setor na frente (<see cref="RoomKey"/>).</summary>
        public IReadOnlyDictionary<string, RoomStat> Rooms => rooms;
        public IReadOnlyDictionary<int, SectorStat> Sectors => sectors;

        public static string RoomKey(int sector, string room) => sector <= 1 ? room : "Setor " + sector + " · " + room;
        public IReadOnlyDictionary<string, int> DeathCauses => deathCauses;
        public IReadOnlyDictionary<string, int> Upgrades => upgrades;

        // Ofertas de melhoria (4.3c). Linhas de antes da 4.3c não têm o que foi oferecido e entram só em Upgrades.
        readonly Dictionary<string, int> offered = new Dictionary<string, int>();
        readonly Dictionary<int, int> chosenLevels = new Dictionary<int, int>();
        readonly Dictionary<string, int> chosenQualities = new Dictionary<string, int>();
        /// <summary>Quantas vezes cada melhoria foi oferecida (só linhas com a lista do que foi oferecido).</summary>
        public IReadOnlyDictionary<string, int> Offered => offered;
        /// <summary>Escolhas por nível da carta (nível 1, 2, 3).</summary>
        public IReadOnlyDictionary<int, int> ChosenLevels => chosenLevels;
        /// <summary>Escolhas por qualidade ("comum", "rara", "fraca").</summary>
        public IReadOnlyDictionary<string, int> ChosenQualities => chosenQualities;
        /// <summary>Ofertas medidas, quantas foram dilema, e quantos pactos foram oferecidos e escolhidos.</summary>
        public int OffersMeasured { get; private set; }
        public int Dilemmas { get; private set; }
        public int PactsOffered { get; private set; }
        public int PactsChosen { get; private set; }

        /// <summary>Média do tempo de jogo das tentativas vencidas (0 sem vitória).</summary>
        public float WinAveragePlaySeconds => Average(attempts.Where(IsWin).Select(a => a.playSeconds));
        public float WinAverageRealSeconds => Average(attempts.Where(IsWin).Select(a => a.realSeconds));
        public float WinBestPlaySeconds { get { var w = attempts.Where(IsWin).Select(a => a.playSeconds).ToList(); return w.Count > 0 ? w.Min() : 0f; } }
        public float AveragePlaySeconds => Average(attempts.Select(a => a.playSeconds));

        public static AttemptSummary FromLines(IEnumerable<string> lines)
        {
            var summary = new AttemptSummary();
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                AttemptReport report = null;
                try { report = JsonUtility.FromJson<AttemptReport>(line); } catch (Exception) { }
                if (report == null || report.rooms == null || string.IsNullOrEmpty(report.outcome)) { summary.Skipped++; continue; }
                summary.Add(report);
            }
            return summary;
        }

        /// <summary>Lê vários arquivos; arquivo ausente ou ilegível é ignorado.</summary>
        public static AttemptSummary FromFiles(IEnumerable<string> paths)
        {
            var lines = new List<string>();
            foreach (var path in paths)
            {
                try { lines.AddRange(System.IO.File.ReadAllLines(path)); } catch (Exception) { }
            }
            return FromLines(lines);
        }

        void AddSectors(AttemptReport report)
        {
            if (report.rooms.Count == 0) return;
            int last = report.rooms.Max(r => r.Sector);
            foreach (var group in report.rooms.GroupBy(r => r.Sector))
            {
                if (!sectors.TryGetValue(group.Key, out var stat)) sectors[group.Key] = stat = new SectorStat { sector = group.Key };
                stat.visits++;
                if (group.Key == last && !IsWin(report))
                {
                    if (report.outcome == AttemptReport.Death) stat.deaths++;
                    continue;
                }
                // Venceu o setor: há sala de um setor seguinte, ou a partida terminou em vitória.
                float seconds = group.Sum(r => r.seconds);
                stat.clears++;
                stat.clearSeconds += seconds;
                stat.bestClearSeconds = stat.clears == 1 ? seconds : Math.Min(stat.bestClearSeconds, seconds);
            }
        }

        void Add(AttemptReport report)
        {
            attempts.Add(report);
            AddSectors(report);
            for (int i = 0; i < report.rooms.Count; i++)
            {
                var r = report.rooms[i];
                string name = RoomKey(r.Sector, string.IsNullOrEmpty(r.room) ? "sala " + r.index : r.room);
                if (!rooms.TryGetValue(name, out var stat)) rooms[name] = stat = new RoomStat { name = name, sector = r.Sector };
                stat.visits++;
                stat.damage += r.damageTaken;
                if (r.cleared) { stat.clears++; stat.clearSeconds += r.seconds; }
                bool last = i == report.rooms.Count - 1;
                if (last && report.outcome == AttemptReport.Death && !r.cleared) stat.deaths++;
                if (!string.IsNullOrEmpty(r.upgrade)) Bump(upgrades, r.upgrade);
                AddOffer(r);
            }
            if (report.outcome == AttemptReport.Death) Bump(deathCauses, string.IsNullOrEmpty(report.deathCause) ? "desconhecido" : report.deathCause);
        }

        void AddOffer(RoomReport r)
        {
            if (r.offers == null || r.offers.Count == 0) return;
            OffersMeasured++;
            if (r.dilemma) Dilemmas++;
            foreach (var c in r.offers)
            {
                if (c == null || string.IsNullOrEmpty(c.name)) continue;
                Bump(offered, c.name);
                if (c.pact) PactsOffered++;
                if (!c.chosen) continue;
                if (c.fusion) continue; // fusão não tem nível nem qualidade
                if (c.pact) PactsChosen++;
                int level = c.level < 1 ? 1 : c.level;
                chosenLevels.TryGetValue(level, out int n);
                chosenLevels[level] = n + 1;
                Bump(chosenQualities, string.IsNullOrEmpty(c.quality) ? "comum" : c.quality);
            }
        }

        static void Bump(Dictionary<string, int> map, string key) { map.TryGetValue(key, out int n); map[key] = n + 1; }

        static float Average(IEnumerable<float> values)
        {
            var list = values.ToList();
            return list.Count > 0 ? list.Average() : 0f;
        }

        static string Time(float s) => ((int)(s / 60f)).ToString(CultureInfo.InvariantCulture) + " min " + (s % 60f).ToString("0", CultureInfo.InvariantCulture) + " s";

        public string Format()
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("RESUMO DA MEDIÇÃO");
            sb.AppendLine("Tentativas: " + Attempts + " (vitórias " + Wins + ", mortes " + Deaths + ", abandonos " + Abandoned + ")"
                + (Skipped > 0 ? "; linhas ilegíveis ignoradas: " + Skipped : ""));
            sb.AppendLine();
            sb.AppendLine("TEMPO POR SETOR");
            if (Attempts == 0) sb.AppendLine("  sem tentativas");
            else
            {
                sb.AppendLine("  média de qualquer tentativa: " + Time(AveragePlaySeconds));
                foreach (var s in sectors.Values)
                    sb.AppendLine("  setor " + s.sector + ": " + s.visits + " entradas, " + s.clears + " vencidos, " + s.deaths + " mortes"
                        + (s.clears > 0 ? "; tempo para vencer: média " + Time(s.AverageClearSeconds) + ", melhor " + Time(s.bestClearSeconds) + "  [meta: 8 a 12 min]" : ""));
                if (Wins > 0)
                    sb.AppendLine("  partida vencida" + (CycleWins < Wins ? " (nas versões antigas, só o setor 1)" : "") + ": média " + Time(WinAveragePlaySeconds) + " de jogo (" + Time(WinAverageRealSeconds)
                        + " de relógio), melhor " + Time(WinBestPlaySeconds));
                else sb.AppendLine("  sem vitória ainda");
            }
            sb.AppendLine();
            sb.AppendLine("POR SALA (ordem de visitas)");
            foreach (var r in rooms.Values.OrderByDescending(x => x.deaths).ThenByDescending(x => x.visits).ThenBy(x => x.name))
                sb.AppendLine("  " + r.name + ": " + r.visits + " visitas, tempo médio limpa " + r.AverageClearSeconds.ToString("0.0", ci)
                    + " s, mortes " + r.deaths + " (" + (r.DeathRate * 100f).ToString("0", ci) + "%), dano médio "
                    + (r.visits > 0 ? (float)r.damage / r.visits : 0f).ToString("0.0", ci));
            sb.AppendLine();
            sb.AppendLine("CAUSA DA MORTE");
            if (deathCauses.Count == 0) sb.AppendLine("  nenhuma morte");
            foreach (var kv in deathCauses.OrderByDescending(x => x.Value).ThenBy(x => x.Key)) sb.AppendLine("  " + kv.Key + ": " + kv.Value);
            sb.AppendLine();
            sb.AppendLine("MELHORIAS ESCOLHIDAS");
            if (upgrades.Count == 0) sb.AppendLine("  nenhuma registrada");
            foreach (var kv in upgrades.OrderByDescending(x => x.Value).ThenBy(x => x.Key)) sb.AppendLine("  " + kv.Key + ": " + kv.Value);
            sb.AppendLine();
            sb.AppendLine("OFERTAS DE MELHORIA");
            if (OffersMeasured == 0) sb.AppendLine("  nenhuma medida (linhas de antes dos níveis e pactos não guardam o que foi oferecido)");
            else
            {
                sb.AppendLine("  ofertas: " + OffersMeasured + ", dilemas " + Dilemmas + ", pactos oferecidos " + PactsOffered + " e escolhidos " + PactsChosen);
                sb.AppendLine("  escolhidas por nível: " + string.Join(", ", chosenLevels.OrderBy(x => x.Key).Select(x => "nível " + x.Key + ": " + x.Value)));
                sb.AppendLine("  escolhidas por qualidade: " + string.Join(", ", chosenQualities.OrderBy(x => x.Key).Select(x => x.Key + ": " + x.Value)));
                foreach (var kv in offered.OrderByDescending(x => x.Value).ThenBy(x => x.Key))
                {
                    upgrades.TryGetValue(kv.Key, out int taken);
                    sb.AppendLine("  " + kv.Key + ": oferecida " + kv.Value + ", escolhida " + taken);
                }
            }
            return sb.ToString();
        }
    }
}
