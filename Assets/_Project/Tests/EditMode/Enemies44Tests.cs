using System.Linq;
using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests.EditMode
{
    /// <summary>Etapa 4.4 com os assets reais: números dos três inimigos e quem aparece em cada setor.</summary>
    public class Enemies44Tests
    {
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Dados/" + path + ".asset");
        static SectorDefinition Sector(int n) => Load<SectorDefinition>("Setores/Setor" + n);
        static readonly RoomWaveRules Rules = RoomWaveRules.Default;
        static readonly int[][] Rooms = { new[] { 3, 1, 0 }, new[] { 2, 2, 1 }, new[] { 4, 2, 0 }, new[] { 1, 1, 1 }, new[] { 5, 1, 1 } };

        static bool Has(SectorDefinition s, EnemyRole role) => s.enemies.Any(e => e != null && e.role == role);

        [Test]
        public void ShieldNumbers()
        {
            var t = Load<EnemyTuning>("AjustesEscudeiro");
            Assert.AreEqual(120, t.maxHealth);
            Assert.AreEqual(3f, t.moveSpeed, 0.001f);
            Assert.AreEqual(120f, t.blockArcDegrees, 0.001f);
            Assert.AreEqual(20, t.melee.damage);
            Assert.GreaterOrEqual(t.melee.timing.windup, 0.7f);
            Assert.Less(t.turnSpeed, 200f, "gira devagar");
            Assert.Greater(t.melee.timing.recovery, 0.5f, "a guarda aberta precisa de tempo");
        }

        [Test]
        public void RunnerNumbersDieInOneHitAndWarnLongEnough()
        {
            var t = Load<EnemyTuning>("AjustesCorredor");
            var player = Load<PlayerTuning>("AjustesJogador");
            Assert.LessOrEqual(t.maxHealth, 25);
            Assert.LessOrEqual(t.maxHealth, player.attack.damage);
            Assert.AreEqual(7.5f, t.moveSpeed, 0.001f);
            Assert.AreEqual(10, t.melee.damage);
            Assert.GreaterOrEqual(t.melee.timing.windup, 0.35f);
            Assert.AreEqual(2, t.swarmMaxAttackers);
        }

        [Test]
        public void CivilianNumbers()
        {
            var t = Load<EnemyTuning>("AjustesCivil");
            Assert.AreEqual(40, t.maxHealth);
            Assert.AreEqual(3.5f, t.moveSpeed, 0.001f);
            Assert.AreEqual(12, t.melee.damage);
            Assert.Greater(t.hesitateChance, 0f);
        }

        [Test]
        public void SectorsListTheirEnemies()
        {
            var s1 = Sector(1); var s2 = Sector(2); var s3 = Sector(3);
            Assert.IsTrue(Has(s1, EnemyRole.Civilian) && Has(s1, EnemyRole.Welder));
            Assert.IsFalse(Has(s1, EnemyRole.Shield) || Has(s1, EnemyRole.Swarm));
            Assert.IsTrue(Has(s2, EnemyRole.Shield) && Has(s2, EnemyRole.Swarm) && Has(s2, EnemyRole.Civilian) && Has(s2, EnemyRole.Ranged) && Has(s2, EnemyRole.Welder));
            Assert.IsTrue(Has(s3, EnemyRole.Light) && Has(s3, EnemyRole.Heavy) && Has(s3, EnemyRole.Civilian));
            Assert.IsFalse(Has(s3, EnemyRole.Shield) || Has(s3, EnemyRole.Swarm) || Has(s3, EnemyRole.Welder));
        }

        [Test]
        public void Sector1RoomsWithoutCivilianAreIdenticalToTheOldPlan()
        {
            var mix = Sector(1).mix;
            Assert.IsTrue(mix.active);
            int civilRooms = 0, plainRooms = 0;
            for (int seed = 0; seed < 60; seed++)
                for (int room = 1; room <= 10; room++)
                    foreach (var r in Rooms)
                    {
                        var old = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, room, Rules, room >= 3);
                        var now = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, room, Rules, room >= 3, mix);
                        bool civ = now.Any(w => w.civilians > 0);
                        if (!civ)
                        {
                            plainRooms++;
                            Assert.AreEqual(old.Count, now.Count);
                            for (int k = 0; k < old.Count; k++) Assert.AreEqual(old[k], now[k], "seed " + seed + " sala " + room);
                        }
                        else
                        {
                            civilRooms++;
                            Assert.GreaterOrEqual(room, mix.civilianMinRoom, "Civil antes das salas do fim");
                            foreach (var w in now) { Assert.LessOrEqual(w.civilians, 1); Assert.AreEqual(0, w.shields + w.swarms); }
                        }
                        for (int k = 0; k < now.Count; k++) Assert.AreEqual(old[k].Total, now[k].Total);
                    }
            Assert.Greater(civilRooms, 0);
            Assert.Greater(plainRooms, civilRooms);
        }

        [Test]
        public void Sector2WavesHaveNoChasersOrRamsAndRespectTheCaps()
        {
            var s2 = Sector(2);
            bool shield = false, swarm = false, civ = false, welder = false, shooter = false;
            for (int seed = 0; seed < 80; seed++)
                for (int room = 1; room <= 3; room++)
                    foreach (var r in Rooms)
                    {
                        var plain = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, room, Rules);
                        var waves = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, room, Rules, true, s2.mix);
                        for (int k = 0; k < waves.Count; k++)
                        {
                            var w = waves[k];
                            Assert.AreEqual(0, w.chasers); Assert.AreEqual(0, w.rams);
                            Assert.LessOrEqual(w.shields, s2.mix.shieldMaxPerWave);
                            Assert.LessOrEqual(w.swarms, s2.mix.swarmMaxPerWave);
                            Assert.LessOrEqual(w.civilians, s2.mix.civilianMaxPerWave);
                            Assert.LessOrEqual(w.welders, 1);
                            Assert.GreaterOrEqual(w.shooters + w.welders, 1, "sempre sobra alguém de longe");
                            Assert.AreEqual(plain[k].Total, w.Total, "o total não muda");
                            shield |= w.shields > 0; swarm |= w.swarms > 0; civ |= w.civilians > 0; welder |= w.welders > 0; shooter |= w.shooters > 0;
                        }
                    }
            Assert.IsTrue(shield && swarm && civ && welder && shooter);
        }

        [Test]
        public void Sector3KeepsChasersAndRamsWithManyCiviliansAndNoNewTypes()
        {
            var mix = Sector(3).mix;
            int maxCiv = 0; bool chasers = false, rams = false;
            for (int seed = 0; seed < 60; seed++)
                foreach (var r in Rooms)
                    foreach (var w in RoomWavePlanner.Plan(r[0], r[1], r[2], seed, 2, Rules, false, mix))
                    {
                        Assert.AreEqual(0, w.shields + w.swarms + w.welders);
                        Assert.LessOrEqual(w.civilians, mix.civilianMaxPerWave);
                        maxCiv = Mathf.Max(maxCiv, w.civilians);
                        chasers |= w.chasers > 0; rams |= w.rams > 0;
                    }
            Assert.GreaterOrEqual(maxCiv, 3);
            Assert.IsTrue(chasers && rams);
        }

        [Test]
        public void DeathCauseNamesAreReadable()
        {
            Assert.AreEqual("Escudeiro", DeathCauseName.Clean("Molde Escudeiro (onda 2)"));
            Assert.AreEqual("Corredor", DeathCauseName.Clean("Molde Corredor(Clone)"));
            Assert.AreEqual("Civil armado", DeathCauseName.Clean("Molde Civil armado"));
            Assert.AreEqual("Perseguidor", DeathCauseName.Clean("Perseguidor"));
            Assert.AreEqual("desconhecido", DeathCauseName.Clean(null));
            Assert.AreEqual("desconhecido", DeathCauseName.Clean("  "));
        }
    }
}
