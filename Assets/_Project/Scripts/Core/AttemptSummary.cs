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
        public sealed class RoomStat
        {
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
        readonly Dictionary<string, int> deathCauses = new Dictionary<string, int>();
        readonly Dictionary<string, int> upgrades = new Dictionary<string, int>();

        public int Attempts => attempts.Count;
        public int Skipped { get; private set; }
        public int Wins => attempts.Count(a => a.outcome == AttemptReport.SectorComplete);
        public int Deaths => attempts.Count(a => a.outcome == AttemptReport.Death);
        public int Abandoned => attempts.Count(a => a.outcome == AttemptReport.Abandoned);
        public IReadOnlyDictionary<string, RoomStat> Rooms => rooms;
        public IReadOnlyDictionary<string, int> DeathCauses => deathCauses;
        public IReadOnlyDictionary<string, int> Upgrades => upgrades;

        /// <summary>Média do tempo de jogo das tentativas vencidas (0 sem vitória).</summary>
        public float WinAveragePlaySeconds => Average(attempts.Where(a => a.outcome == AttemptReport.SectorComplete).Select(a => a.playSeconds));
        public float WinAverageRealSeconds => Average(attempts.Where(a => a.outcome == AttemptReport.SectorComplete).Select(a => a.realSeconds));
        public float WinBestPlaySeconds { get { var w = attempts.Where(a => a.outcome == AttemptReport.SectorComplete).Select(a => a.playSeconds).ToList(); return w.Count > 0 ? w.Min() : 0f; } }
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

        void Add(AttemptReport report)
        {
            attempts.Add(report);
            for (int i = 0; i < report.rooms.Count; i++)
            {
                var r = report.rooms[i];
                string name = string.IsNullOrEmpty(r.room) ? "sala " + r.index : r.room;
                if (!rooms.TryGetValue(name, out var stat)) rooms[name] = stat = new RoomStat { name = name };
                stat.visits++;
                stat.damage += r.damageTaken;
                if (r.cleared) { stat.clears++; stat.clearSeconds += r.seconds; }
                bool last = i == report.rooms.Count - 1;
                if (last && report.outcome == AttemptReport.Death && !r.cleared) stat.deaths++;
                if (!string.IsNullOrEmpty(r.upgrade)) Bump(upgrades, r.upgrade);
            }
            if (report.outcome == AttemptReport.Death) Bump(deathCauses, string.IsNullOrEmpty(report.deathCause) ? "desconhecido" : report.deathCause);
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
                if (Wins > 0)
                    sb.AppendLine("  vitória: média " + Time(WinAveragePlaySeconds) + " de jogo (" + Time(WinAverageRealSeconds)
                        + " de relógio), melhor " + Time(WinBestPlaySeconds) + "  [meta: 8 a 12 min]");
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
            return sb.ToString();
        }
    }
}
