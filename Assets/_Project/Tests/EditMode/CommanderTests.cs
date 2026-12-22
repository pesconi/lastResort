using System.Linq;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Fatia 4.9: regras do chefão 3 (fases, escolha dos golpes, varredura, ordem de fogo, andar manco) e os assets reais.</summary>
    public sealed class CommanderTests
    {
        static readonly CommanderRules Rules = new CommanderRules { strikeRange = 2.8f, sweepRange = 6.8f, maxStrikesInARow = 2 };

        static CommanderSituation At(float distance) => new CommanderSituation { distance = distance, sweepReady = true };

        static T Asset<T>(string name) where T : ScriptableObject =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Dados/" + name + ".asset");

        [Test]
        public void Planner_ReturnSweepComesFirstThenOrder()
        {
            var s = At(1f);
            s.orderReady = true;
            s.returnSweep = true;
            Assert.AreEqual(CommanderMove.Sweep, CommanderPlanner.Choose(Rules, s));
            s.returnSweep = false;
            Assert.AreEqual(CommanderMove.Order, CommanderPlanner.Choose(Rules, s));
        }

        [Test]
        public void Planner_StrikesUpCloseAndOpensWithSweepAfterTwo()
        {
            var s = At(2f);
            Assert.AreEqual(CommanderMove.Strike, CommanderPlanner.Choose(Rules, s));
            s.strikesInARow = 2;
            Assert.AreEqual(CommanderMove.Sweep, CommanderPlanner.Choose(Rules, s));
            s.sweepReady = false;
            Assert.AreEqual(CommanderMove.Strike, CommanderPlanner.Choose(Rules, s));
        }

        [Test]
        public void Planner_DueSweepBeatsTheOrderAgainstAHuggingPlayer()
        {
            var s = At(2f);
            s.orderReady = true;
            Assert.AreEqual(CommanderMove.Order, CommanderPlanner.Choose(Rules, s));
            s.strikesInARow = 2;
            Assert.AreEqual(CommanderMove.Sweep, CommanderPlanner.Choose(Rules, s));
        }

        [Test]
        public void Planner_WalksWhenFarOrSweepNotReady()
        {
            Assert.AreEqual(CommanderMove.Sweep, CommanderPlanner.Choose(Rules, At(5f)));
            Assert.AreEqual(CommanderMove.None, CommanderPlanner.Choose(Rules, At(9f)));
            var s = At(5f);
            s.sweepReady = false;
            Assert.AreEqual(CommanderMove.None, CommanderPlanner.Choose(Rules, s));
        }

        [Test]
        public void Sweep_GoesFromOneEdgeToTheOther()
        {
            Assert.AreEqual(-90f, SweepMath.AngleAt(0f, 180f, 1), 0.001f);
            Assert.AreEqual(90f, SweepMath.AngleAt(1f, 180f, 1), 0.001f);
            Assert.AreEqual(90f, SweepMath.AngleAt(0f, 180f, -1), 0.001f);
            Assert.AreEqual(90f, SweepMath.AngleAt(2f, 180f, 1), 0.001f);
        }

        [Test]
        public void Sweep_CrossesOnlyWhatTheBeamPassed()
        {
            Assert.IsTrue(SweepMath.Crosses(-20f, 20f, 0f, 1f));
            Assert.IsTrue(SweepMath.Crosses(20f, -20f, 0f, 1f), "nos dois sentidos");
            Assert.IsTrue(SweepMath.Crosses(0f, 10f, 15f, 6f), "o corpo encosta no facho");
            Assert.IsFalse(SweepMath.Crosses(0f, 10f, 30f, 6f));
            Assert.IsFalse(SweepMath.Crosses(-90f, -40f, 170f, 6f), "atrás dele nunca");
            Assert.Greater(SweepMath.HalfWidth(0.6f, 1f), SweepMath.HalfWidth(0.6f, 6f));
        }

        [Test]
        public void Order_DropsMarksOneByOne()
        {
            Assert.AreEqual(1, StrikeSchedule.Due(0f, 0.45f, 4));
            Assert.AreEqual(2, StrikeSchedule.Due(0.46f, 0.45f, 4));
            Assert.AreEqual(4, StrikeSchedule.Due(10f, 0.45f, 4));
            Assert.AreEqual(2.45f, StrikeSchedule.LastImpact(4, 0.45f, 1.1f), 0.001f);
        }

        [Test]
        public void Limp_IsUnevenButKeepsThePace()
        {
            Assert.Greater(LimpCurve.Speed(0.2f), 1f);
            Assert.Less(LimpCurve.Speed(0.8f), 0.7f);
            float bad = LimpCurve.Dip((LimpCurve.GoodShare + 1f) * 0.5f), good = LimpCurve.Dip(LimpCurve.GoodShare * 0.5f);
            Assert.Greater(bad, good * 3f, "a perna ruim afunda muito mais");
            float mean = Enumerable.Range(0, 100).Average(i => LimpCurve.Speed(i / 100f));
            Assert.AreEqual(1f, mean, 0.1f);
        }

        // ------------------------------------------------------------ Assets reais

        [Test]
        public void Commander_HasThreePhasesAndIsTheToughestBoss()
        {
            var tuning = Asset<CommanderTuning>("AjustesChefe3");
            var body = Asset<EnemyTuning>("AjustesChefe3Base");
            var phases = new BossPhaseMachine(tuning.phaseThresholds);
            Assert.AreEqual(3, phases.PhaseCount);
            Assert.AreEqual(1, phases.PhaseFor(0.66f));
            Assert.AreEqual(2, phases.PhaseFor(0.2f));
            Assert.Greater(body.maxHealth, Asset<EnemyTuning>("AjustesChefeBase").maxHealth);
            Assert.Greater(body.maxHealth, Asset<EnemyTuning>("AjustesChefe2Base").maxHealth);
        }

        [Test]
        public void Commander_EveryBlowHasAWarningAndAnOpening()
        {
            var t = Asset<CommanderTuning>("AjustesChefe3");
            Assert.GreaterOrEqual(t.strikeTiming.windup, 0.5f);
            Assert.GreaterOrEqual(t.strikeTiming.recovery, 0.7f);
            Assert.GreaterOrEqual(t.returnWindup, 0.6f);
            for (int phase = 0; phase < 3; phase++)
            {
                Assert.GreaterOrEqual(t.SweepTiming(phase, false, false).windup, 0.9f);
                Assert.GreaterOrEqual(t.SweepTiming(phase, false, false).recovery, 1.4f, "abertura depois da varredura");
                Assert.Greater(t.OrderTiming(phase).recovery, t.markDelay, "as marcas se resolvem antes de ele agir de novo");
            }
            Assert.LessOrEqual(Mathf.Max(t.strikeDamage, t.sweepDamage, t.markDamage), 40);
            Assert.LessOrEqual(t.strikeDamage + t.sweepDamage + t.markDamage, 90, "um de cada não mata quem tem 100");
            Assert.Less(t.sweepArcByPhase.Max(), 360f, "sempre sobra lado de fora do leque");
        }

        [Test]
        public void Reinforcements_AreTheSector3MixWithoutShooters()
        {
            var waves = Asset<BossWaveTuning>("AjustesOndasChefe3");
            Assert.IsTrue(waves.shootersByPhase.All(n => n == 0));
            Assert.LessOrEqual(waves.maxAliveByPhase.Max(), 3);
            var planner = new BossWavePlanner(waves.Rules());
            var second = planner.Tick(waves.firstDelayByPhase[1], 1, 0, true);
            Assert.AreEqual(1, second.rams);
            var third = planner.Tick(waves.firstDelayByPhase[2], 2, 0, true);
            Assert.AreEqual(1, third.guards);
            Assert.AreEqual(0, third.shooters);
            Assert.LessOrEqual(third.Total, 3);
        }

        [Test]
        public void Sector3_EndsWithTheCommanderAndCallsInNoise()
        {
            var third = AssetDatabase.LoadAssetAtPath<SectorDefinition>("Assets/_Project/Dados/Setores/Setor3.asset");
            Assert.AreEqual("Inimigo_Comandante", third.boss.name);
            StringAssert.DoesNotContain("omandante", third.bossName);
            var calls = third.voice.ForEvent(VoiceEvent.BossCall);
            Assert.AreEqual(2, calls.Count);
            Assert.IsTrue(calls.All(c => c.textIsPlaceholder));
        }

        [Test]
        public void TestShortcut_ReachesTheCommander()
        {
            Assert.IsTrue(TestStart.Parse(new[] { "x", "-lr-teste", "chefao3" }, out var mode));
            Assert.AreEqual(TestStartMode.Boss3, mode);
        }

        [Test]
        public void ArtArgument_JoinsAnyShortcutAndIsReadWhole()
        {
            Assert.IsTrue(TestStart.Has(new[] { "x", "-lr-teste", "chefao3", "-lr-arte" }, TestStart.ArtArgument));
            Assert.IsFalse(TestStart.Has(new[] { "x", "-lr-teste", "chefao3", "-lr-arte-fotos", "p" }, TestStart.ArtArgument));
            Assert.IsTrue(TestStart.Has(new[] { "x", "-lr-vida-normal", "-lr-arte" }, TestStart.NormalHealthArgument));
        }

        [Test]
        public void ArtKit_DressesTheBossOfEverySector()
        {
            var kit = Resources.Load<ArtProofKit>("ProvaArte");
            foreach (int sector in new[] { 1, 3 }) // o do setor 2 entra com o modelo do colega
            {
                var boss = AssetDatabase.LoadAssetAtPath<SectorDefinition>($"Assets/_Project/Dados/Setores/Setor{sector}.asset").boss;
                var entry = System.Array.Find(kit.bosses, b => b.boss == boss);
                Assert.IsNotNull(entry.model, "chefão do setor " + sector);
            }
            Assert.AreEqual(2, kit.bosses.Length);
        }
    }
}
