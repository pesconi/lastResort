using System.Collections.Generic;
using System.Linq;
using LastResort.Combat;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Room;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>Mede o cano pego correndo, em quadros e metros: quando entra no alcance, quando o corpo começa o gesto e quando o cano chega à mão.</summary>
    public static partial class ProvaArma
    {
        public static void MedirPegar() => ArteA1.RunScript("ProvaArmaMedir", 120f, MeasureScript);

        struct PickFrame
        {
            public Vector3 player, hand, chest, pipe;
            public float distance;
            public bool held, shown;
        }

        /// <summary>O que se viu ao passar por cima do cano. Quadros contados a partir do primeiro dentro do alcance.</summary>
        struct PickMeasure
        {
            public int enter, gesture, inHand, lowest;
            public float walkedToGesture, walkedToHand, walkedToLowest, biggestJump, speed;

            public override string ToString() => $"gesto {gesture - enter} quadros depois ({walkedToGesture:F2} m), cano na mão {inHand - enter} quadros depois ({walkedToHand:F2} m), " +
                $"mão mais baixa {lowest - enter} quadros depois ({walkedToLowest:F2} m), maior salto do cano num quadro {biggestJump:F2} m, {speed:F1} m/s";
        }

        static FloorWeapon Flying(Ring ring) => ring.player.GetComponent<WeaponPickup>().Flying;


        static IEnumerable<float> PickRun(Ring ring, WeaponDropData drop, List<PickFrame> frames, Vector2 stick)
        {
            Vector3 view = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, view);
            Vector3 way = (view * stick.y + right * stick.x).normalized;
            ring.player.SetWeapon(Kit.weapon);
            ClearFloor();
            ring.Reset();
            PlacePlayer(ring.player, ring.home - way * 2.6f);
            ring.Aim(way);
            foreach (float w in Frames(40)) yield return w;
            Vector3 at = ring.home;
            at.y = 0f;
            var item = drop != null ? FloorWeapon.Place(drop, at, 30f) : null;
            ring.Aim(way, stick);
            var bone = PipeSkin(ring);
            var hand = ring.bridge.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            var chest = ring.bridge.Animator.GetBoneTransform(HumanBodyBones.Chest);
            for (int f = 0; f < 70; f++)
            {
                yield return 0f;
                var t = ring.player.transform;
                Vector3 flat = t.position - at;
                flat.y = 0f;
                bool shown = PipeShown(ring);
                frames.Add(new PickFrame
                {
                    player = t.position, distance = flat.magnitude, held = ring.player.HeldPiece == "Cano", shown = shown,
                    hand = t.InverseTransformPoint(hand.position), chest = t.InverseTransformPoint(chest.position), pipe = shown ? WeaponCarrier.Center(bone) : Flying(ring) != null ? Flying(ring).Body.position : at,
                });
            }
        }

        static PickMeasure Read(List<PickFrame> run, List<PickFrame> empty, float radius, System.Func<PickFrame, bool> arrived)
        {
            var m = new PickMeasure { enter = run.FindIndex(f => f.distance <= radius) };
            float Walked(int to) => to < 0 ? -1f : Vector3.Distance(run[m.enter].player, run[to].player);
            m.gesture = Enumerable.Range(0, run.Count).Skip(m.enter).Where(i => Vector3.Distance(run[i].hand, empty[i].hand) > 0.05f || Vector3.Distance(run[i].chest, empty[i].chest) > 0.03f).DefaultIfEmpty(-1).First();
            m.inHand = run.FindIndex(m.enter, f => arrived(f));
            m.lowest = Enumerable.Range(m.enter, 30).OrderBy(i => run[i].hand.y).First();
            m.walkedToGesture = Walked(m.gesture);
            m.walkedToHand = Walked(m.inHand);
            m.walkedToLowest = Walked(m.lowest);
            m.biggestJump = Enumerable.Range(m.enter, 20).Max(i => Vector3.Distance(run[i].pipe, run[i - 1].pipe));
            m.speed = Vector3.Distance(run[m.enter].player, run[m.enter - 1].player) / Dt;
            return m;
        }

        static IEnumerator<float> MeasureScript(List<string> errors)
        {
            ArteA1.NextRoom();
            yield return 1f;
            Time.captureDeltaTime = Dt;
            var ring = new Ring();
            var drop = Kit.DropOf(EnemyRole.Civilian);
            foreach (var (name, stick) in new[] { ("reto", Vector2.up), ("diagonal", new Vector2(0.7f, 0.7f)) })
            {
                List<PickFrame> empty = new List<PickFrame>(), run = new List<PickFrame>();
                foreach (float w in PickRun(ring, null, empty, stick)) yield return w;
                foreach (float w in PickRun(ring, drop, run, stick)) yield return w;
                var m = Read(run, empty, drop.takeRadius, f => f.shown);
                Debug.Log($"[ProvaArma] medida {name}: {m}");
                Debug.Log("[ProvaArma] quadros " + name + ": " + string.Join(" | ", Enumerable.Range(m.enter - 1, 16).Select(i => $"{i - m.enter}: d{run[i].distance:F2} mão {run[i].hand.y:F2} ({Vector3.Distance(run[i].hand, empty[i].hand):F2}) {(run[i].shown ? "M" : "-")}")));
            }
            Time.captureDeltaTime = 0f;
        }
    }
}
