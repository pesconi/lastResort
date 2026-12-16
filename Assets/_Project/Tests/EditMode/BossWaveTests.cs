using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests.EditMode
{
    public sealed class BossWaveTests
    {
        static WaveRule[] Rules() => new[]
        {
            new WaveRule { firstDelay = 4f, interval = 16f, chasers = 2, shooters = 1, maxAlive = 3 },
            new WaveRule { firstDelay = 2.5f, interval = 12f, chasers = 2, shooters = 1, maxAlive = 4 },
            new WaveRule { firstDelay = 2f, interval = 9f, chasers = 2, shooters = 2, maxAlive = 5 },
        };

        /// <summary>Avança o relógio em passos de 0,5 s até sair uma onda (ou estourar o limite de segundos).</summary>
        static WaveSpawn Advance(BossWavePlanner planner, int phase, int alive, float maxSeconds, out float elapsed)
        {
            elapsed = 0f;
            while (elapsed < maxSeconds)
            {
                elapsed += 0.5f;
                var wave = planner.Tick(0.5f, phase, alive, true);
                if (wave.Total > 0) return wave;
            }
            return default;
        }

        [Test]
        public void FirstWaveOfEachPhaseComesAfterItsDelay()
        {
            var planner = new BossWavePlanner(Rules());
            var wave = Advance(planner, 0, 0, 30f, out float t);
            Assert.AreEqual(4f, t, 0.01f);
            Assert.AreEqual(2, wave.chasers);
            Assert.AreEqual(1, wave.shooters);

            wave = Advance(planner, 1, 0, 30f, out t); // a troca de fase reinicia o relógio com o atraso da fase nova
            Assert.AreEqual(2.5f, t, 0.01f);
            Assert.AreEqual(3, wave.Total);

            wave = Advance(planner, 2, 0, 30f, out t);
            Assert.AreEqual(2f, t, 0.01f);
            Assert.AreEqual(4, wave.Total);
            Assert.AreEqual(3, planner.WavesSpawned);
        }

        [Test]
        public void WavesRepeatAtTheIntervalOfThePhase()
        {
            var planner = new BossWavePlanner(Rules());
            Advance(planner, 0, 0, 30f, out _);
            Advance(planner, 0, 0, 30f, out float t);
            Assert.AreEqual(16f, t, 0.01f);
        }

        [Test]
        public void AliveLimitShrinksTheWaveAndFullRoomWaits()
        {
            var planner = new BossWavePlanner(Rules());
            // 1 vaga na fase 1 (limite 3, 2 vivos): sai só 1 perseguidor.
            var wave = Advance(planner, 0, 2, 30f, out _);
            Assert.AreEqual(1, wave.chasers);
            Assert.AreEqual(0, wave.shooters);

            // Sala cheia: nada entra, por mais que passe o tempo.
            Assert.AreEqual(0, Advance(planner, 0, 3, 60f, out _).Total);
            // Abriu uma vaga: entra na hora.
            Assert.AreEqual(1, planner.Tick(0.1f, 0, 2, true).Total);
        }

        [Test]
        public void ChasersComeBeforeShootersWhenRoomIsShort()
        {
            var planner = new BossWavePlanner(Rules());
            var wave = Advance(planner, 2, 2, 30f, out _); // limite 5, 2 vivos: 3 vagas = 2 perseguidores + 1 atirador
            Assert.AreEqual(2, wave.chasers);
            Assert.AreEqual(1, wave.shooters);
        }

        [Test]
        public void NeverExceedsTheLimitWithAnyAliveCount()
        {
            var rules = Rules();
            for (int phase = 0; phase < 3; phase++)
            for (int alive = 0; alive <= rules[phase].maxAlive + 2; alive++)
            {
                var planner = new BossWavePlanner(rules);
                var wave = Advance(planner, phase, alive, 30f, out _);
                Assert.LessOrEqual(alive + wave.Total, Mathf.Max(alive, rules[phase].maxAlive), "fase " + phase + ", vivos " + alive);
            }
        }

        [Test]
        public void NoWavesAfterTheBossDies()
        {
            var planner = new BossWavePlanner(Rules());
            Advance(planner, 0, 0, 30f, out _);
            Assert.AreEqual(0, planner.Tick(100f, 0, 0, false).Total);
            // Nem se o chefe "voltar" a contar como vivo: morto é morto.
            Assert.AreEqual(0, planner.Tick(100f, 2, 0, true).Total);
            Assert.AreEqual(1, planner.WavesSpawned);
        }

        [Test]
        public void PhaseBeyondTheRulesUsesTheLastRule()
        {
            var planner = new BossWavePlanner(Rules());
            Assert.AreEqual(4, Advance(planner, 7, 0, 30f, out _).Total);
        }

        [Test]
        public void EmptyRulesAreRejected()
        {
            Assert.Throws<System.ArgumentException>(() => new BossWavePlanner(new WaveRule[0]));
        }

        [Test]
        public void ShippedTuningIsConsistent()
        {
            var tuning = ScriptableObject.CreateInstance<BossWaveTuning>();
            var rules = tuning.Rules();
            Assert.AreEqual(3, rules.Length);
            for (int i = 0; i < rules.Length; i++)
            {
                Assert.Greater(rules[i].firstDelay, 0f);
                Assert.Greater(rules[i].interval, 0f);
                Assert.GreaterOrEqual(rules[i].maxAlive, rules[i].chasers + rules[i].shooters - 1, "fase " + (i + 1));
                Assert.GreaterOrEqual(rules[i].maxAlive, 1);
            }
            // Fica mais difícil a cada fase: mais vivos e ondas mais frequentes.
            Assert.Greater(rules[2].maxAlive, rules[0].maxAlive);
            Assert.Less(rules[2].interval, rules[0].interval);
            Object.DestroyImmediate(tuning);
        }

        [Test]
        public void BossShotsGrowPerPhase()
        {
            var boss = ScriptableObject.CreateInstance<BossTuning>();
            Assert.AreEqual(0, boss.burstFromPhase); // tiro de longe já na fase 1
            Assert.AreEqual(1, boss.BurstCount(0));
            Assert.AreEqual(3, boss.BurstCount(1));
            Assert.AreEqual(5, boss.BurstCount(2));
            Object.DestroyImmediate(boss);
        }
    }
}
