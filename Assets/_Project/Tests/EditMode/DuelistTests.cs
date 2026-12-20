using System.Collections.Generic;
using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Room;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests.EditMode
{
    /// <summary>Etapa 4.6: o colega (chefão 2): escolha dos golpes, teto da esquiva, barreiras, ondas e os números reais.</summary>
    public class DuelistTests
    {
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Dados/" + path + ".asset");

        static readonly DuelistRules Rules = new DuelistRules { strikeRange = 2.6f, comboAbortRange = 4.2f, dashMinDistance = 5.5f, holdChance = 0.7f };

        static DuelistSituation Near(int phase = 0) => new DuelistSituation { phase = phase, distance = 2f, dashReady = true, roll = 0.9f };

        // ---------------------------------------------------------------- escolha

        [Test]
        public void NearStartsSlashAndFarDashes()
        {
            Assert.AreEqual(DuelistMove.Slash, DuelistPlanner.Choose(Rules, Near()));
            var far = Near();
            far.distance = 8f;
            Assert.AreEqual(DuelistMove.Dash, DuelistPlanner.Choose(Rules, far));
            far.dashReady = false;
            Assert.AreEqual(DuelistMove.None, DuelistPlanner.Choose(Rules, far), "sem avanço pronto ele anda");
        }

        [Test]
        public void ComboEndsInFinisherAndIsDroppedWhenFar()
        {
            var s = Near();
            s.comboRemaining = 2;
            Assert.AreEqual(DuelistMove.Slash, DuelistPlanner.Choose(Rules, s));
            s.comboRemaining = 1;
            Assert.AreEqual(DuelistMove.Finisher, DuelistPlanner.Choose(Rules, s));
            s.distance = 5f;
            Assert.AreEqual(DuelistMove.None, DuelistPlanner.Choose(Rules, s));
        }

        [Test]
        public void DodgeBeatsEverythingButAComboInProgress()
        {
            var s = Near();
            s.dodgeWanted = true;
            s.holdReady = true;
            s.roll = 0f;
            Assert.AreEqual(DuelistMove.Dodge, DuelistPlanner.Choose(Rules, s));
            s.comboRemaining = 2;
            Assert.AreEqual(DuelistMove.Slash, DuelistPlanner.Choose(Rules, s), "no meio da sequência ele não foge");
        }

        [Test]
        public void HoldNeedsReadinessAndAGoodRoll()
        {
            var s = Near(1);
            s.holdReady = true;
            s.roll = 0.5f;
            Assert.AreEqual(DuelistMove.Hold, DuelistPlanner.Choose(Rules, s));
            s.roll = 0.95f;
            Assert.AreEqual(DuelistMove.Slash, DuelistPlanner.Choose(Rules, s));
            s.roll = 0f;
            s.holdReady = false;
            Assert.AreEqual(DuelistMove.Slash, DuelistPlanner.Choose(Rules, s));
        }

        [Test]
        public void BackshotReplacesTheOpeningStrikeWhenDue()
        {
            var s = Near();
            s.backshotDue = true;
            Assert.AreEqual(DuelistMove.Backshot, DuelistPlanner.Choose(Rules, s));
        }

        // ---------------------------------------------------------------- esquiva com teto

        [Test]
        public void DodgeNeedsEnoughRecentHits()
        {
            var b = new DodgeBudget(3, 2f, 5f, 2);
            b.RegisterHit(0f); b.RegisterHit(1f);
            Assert.IsFalse(b.Wanted(1.5f, 0));
            b.RegisterHit(1.8f);
            Assert.IsTrue(b.Wanted(1.9f, 0));
        }

        [Test]
        public void OldHitsDoNotCount()
        {
            var b = new DodgeBudget(3, 2f, 5f, 2);
            b.RegisterHit(0f); b.RegisterHit(1f); b.RegisterHit(5f);
            Assert.IsFalse(b.Wanted(5.1f, 0));
        }

        [Test]
        public void DodgeHasCooldownAndPhaseCap()
        {
            var b = new DodgeBudget(2, 2f, 5f, 2);
            b.RegisterHit(0f); b.RegisterHit(0.1f);
            Assert.IsTrue(b.Wanted(0.2f, 0));
            b.Used(0.2f);
            b.RegisterHit(1f); b.RegisterHit(1.1f);
            Assert.IsFalse(b.Wanted(1.2f, 0), "pausa de 5 s");
            b.RegisterHit(5.3f); b.RegisterHit(5.4f);
            Assert.IsTrue(b.Wanted(5.5f, 0));
            b.Used(5.5f);
            b.RegisterHit(11f); b.RegisterHit(11.1f);
            Assert.IsFalse(b.Wanted(11.2f, 0), "só 2 por fase");
            Assert.IsTrue(b.Wanted(11.2f, 1), "fase nova, cota nova");
        }

        [Test]
        public void HeavyPressureStillLeavesMostOfTheFightHittable()
        {
            // Acerto a cada 0,3 s durante 90 s: ele esquiva no máximo 2 vezes por fase (e nunca mais que 1 a cada 5 s).
            var b = new DodgeBudget(3, 2f, 5f, 2);
            int dodges = 0;
            float last = -100f;
            for (float t = 0f; t < 90f; t += 0.3f)
            {
                int phase = Mathf.Min(2, (int)(t / 30f));
                b.RegisterHit(t);
                if (!b.Wanted(t, phase)) continue;
                b.Used(t);
                dodges++;
                Assert.GreaterOrEqual(t - last, 5f);
                last = t;
            }
            Assert.LessOrEqual(dodges, 6);
            Assert.GreaterOrEqual(dodges, 1);
        }

        // ---------------------------------------------------------------- barreiras

        [Test]
        public void BarrierRisesAfterTheWarning()
        {
            var life = new BarrierLife(1.6f, 7f, 2f);
            Assert.AreEqual(BarrierState.Warn, life.State);
            life.Tick(1.5f, false);
            Assert.AreEqual(BarrierState.Warn, life.State, "ainda em aviso");
            life.Tick(0.2f, false);
            Assert.AreEqual(BarrierState.Up, life.State);
            life.Tick(6.9f, false);
            Assert.AreEqual(BarrierState.Up, life.State);
            life.Tick(0.2f, false);
            Assert.AreEqual(BarrierState.Gone, life.State, "some no fim");
            Assert.IsFalse(life.Cancelled);
        }

        [Test]
        public void BarrierNeverRisesOnSomeoneAndCancelsAfterTheHold()
        {
            var life = new BarrierLife(1f, 7f, 2f);
            for (float t = 0f; t < 10f && life.State == BarrierState.Warn; t += 0.1f) life.Tick(0.1f, true);
            Assert.AreEqual(BarrierState.Gone, life.State);
            Assert.IsTrue(life.Cancelled, "ocupada o tempo todo: cancela, nunca sobe");
        }

        [Test]
        public void BarrierWaitsWhileOccupiedThenRisesWhenFree()
        {
            var life = new BarrierLife(1f, 7f, 2f);
            life.Tick(1.1f, true);
            life.Tick(0.5f, true);
            Assert.AreEqual(BarrierState.Warn, life.State);
            life.Tick(0.1f, false);
            Assert.AreEqual(BarrierState.Up, life.State);
        }

        static WalkGrid OpenArena() => new WalkGrid(-9f, -6f, 30, 24, 0.6f, p => p.x > -9f && p.x < 9f && p.y > -6f && p.y < 8f);

        [Test]
        public void FootprintCoversTheWholeWall()
        {
            var shapes = new List<FireShape>();
            BarrierRules.Footprint(new Vector2(2f, 3f), 0f, 4.4f, 0.5f, shapes);
            Assert.GreaterOrEqual(shapes.Count, 5);
            Assert.IsTrue(BarrierRules.Covers(shapes, new Vector2(2f, 3f), 0f));
            Assert.IsTrue(BarrierRules.Covers(shapes, new Vector2(2f, 5.1f), 0f), "ponta da parede (girada 0 = ao longo de z)");
            Assert.IsFalse(BarrierRules.Covers(shapes, new Vector2(4f, 3f), 0.2f));
        }

        [Test]
        public void ValidBarriersAlwaysLeaveARouteAndStayOffThePlayer()
        {
            var grid = OpenArena();
            var rng = new System.Random(7);
            var door = new Vector2(0f, 7.5f);
            int accepted = 0;
            for (int i = 0; i < 400; i++)
            {
                var player = new Vector2((float)rng.NextDouble() * 14f - 7f, (float)rng.NextDouble() * 12f - 5f);
                var keep = new List<Vector2> { door, player };
                var existing = new List<FireShape>();
                for (int k = 0; k < 2; k++)
                {
                    var c = new Vector2((float)rng.NextDouble() * 16f - 8f, (float)rng.NextDouble() * 12f - 4f);
                    var shape = new List<FireShape>();
                    BarrierRules.Footprint(c, rng.Next(0, 8) * 22.5f, 4.4f, 0.5f, shape);
                    if (!BarrierRules.IsValid(shape, existing, keep, 2.2f, 1.2f, grid, 0.6f, 0.75f)) continue;
                    accepted++;
                    Assert.IsFalse(BarrierRules.Covers(shape, player, 0.6f), "em cima do jogador");
                    existing.AddRange(shape);
                    Assert.IsFalse(grid.Blocks(existing, 0.6f, keep, 0.75f), "sobrou sem rota");
                }
            }
            Assert.Greater(accepted, 100, "o teste precisa ter exercitado barreiras aceitas");
        }

        [Test]
        public void ABarrierThatSealsTheOnlyPassageIsRefused()
        {
            // Duas salas ligadas por uma passagem estreita: tampar a passagem corta a porta do resto.
            var grid = new WalkGrid(-9f, -6f, 30, 24, 0.6f, p =>
                (p.y > -6f && p.y < 0f && p.x > -9f && p.x < 9f) || (p.y >= 0f && p.y < 8f && p.x > -9f && p.x < 9f && Mathf.Abs(p.x) < 1.2f));
            var shape = new List<FireShape>();
            BarrierRules.Footprint(new Vector2(0f, 3f), 90f, 4.4f, 0.5f, shape);
            var keep = new List<Vector2> { new Vector2(0f, 7f), new Vector2(0f, -4f) };
            Assert.IsFalse(BarrierRules.IsValid(shape, new List<FireShape>(), keep, 0.5f, 1.2f, grid, 0.6f, 0.75f));
        }

        [Test]
        public void BarrierNearThePlayerOrDoorIsRefused()
        {
            var grid = OpenArena();
            var shape = new List<FireShape>();
            BarrierRules.Footprint(new Vector2(0f, 0f), 0f, 4.4f, 0.5f, shape);
            Assert.IsFalse(BarrierRules.IsValid(shape, new List<FireShape>(), new List<Vector2> { new Vector2(0f, 7.5f), new Vector2(1f, 0.5f) }, 2.2f, 1.2f, grid, 0.6f, 0.75f));
            Assert.IsTrue(BarrierRules.IsValid(shape, new List<FireShape>(), new List<Vector2> { new Vector2(0f, 7.5f), new Vector2(6f, -4f) }, 2.2f, 1.2f, grid, 0.6f, 0.75f));
        }

        // ---------------------------------------------------------------- reforços

        [Test]
        public void PlannerSpawnsCiviliansAndShieldsWithinRoom()
        {
            var planner = new BossWavePlanner(new[]
            {
                new WaveRule { firstDelay = 1f, interval = 10f, chasers = 0, shooters = 1, civilians = 2, shields = 1, maxAlive = 3 },
            });
            var wave = default(WaveSpawn);
            for (int i = 0; i < 20 && wave.Total == 0; i++) wave = planner.Tick(0.1f, 0, 0, true);
            Assert.AreEqual(0, wave.chasers);
            Assert.AreEqual(1, wave.shooters);
            Assert.AreEqual(2, wave.civilians);
            Assert.AreEqual(0, wave.shields, "o limite de vivos (3) corta o escudeiro");
            Assert.LessOrEqual(wave.Total, 3);
        }

        [Test]
        public void OldRulesStillMeanChasersAndShootersOnly()
        {
            var planner = new BossWavePlanner(new[] { new WaveRule { firstDelay = 0.5f, interval = 9f, chasers = 2, shooters = 1, maxAlive = 5 } });
            var wave = planner.Tick(1f, 0, 0, true);
            Assert.AreEqual(2, wave.chasers);
            Assert.AreEqual(1, wave.shooters);
            Assert.AreEqual(0, wave.civilians + wave.shields);
        }

        // ---------------------------------------------------------------- números reais

        [Test]
        public void EveryStrikeWarnsLongEnoughAndLeavesAnOpening()
        {
            var t = Load<DuelistTuning>("AjustesChefe2");
            Assert.IsNotNull(t);
            var timings = new[] { t.slash.timing, t.finisher.timing, t.dash.timing, t.backshotTiming, t.holdTiming };
            foreach (var timing in timings) Assert.GreaterOrEqual(timing.windup, 0.45f, "tempo de reação");
            Assert.GreaterOrEqual(t.finisher.timing.recovery, 0.7f, "o golpe final abre a guarda");
            Assert.GreaterOrEqual(t.dash.timing.recovery, 0.7f, "o avanço abre a guarda");
            Assert.GreaterOrEqual(t.backshotTiming.recovery, 0.5f);
            Assert.GreaterOrEqual(t.holdTiming.recovery, 0.7f);
            Assert.GreaterOrEqual(t.phaseChange.windup, 0.8f);
        }

        [Test]
        public void NoSingleThingKillsAFullHealthPlayer()
        {
            var t = Load<DuelistTuning>("AjustesChefe2");
            var player = Load<PlayerTuning>("AjustesJogador");
            int max = player.maxHealth;
            Assert.LessOrEqual(Mathf.Max(t.slash.damage, t.finisher.damage, t.dash.damage), 40);
            for (int phase = 0; phase < 3; phase++)
            {
                Assert.Less(t.WorstComboDamage(phase), max, "sequência inteira acertando, fase " + (phase + 1));
                Assert.Less(t.Shots(phase) * t.shot.damage, max * 0.6f, "leque inteiro acertando");
                Assert.GreaterOrEqual(t.ComboMin(phase), 2);
                Assert.LessOrEqual(t.ComboMax(phase), 3);
            }
            Assert.LessOrEqual(t.finisher.damage + t.dash.damage + t.slash.damage, 90, "três golpes seguidos de tipos diferentes ainda não matam");
        }

        [Test]
        public void DodgeIsCappedAndPhasesAreThree()
        {
            var t = Load<DuelistTuning>("AjustesChefe2");
            Assert.LessOrEqual(t.dodgesPerPhase, 2);
            Assert.GreaterOrEqual(t.dodgeCooldown, 4f);
            Assert.GreaterOrEqual(t.hitsToDodge, 3);
            Assert.AreEqual(3, new BossPhaseMachine(t.phaseThresholds).PhaseCount);
            Assert.AreEqual(0, t.Barriers(0), "sem barreiras na fase 1");
            Assert.Greater(t.Barriers(1), 0);
            Assert.GreaterOrEqual(t.Barriers(2), t.Barriers(1));
            var baseTuning = Load<EnemyTuning>("AjustesChefe2Base");
            Assert.AreEqual(600, baseTuning.maxHealth);
        }

        [Test]
        public void ReinforcementsAreFewerThanBossOneAndGiveTimeToReact()
        {
            var w = Load<BossWaveTuning>("AjustesOndasChefe2");
            var one = Load<BossWaveTuning>("AjustesOndasChefe");
            var rules = w.Rules();
            var rulesOne = one.Rules();
            Assert.AreEqual(3, rules.Length);
            for (int i = 0; i < 3; i++)
            {
                int total = rules[i].chasers + rules[i].shooters + rules[i].civilians + rules[i].shields;
                int totalOne = rulesOne[i].chasers + rulesOne[i].shooters;
                Assert.Less(total, totalOne, "menos reforços que o chefão 1, fase " + (i + 1));
                Assert.LessOrEqual(rules[i].maxAlive, rulesOne[i].maxAlive);
                Assert.LessOrEqual(rules[i].shields, 1, "no máximo 1 escudeiro");
                Assert.GreaterOrEqual(rules[i].firstDelay, 3.5f, "tempo depois da troca de fase");
                Assert.GreaterOrEqual(rules[i].interval, 12f);
            }
            foreach (var enemy in new[] { "AjustesCivil", "AjustesAtirador", "AjustesEscudeiro" })
                Assert.GreaterOrEqual(Load<EnemyTuning>(enemy).firstAttackDelay, 0.8f, enemy + ": o reforço não ataca ao nascer");
        }

        [Test]
        public void BarrierNumbersGiveWarningAndRoom()
        {
            var b = Load<BarrierTuning>("AjustesBarreiras");
            var t = Load<DuelistTuning>("AjustesChefe2");
            Assert.GreaterOrEqual(b.warnSeconds, 1.2f);
            Assert.Greater(b.upSeconds, b.warnSeconds);
            Assert.LessOrEqual(b.maxAlive, 2);
            Assert.GreaterOrEqual(b.minReachFraction, 0.7f);
            Assert.Less(b.upSeconds, t.holdCooldown, "a pausa do chamado passa de uma barreira de pé");
        }

        // ---------------------------------------------------------------- nome coberto e chamado

        [Test]
        public void NameIsCoveredInOnePlace()
        {
            Assert.IsNull(ProtagonistName.Real, "o dono ainda não decidiu o nome (2026-12-20)");
            string text = ProtagonistName.Fill("…" + ProtagonistName.Token + "… pare…");
            Assert.AreEqual("…" + ProtagonistName.Covered + "… pare…", text);
            Assert.IsFalse(text.Contains(ProtagonistName.Token));
            Assert.IsFalse(ProtagonistName.Covered.Any(char.IsLetter), "blocos, nunca letras");
        }

        [Test]
        public void SectorTwoHasTheColleagueAndTwoCallsInNoise()
        {
            var sector = Load<SectorDefinition>("Setores/Setor2");
            Assert.AreEqual(EnemyRole.Boss, sector.boss.role);
            Assert.AreNotEqual(Load<SectorDefinition>("Setores/Setor1").boss, sector.boss, "o chefão 2 não é o do setor 1");
            StringAssert.DoesNotContain("olega", sector.bossName, "a barra não revela quem ele é");
            var calls = sector.voice.ForEvent(VoiceEvent.BossCall);
            Assert.AreEqual(2, calls.Count, "uma fala por troca de fase");
            foreach (var call in calls)
            {
                StringAssert.Contains(ProtagonistName.Token, call.text);
                Assert.IsTrue(call.textIsPlaceholder);
                Assert.LessOrEqual(call.text.Split(' ').Length, 2 + 1, "uma ou duas palavras soltas");
            }
            Assert.AreEqual(0, Load<SectorDefinition>("Setores/Setor3").voice.ForEvent(VoiceEvent.BossCall).Count);
            Assert.IsTrue(sector.enemies.Any(e => e.role == EnemyRole.Civilian) && sector.enemies.Any(e => e.role == EnemyRole.Ranged) && sector.enemies.Any(e => e.role == EnemyRole.Shield));
        }

        [Test]
        public void BossOneIsUntouched()
        {
            var b = Load<BossTuning>("AjustesChefe");
            Assert.AreEqual(520, Load<EnemyTuning>("AjustesChefeBase").maxHealth);
            Assert.AreEqual(2, b.phaseThresholds.Length);
            var one = Load<BossWaveTuning>("AjustesOndasChefe");
            Assert.AreEqual(0, one.civiliansByPhase.Length + one.shieldsByPhase.Length);
        }
    }
}
