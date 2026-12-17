using System.IO;
using LastResort.Core;
using NUnit.Framework;

namespace LastResort.Tests.EditMode
{
    /// <summary>Fatia 3.7b: o resumo lê tentativas.jsonl e dá os números certos.</summary>
    public sealed class AttemptSummaryTests
    {
        static AttemptReport Win() => new AttemptReport
        {
            outcome = AttemptReport.SectorComplete, playSeconds = 600f, realSeconds = 660f, sequenceLength = 3,
            rooms =
            {
                new RoomReport { index = 0, room = "Cápsula", seconds = 5f, cleared = true },
                new RoomReport { index = 1, room = "Doca", seconds = 50f, cleared = true, damageTaken = 10, upgrade = "Lâmina rápida", waves = 3 },
                new RoomReport { index = 2, room = "Posto de segurança", seconds = 90f, cleared = true, upgrade = "Couraça" },
            },
        };

        static AttemptReport Death() => new AttemptReport
        {
            outcome = AttemptReport.Death, deathCause = "Atirador", playSeconds = 100f, realSeconds = 110f,
            rooms =
            {
                new RoomReport { index = 0, room = "Cápsula", seconds = 5f, cleared = true },
                new RoomReport { index = 1, room = "Doca", seconds = 70f, cleared = true, damageTaken = 20, upgrade = "Couraça" },
                new RoomReport { index = 2, room = "Esteira", seconds = 25f, cleared = false, damageTaken = 40 },
            },
        };

        static string[] Lines() => new[] { Win().ToJsonLine(), Death().ToJsonLine(), "", "{isto não é json", "{\"outcome\":\"\"}" };

        [Test]
        public void CountsAttemptsAndOutcomes_IgnoringBadLines()
        {
            var s = AttemptSummary.FromLines(Lines());
            Assert.AreEqual(2, s.Attempts);
            Assert.AreEqual(1, s.Wins);
            Assert.AreEqual(1, s.Deaths);
            Assert.AreEqual(2, s.Skipped);
        }

        [Test]
        public void TimePerSector()
        {
            var s = AttemptSummary.FromLines(Lines());
            Assert.AreEqual(600f, s.WinAveragePlaySeconds, 0.01f);
            Assert.AreEqual(660f, s.WinAverageRealSeconds, 0.01f);
            Assert.AreEqual(600f, s.WinBestPlaySeconds, 0.01f);
            Assert.AreEqual(350f, s.AveragePlaySeconds, 0.01f);
        }

        [Test]
        public void TimeAndDeathsPerRoom()
        {
            var s = AttemptSummary.FromLines(Lines());
            var doca = s.Rooms["Doca"];
            Assert.AreEqual(2, doca.visits);
            Assert.AreEqual(60f, doca.AverageClearSeconds, 0.01f);
            Assert.AreEqual(0, doca.deaths);
            var esteira = s.Rooms["Esteira"];
            Assert.AreEqual(1, esteira.visits);
            Assert.AreEqual(1, esteira.deaths);
            Assert.AreEqual(1f, esteira.DeathRate, 0.001f);
            Assert.AreEqual(0, s.Rooms["Posto de segurança"].deaths);
        }

        [Test]
        public void DeathCausesAndUpgrades()
        {
            var s = AttemptSummary.FromLines(Lines());
            Assert.AreEqual(1, s.DeathCauses["Atirador"]);
            Assert.AreEqual(2, s.Upgrades["Couraça"]);
            Assert.AreEqual(1, s.Upgrades["Lâmina rápida"]);
        }

        [Test]
        public void ReadsAndMergesSeveralFiles()
        {
            string a = Path.GetTempFileName(), b = Path.GetTempFileName();
            try
            {
                File.WriteAllText(a, Win().ToJsonLine() + "\n");
                File.WriteAllText(b, Death().ToJsonLine() + "\n" + Death().ToJsonLine() + "\n");
                var s = AttemptSummary.FromFiles(new[] { a, b, "arquivo-que-nao-existe.jsonl" });
                Assert.AreEqual(3, s.Attempts);
                Assert.AreEqual(2, s.Rooms["Esteira"].deaths);
                Assert.AreEqual(2, s.DeathCauses["Atirador"]);
            }
            finally { File.Delete(a); File.Delete(b); }
        }

        [Test]
        public void FormatMentionsTheKeyNumbers()
        {
            string text = AttemptSummary.FromLines(Lines()).Format();
            StringAssert.Contains("Tentativas: 2", text);
            StringAssert.Contains("10 min 0 s", text);
            StringAssert.Contains("Esteira", text);
            StringAssert.Contains("Atirador: 1", text);
            StringAssert.Contains("Couraça: 2", text);
        }

        [Test]
        public void OldReportsWithoutNewFieldsStillRead()
        {
            const string old = "{\"seed\":1,\"outcome\":\"morte\",\"deathCause\":\"X\",\"rooms\":[{\"index\":1,\"room\":\"Doca\",\"seconds\":10.0,\"cleared\":false}]}";
            var s = AttemptSummary.FromLines(new[] { old });
            Assert.AreEqual(1, s.Attempts);
            Assert.AreEqual(1, s.Rooms["Doca"].deaths);
        }

        [Test]
        public void EmptyInputGivesAReadableSummary()
        {
            var s = AttemptSummary.FromLines(new string[0]);
            Assert.AreEqual(0, s.Attempts);
            StringAssert.Contains("sem tentativas", s.Format());
        }
    }
}
