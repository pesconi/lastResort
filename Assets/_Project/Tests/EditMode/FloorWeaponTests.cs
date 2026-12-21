using System.Linq;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Style;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>O cano que se pega e quebra e a arma travada que recusa: regras puras, números e o que o modelo precisa ter.</summary>
    public class FloorWeaponTests
    {
        ArtProofKit kit;
        WeaponData pipe, fists;
        AnimatorController controller;

        [SetUp]
        public void Load()
        {
            kit = Resources.Load<ArtProofKit>("ProvaArte");
            pipe = kit.DropOf(EnemyRole.Civilian).weapon;
            fists = kit.weapon;
            controller = (AnimatorController)kit.player.GetComponent<Animator>().runtimeAnimatorController;
        }

        [Test]
        public void WearCountsDownAndBreaksOnce()
        {
            var wear = WeaponWear.Of(4);
            Assert.AreEqual((4, 4, true, false), (wear.Left, wear.Total, wear.Breakable, wear.Broken));
            Assert.IsFalse(wear.Hit() || wear.Hit() || wear.Hit());
            Assert.IsTrue(wear.Hit(), "o quarto quebra");
            Assert.IsTrue(wear.Broken);
            Assert.IsFalse(wear.Hit(), "quebra uma vez só");
            Assert.AreEqual(2, WeaponWear.Of(4, 2).Left, "vinda de outra sala");
            Assert.AreEqual(4, WeaponWear.Of(4, 9).Left);
            var never = WeaponWear.Of(0);
            Assert.IsFalse(never.Hit() || never.Breakable || never.Broken);
        }

        static FloorWeaponAct Decide(bool free = true, bool busy = false, bool locked = false, bool refused = false, float distance = 0.5f, bool ahead = true, float since = 99f)
            => FloorWeaponRules.Decide(free, busy, locked, refused, distance, ahead, 0.95f, 1.35f, since, 8f);

        [Test]
        public void SimpleWeaponsAreTakenOnlyWithFreeHandsAndNoFight()
        {
            Assert.AreEqual(FloorWeaponAct.Take, Decide());
            Assert.AreEqual(FloorWeaponAct.Take, Decide(ahead: false), "de costas também pega");
            Assert.AreEqual(FloorWeaponAct.None, Decide(free: false));
            Assert.AreEqual(FloorWeaponAct.None, Decide(busy: true), "com um cano na mão o outro espera");
            Assert.AreEqual(FloorWeaponAct.None, Decide(distance: 1f));
        }

        [Test]
        public void LockedWeaponsRefuseOnceAheadAndSpaced()
        {
            Assert.AreEqual(FloorWeaponAct.Refuse, Decide(locked: true, distance: 1.3f));
            Assert.AreEqual(FloorWeaponAct.None, Decide(locked: true, refused: true));
            Assert.AreEqual(FloorWeaponAct.None, Decide(locked: true, since: 7.9f));
            Assert.AreEqual(FloorWeaponAct.None, Decide(locked: true, free: false));
            Assert.AreEqual(FloorWeaponAct.None, Decide(locked: true, busy: true));
            Assert.AreEqual(FloorWeaponAct.None, Decide(locked: true, distance: 1.3f, ahead: false), "a mão não se estende para trás");
            Assert.AreEqual(FloorWeaponAct.Refuse, Decide(locked: true, distance: 0.3f, ahead: false));
            Assert.AreEqual(FloorWeaponAct.None, Decide(locked: true, distance: 1.4f));
        }

        [Test]
        public void ThePipeHitsHarderAndFartherThanTheFists()
        {
            Assert.AreEqual(("Cano", WeaponIcon.Pipe, 4, 2), (pipe.displayName, pipe.icon, pipe.hitsToBreak, pipe.strikes.Length));
            Assert.AreEqual(0, fists.hitsToBreak, "os punhos não quebram");
            float Far(WeaponStrike s) => s.attack.reach + s.attack.radius + s.attack.lungeDistance;
            // O que o modelo alcança no clipe mais o avanço (medido no Blender): 1,82 e 1,96 m.
            Assert.AreEqual(1.82f, Far(pipe.strikes[0]), 0.02f);
            Assert.AreEqual(1.96f, Far(pipe.strikes[1]), 0.02f);
            Assert.Greater(pipe.strikes.Min(s => s.attack.damage), fists.strikes.Max(s => s.attack.damage));
            Assert.Greater(pipe.strikes.Min(Far), fists.strikes.Max(Far));
        }

        [Test]
        public void OnlyWeaponsWithoutTheLockCanBeTaken()
        {
            Assert.IsFalse(kit.DropOf(EnemyRole.Civilian).Locked);
            var rifle = kit.DropOf(EnemyRole.Ranged);
            Assert.IsTrue(rifle.Locked);
            Assert.AreEqual("MATERIAL GENÉTICO DESCONHECIDO", rifle.refusalText);
            Assert.IsNull(kit.DropOf(EnemyRole.Heavy));
            foreach (var drop in kit.drops)
            {
                var size = drop.weapon.model.GetComponent<MeshFilter>().sharedMesh.bounds.size;
                Assert.That(size.z, Is.InRange(0.4f, 1.6f), drop.weapon.name + " em metros");
                Assert.Less(size.y, size.z * 0.6f, drop.weapon.name + " deitada");
                var owner = drop.role == EnemyRole.Civilian ? kit.civilian : kit.cast.Single(c => c.role == drop.role).model;
                foreach (string piece in drop.weapon.heldPieces) Assert.IsTrue(owner.GetComponentsInChildren<Renderer>(true).Any(r => r.name == piece), piece);
            }
        }

        [Test]
        public void TheModelHasEveryMoveWithThePipe()
        {
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToDictionary(s => s.name);
            foreach (string name in new[] { "parado", "correr", "dano", "esquiva" })
            {
                Assert.IsTrue(states.ContainsKey(name + pipe.clipSuffix), name + pipe.clipSuffix);
                Assert.AreEqual(states[name].timeParameterActive, states[name + pipe.clipSuffix].timeParameterActive, name);
                Assert.AreEqual(states[name].timeParameter, states[name + pipe.clipSuffix].timeParameter, name);
            }
            Assert.AreEqual(4, ((BlendTree)states["correr_cano"].motion).children.Length);
            Assert.AreEqual(4, ((BlendTree)states["correr"].motion).children.Length);
            Assert.IsTrue(states.ContainsKey(pipe.pickClip));
            foreach (var s in pipe.strikes) Assert.AreEqual(CharacterAnimator.StrikeParameter(s.clip), states[s.clip].timeParameter);
            Assert.IsTrue(kit.player.GetComponentsInChildren<Renderer>(true).Any(r => r.name == pipe.heldPiece));
        }

        [Test]
        public void TheRefusalMovesOnlyTheRightArm()
        {
            var arm = controller.layers.Single(l => l.name == CharacterAnimator.ArmLayer);
            Assert.AreEqual(0f, arm.defaultWeight);
            Assert.IsTrue(arm.stateMachine.states.Any(s => s.state.name == "recusa" && s.state.motion != null));
            for (var part = AvatarMaskBodyPart.Root; part < AvatarMaskBodyPart.LastBodyPart; part++)
                Assert.AreEqual(part == AvatarMaskBodyPart.RightArm || part == AvatarMaskBodyPart.RightFingers, arm.avatarMask.GetHumanoidBodyPartActive(part), part.ToString());
        }
    }
}
