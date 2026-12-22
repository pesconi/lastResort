using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Style;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Arte A1: a ponte entre o combate e a animação, e as peças da prova.</summary>
    public sealed class CharacterMotionTests
    {
        static CharacterSnapshot Strike(AttackPhase phase, float progress) => new CharacterSnapshot { phase = phase, phaseProgress = progress };

        [Test]
        public void DeathBeatsEverything()
        {
            var s = new CharacterSnapshot { dead = true, staggered = true, dodging = true, hesitating = true, phase = AttackPhase.Active, speed = 5f };
            Assert.AreEqual(CharacterAct.Dead, CharacterMotion.Choose(s));
        }

        [Test]
        public void HitCutsTheStrikeAndDodgeCutsTheRest()
        {
            var s = Strike(AttackPhase.Windup, 0.5f);
            s.staggered = true;
            Assert.AreEqual(CharacterAct.Hurt, CharacterMotion.Choose(s));
            s.staggered = false;
            s.dodging = true;
            Assert.AreEqual(CharacterAct.Dodge, CharacterMotion.Choose(s));
        }

        [TestCase(AttackPhase.Windup)]
        [TestCase(AttackPhase.Active)]
        [TestCase(AttackPhase.Recovery)]
        public void EveryAttackPhaseShowsTheStrikeEvenWhileLunging(AttackPhase phase)
        {
            var s = Strike(phase, 0.3f);
            s.speed = 7f;
            Assert.AreEqual(CharacterAct.Strike, CharacterMotion.Choose(s));
        }

        [Test]
        public void WalkingAwayWhileHesitatingWalks()
        {
            Assert.AreEqual(CharacterAct.Hesitate, CharacterMotion.Choose(new CharacterSnapshot { hesitating = true }));
            Assert.AreEqual(CharacterAct.Move, CharacterMotion.Choose(new CharacterSnapshot { hesitating = true, speed = 3.5f }));
            Assert.AreEqual(CharacterAct.Idle, CharacterMotion.Choose(new CharacterSnapshot { speed = 0.1f }));
        }

        [Test]
        public void CombatOwnsTheClipTime()
        {
            var s = Strike(AttackPhase.Active, 0f);
            Assert.AreEqual(StrikeClipTime.ActiveStart, CharacterMotion.ClipTime(CharacterAct.Strike, s), 1e-5f);
            s.staggerProgress = 0.4f;
            s.dodgeProgress = 1.7f;
            Assert.AreEqual(0.4f, CharacterMotion.ClipTime(CharacterAct.Hurt, s), 1e-5f);
            Assert.AreEqual(1f, CharacterMotion.ClipTime(CharacterAct.Dodge, s), 1e-5f);
        }

        [Test]
        public void ResponseToCommandsBlendsInUnderATenthOfASecond()
        {
            foreach (var act in new[] { CharacterAct.Strike, CharacterAct.Dodge, CharacterAct.Hurt })
                Assert.LessOrEqual(CharacterMotion.FadeSeconds(act), 0.06f, act.ToString());
        }

        [Test]
        public void DodgeProgressFollowsTheDodge()
        {
            var dodge = new DodgeState();
            Assert.AreEqual(1f, dodge.Progress);
            dodge.TryStart(0.25f, 0.2f, 0.6f);
            Assert.AreEqual(0f, dodge.Progress);
            dodge.Tick(0.125f);
            Assert.AreEqual(0.5f, dodge.Progress, 1e-4f);
            dodge.Tick(0.2f);
            Assert.AreEqual(1f, dodge.Progress);
        }

        [Test]
        public void ArtShortcutIsParsedAndStartsInSectorOne()
        {
            Assert.IsTrue(TestStart.Parse(new[] { "x.exe", "-lr-teste", "arte" }, out var mode));
            Assert.AreEqual(TestStartMode.Art, mode);
        }

        [Test]
        public void ModelsOnlyDrawAndHaveEveryState()
        {
            var kit = Resources.Load<ArtProofKit>("ProvaArte");
            Assert.IsNotNull(kit);
            foreach (var model in kit.cast.Select(c => c.model).Concat(new[] { kit.civilian, kit.player }))
            {
                Assert.IsNotNull(model);
                Assert.IsEmpty(model.GetComponentsInChildren<Collider>(true), model.name + " não pode ter colisor");
                Assert.IsEmpty(model.GetComponentsInChildren<Rigidbody>(true), model.name);
                Assert.IsNotNull(model.GetComponent<PersonLook>());
                var bridge = model.GetComponent<CharacterAnimator>();
                Assert.IsFalse(bridge.Animator.applyRootMotion, "quem move o corpo é o jogo");
                Assert.IsTrue(bridge.Animator.avatar.isHuman);
                Assert.IsTrue(bridge.Animator.runtimeAnimatorController.animationClips.Length >= 6);
            }
        }

        [Test]
        public void TheCastCoversTheOtherSevenKindsOnce()
        {
            var kit = Resources.Load<ArtProofKit>("ProvaArte");
            CollectionAssert.AreEquivalent(new[] { EnemyRole.Light, EnemyRole.Ranged, EnemyRole.Heavy, EnemyRole.Welder, EnemyRole.Swarm, EnemyRole.Shield, EnemyRole.Guard }, kit.cast.Select(c => c.role));
            foreach (var entry in kit.cast)
            {
                Assert.IsTrue(entry.model.GetComponent<PersonLook>().HasShadow, entry.model.name);
                // Aviso em contorno no corpo e em cada peça; olhos só no corpo.
                foreach (var renderer in entry.model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    Assert.Greater(renderer.sharedMaterial.GetFloat("_Contorno"), 0f, entry.model.name + "/" + renderer.name);
                    Assert.IsNotNull(renderer.sharedMaterial.GetTexture("_BaseMap"), entry.model.name + "/" + renderer.name);
                }
                Assert.IsTrue(entry.model.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.sharedMaterial.GetFloat("_RaioOlho") > 0f), entry.model.name);
            }
        }

        [Test]
        public void WarningIsAnOutlineAndTheDoubleHasNoShadow()
        {
            var kit = Resources.Load<ArtProofKit>("ProvaArte");
            Assert.IsTrue(kit.civilian.GetComponent<PersonLook>().HasShadow);
            Assert.IsFalse(kit.player.GetComponent<PersonLook>().HasShadow, "o protagonista nunca vira sombra");
            foreach (var renderer in kit.civilian.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // O aviso do golpe é um passe à parte, por fora do corpo: não pinta o rosto nem o preto.
                Assert.GreaterOrEqual(renderer.sharedMaterial.FindPass("Aviso"), 0, renderer.name);
                Assert.Greater(renderer.sharedMaterial.GetFloat("_Contorno"), 0f, renderer.name);
            }
        }
    }
}
