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
    /// <summary>Etapa 4.7: Guarda pesado (regras do salto, números reais, mistura do setor 3) e lampejos de rosto.</summary>
    public class Guard47Tests
    {
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Dados/" + path + ".asset");
        static SectorDefinition Sector(int n) => Load<SectorDefinition>("Setores/Setor" + n);
        static readonly int[][] Rooms = { new[] { 3, 1, 0 }, new[] { 2, 2, 1 }, new[] { 4, 2, 0 }, new[] { 1, 1, 1 }, new[] { 2, 1, 0 }, new[] { 5, 1, 1 } };

        static readonly Vector2 From = Vector2.zero;
        static readonly List<Vector2> Door = new List<Vector2> { new Vector2(0f, 10f) };
        static bool Open(Vector2 p) => Mathf.Abs(p.x) < 10f && p.y > -10f && p.y < 12f;

        // ------------------------------------------------------------------ O salto

        [Test]
        public void JumpLanding_IsValidOnlyOnWalkableGroundInRangeAwayFromTheDoor()
        {
            bool V(Vector2 p, System.Func<Vector2, bool> walk) => GuardJump.IsValid(p, From, 4.5f, 11f, Door, 3.5f, walk, 0.5f);
            Assert.IsTrue(V(new Vector2(5f, 2f), Open));
            Assert.IsFalse(V(new Vector2(1f, 1f), Open), "perto demais para saltar");
            Assert.IsFalse(V(new Vector2(9f, 9f), Open), "longe demais");
            Assert.IsFalse(V(new Vector2(0.5f, 8f), Open), "no vão da porta");
            Assert.IsFalse(V(new Vector2(5f, 2f), p => Open(p) && Vector2.Distance(p, new Vector2(5f, 2f)) > 1f), "dentro de um obstáculo");
            Assert.IsFalse(V(new Vector2(5f, 2f), p => Open(p) && p.x < 5.3f), "colada na parede (sem folga)");
        }

        [Test]
        public void JumpLanding_NeverPicksAnInvalidPointAmongManyRandomRooms()
        {
            var rng = new System.Random(47);
            int picked = 0, refused = 0;
            for (int i = 0; i < 400; i++)
            {
                // Obstáculos redondos sorteados; a porta fica num canto qualquer.
                var obstacles = new List<(Vector2 c, float r)>();
                for (int k = 0; k < 5; k++) obstacles.Add((new Vector2((float)rng.NextDouble() * 16f - 8f, (float)rng.NextDouble() * 16f - 4f), 0.8f + (float)rng.NextDouble() * 2f));
                bool Walk(Vector2 p) => Open(p) && obstacles.All(o => Vector2.Distance(p, o.c) > o.r);
                var door = new List<Vector2> { new Vector2((float)rng.NextDouble() * 12f - 6f, (float)rng.NextDouble() * 14f - 2f) };
                var aim = new Vector2((float)rng.NextDouble() * 14f - 7f, (float)rng.NextDouble() * 14f - 2f);
                if (GuardJump.TryChoose(From, aim, 4.5f, 11f, door, 3.5f, Walk, 0.5f, out var landing))
                {
                    picked++;
                    Assert.IsTrue(GuardJump.IsValid(landing, From, 4.5f, 11f, door, 3.5f, Walk, 0.5f), "ponto inválido escolhido " + landing);
                    Assert.LessOrEqual(Vector2.Distance(landing, aim), 3.01f, "longe demais de onde o jogador está");
                    Assert.IsTrue(Walk(landing), "dentro de obstáculo ou parede");
                    Assert.GreaterOrEqual(Vector2.Distance(landing, door[0]), 3.5f, "no vão da porta");
                }
                else refused++;
            }
            Assert.Greater(picked, 100, "o salto nunca acontece");
            Assert.Greater(refused, 0, "o teste não exerceu a recusa");
        }

        [Test]
        public void JumpLanding_PrefersTheAimAndFallsBackToTheNearestValidRing()
        {
            Assert.IsTrue(GuardJump.TryChoose(From, new Vector2(5f, 2f), 4.5f, 11f, Door, 3.5f, Open, 0.5f, out var p));
            Assert.AreEqual(new Vector2(5f, 2f), p);
            // A mira cai na porta: o ponto escolhido sai de lá.
            Assert.IsTrue(GuardJump.TryChoose(From, new Vector2(0f, 9.5f), 4.5f, 11f, Door, 3.5f, Open, 0.5f, out p));
            Assert.GreaterOrEqual(Vector2.Distance(p, Door[0]), 3.5f);
            // Sem chão nenhum: não salta.
            Assert.IsFalse(GuardJump.TryChoose(From, new Vector2(5f, 2f), 4.5f, 11f, Door, 3.5f, _ => false, 0.5f, out _));
        }

        [Test]
        public void JumpArcAndLock()
        {
            Assert.AreEqual(0f, GuardJump.ArcHeight(0f, 2.4f), 1e-5f);
            Assert.AreEqual(2.4f, GuardJump.ArcHeight(0.5f, 2.4f), 1e-5f);
            Assert.AreEqual(0f, GuardJump.ArcHeight(1f, 2.4f), 1e-5f);
            Assert.IsFalse(GuardJump.IsLocked(0.2f, 0.35f));
            Assert.IsTrue(GuardJump.IsLocked(0.35f, 0.35f));
            Assert.IsTrue(GuardJump.InImpact(Vector2.zero, new Vector2(2.5f, 0f), 2.6f));
            Assert.IsFalse(GuardJump.InImpact(Vector2.zero, new Vector2(2.7f, 0f), 2.6f));
        }

        // ------------------------------------------------------------------ Números reais

        [Test]
        public void GuardNumbers_WarnBeforeDamage_LeaveTimeToLeave_AndNeverKillAtFullHealth()
        {
            var t = Load<EnemyTuning>("AjustesGuarda");
            var player = Load<PlayerTuning>("AjustesJogador");
            Assert.AreEqual(200, t.maxHealth);
            Assert.GreaterOrEqual(t.melee.timing.windup, 0.7f, "aviso do golpe de perto");
            Assert.GreaterOrEqual(t.jumpTiming.windup, 1f, "aviso do salto");
            float lockedTime = t.jumpTiming.windup * (1f - t.jumpLockFraction) + 0f;
            Assert.GreaterOrEqual(lockedTime, 0.6f, "tempo de sair com a marca já fixa");
            Assert.GreaterOrEqual(t.jumpTiming.recovery, 1.5f, "a abertura depois da queda é longa");
            Assert.Less(t.melee.damage, player.maxHealth);
            Assert.Less(t.jumpDamage, player.maxHealth);
            Assert.LessOrEqual(t.melee.damage + t.jumpDamage, 90, "dois golpes diferentes não passam de 90");
            Assert.Less(t.moveSpeed, Load<EnemyTuning>("AjustesAriete").moveSpeed, "é mais lento que o Aríete");
            Assert.Less(t.moveSpeed, Load<EnemyTuning>("AjustesEscudeiro").moveSpeed, "é mais lento que o Escudeiro");
            Assert.Greater(t.jumpMaxRange, t.jumpMinRange);
            Assert.GreaterOrEqual(t.jumpDoorClearance, 3f);
        }

        [Test]
        public void GuardType_ExistsWithItsRoleAndSoundCues()
        {
            var def = Load<EnemyDefinition>("Setores/Inimigo_Guarda");
            Assert.IsNotNull(def);
            Assert.AreEqual(EnemyRole.Guard, def.role);
            Assert.AreEqual("Guarda pesado", def.displayName);
            Assert.AreEqual("Guarda pesado", DeathCauseName.Clean("Molde Guarda pesado (onda 2)"));
            var catalog = Resources.Load<AudioCatalog>("CatalogoAudio");
            foreach (var cue in new[] { SoundCue.GuardWarning, SoundCue.GuardLand })
                Assert.IsTrue(catalog.entries.Any(e => e.cue == cue && e.clip != null), "sem som " + cue);
        }

        // ------------------------------------------------------------------ Mistura do setor 3

        [Test]
        public void Sector3Mix_HasGuardPersecutorRamAndManyCiviliansButNoShooter_AndKeepsWaveTotals()
        {
            var s3 = Sector(3);
            Assert.IsTrue(s3.enemies.Any(e => e != null && e.role == EnemyRole.Guard));
            Assert.IsTrue(s3.mix.active && s3.mix.replaceShooters);
            Assert.AreEqual(1, s3.mix.guardMaxPerWave, "máximo 1 Guarda por onda como partida");
            Assert.Greater(s3.mix.civilianMaxPerWave, Sector(2).mix.civilianMaxPerWave, "mais Civis que no setor 2");
            var rules = RoomWaveRules.Default;
            bool guard = false, ram = false, chaser = false; int maxCivilians = 0;
            for (int seed = 0; seed < 150; seed++)
            for (int index = 1; index <= 4; index++)
            foreach (var r in Rooms)
            {
                var plain = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, index, rules);
                var waves = RoomWavePlanner.Plan(r[0], r[1], r[2], seed, index, rules, false, s3.mix);
                Assert.AreEqual(plain.Count, waves.Count);
                for (int k = 0; k < waves.Count; k++)
                {
                    var w = waves[k];
                    Assert.AreEqual(plain[k].Total, w.Total, "o total da onda (pressão) não muda");
                    Assert.LessOrEqual(w.guards, 1);
                    Assert.AreEqual(0, w.shooters, "sem Atirador no setor 3");
                    Assert.AreEqual(0, w.welders + w.shields + w.swarms, "só os inimigos do setor 3");
                    Assert.LessOrEqual(w.civilians, s3.mix.civilianMaxPerWave);
                    if (w.Total >= 3 && r[0] + r[1] > 0) Assert.GreaterOrEqual(w.chasers, 1, "sobra um Perseguidor");
                    guard |= w.guards > 0; ram |= w.rams > 0; chaser |= w.chasers > 0; maxCivilians = Mathf.Max(maxCivilians, w.civilians);
                }
            }
            Assert.IsTrue(guard && ram && chaser, "Guarda, Aríete e Perseguidor aparecem");
            Assert.GreaterOrEqual(maxCivilians, 3, "muitos Civis");
        }

        [Test]
        public void Sectors1And2_AreUntouched()
        {
            foreach (int n in new[] { 1, 2 })
            {
                var s = Sector(n);
                Assert.AreEqual(0, s.mix.guardMaxPerWave);
                Assert.IsFalse(s.mix.replaceShooters);
                Assert.IsFalse(s.faceFlash.enabled, "lampejos só no setor 3");
                Assert.IsFalse(s.enemies.Any(e => e != null && e.role == EnemyRole.Guard));
            }
            // Sem Guarda no mix, o planejador é o de antes (mesmas ondas).
            var old = new WaveMix { active = true, civilianMinRoom = 7, civilianRoomChance = 0.5f, civilianMaxPerWave = 1 };
            var withFields = old; withFields.guardMaxPerWave = 0; withFields.replaceShooters = false;
            for (int seed = 0; seed < 40; seed++)
            {
                var a = RoomWavePlanner.Plan(3, 1, 1, seed, 8, RoomWaveRules.Default, false, old);
                var b = RoomWavePlanner.Plan(3, 1, 1, seed, 8, RoomWaveRules.Default, false, withFields);
                Assert.AreEqual(a.Select(w => (w.chasers, w.shooters, w.rams, w.civilians, w.guards)), b.Select(w => (w.chasers, w.shooters, w.rams, w.civilians, w.guards)));
            }
        }

        [Test]
        public void OnlySector3TurnsFaceFlashesOn()
        {
            var f = Sector(3).faceFlash;
            Assert.IsTrue(f.enabled);
            Assert.GreaterOrEqual(f.gapMin, 10f, "raros");
            Assert.LessOrEqual(f.durationMax, 0.5f, "curtos");
            Assert.LessOrEqual(f.maxPerRoom, 4);
        }

        // ------------------------------------------------------------------ Lampejos

        [Test]
        public void FaceFlashPlanner_LimitsFrequency()
        {
            var r = FaceFlashRules.Sector3;
            Assert.IsTrue(FaceFlashPlanner.CanStart(r, 20f, 10f, 0, false, false));
            Assert.IsFalse(FaceFlashPlanner.CanStart(r, 5f, 10f, 0, false, false), "antes da pausa");
            Assert.IsFalse(FaceFlashPlanner.CanStart(r, 20f, 10f, 0, true, false), "já há um em curso");
            Assert.IsFalse(FaceFlashPlanner.CanStart(r, 20f, 10f, 0, false, true), "há aviso de golpe na sala");
            Assert.IsFalse(FaceFlashPlanner.CanStart(r, 20f, 10f, r.maxPerRoom, false, false), "teto da sala");
            Assert.IsFalse(FaceFlashPlanner.CanStart(default, 20f, 10f, 0, false, false), "desligado");
            var rng = new System.Random(3);
            for (int i = 0; i < 200; i++)
            {
                Assert.That(FaceFlashPlanner.Gap(rng, r), Is.InRange(r.gapMin, r.gapMax));
                Assert.That(FaceFlashPlanner.Duration(rng, r), Is.InRange(r.durationMin, r.durationMax));
                Assert.That(FaceFlashPlanner.FirstDelay(rng, r), Is.InRange(r.firstDelayMin, r.firstDelayMax));
            }
            // Em sequência, a soma de pausas nunca fica abaixo do mínimo: 3 lampejos levam pelo menos 2 pausas.
            Assert.GreaterOrEqual(r.gapMin * 2 + r.firstDelayMin, 35f);
        }

        static (GameObject host, Renderer head) NewHost()
        {
            var host = new GameObject("Sombra");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(host.transform, false);
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Cabeca";
            head.transform.SetParent(visual.transform, false);
            return (host, head.GetComponent<Renderer>());
        }

        [Test]
        public void FaceFlash_SwapsTheHeadAndGivesItBack()
        {
            var (host, head) = NewHost();
            try
            {
                var flash = host.AddComponent<FaceFlash>();
                Assert.IsTrue(flash.Begin(head, Feedback.FaceArt.Neutral(), 0.3f));
                Assert.IsFalse(head.enabled);
                Assert.IsNotNull(host.transform.Find("Visual/RostoLampejo"));
                Assert.IsFalse(flash.Begin(head, Feedback.FaceArt.Neutral(), 0.3f), "um de cada vez");
                flash.Tick(0.2f);
                Assert.IsTrue(flash.Active);
                flash.Tick(0.2f);
                Assert.IsFalse(flash.Active);
                Assert.IsTrue(head.enabled);
                Assert.IsNull(host.transform.Find("Visual/RostoLampejo"));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void FaceFlash_RestoresTheHeadWhenCancelledMidFlash()
        {
            // Cancelado
            var (h1, head1) = NewHost();
            var f1 = h1.AddComponent<FaceFlash>();
            f1.Begin(head1, Feedback.FaceArt.Neutral(), 5f);
            f1.Cancel();
            Assert.IsTrue(head1.enabled);
            Assert.IsNull(h1.transform.Find("Visual/RostoLampejo"));
            Object.DestroyImmediate(h1);
        }
    }
}
