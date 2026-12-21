using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Enemies;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    public static partial class ArteA2a
    {
        /// <summary>
        /// Mede no ciclo inteiro, com o piloto que luta, quantos avisos de golpe, projéteis e inimigos nascem fora do quadro em três câmeras:
        /// a antiga (8, parada), a nova parada (6,5) e a nova como está no jogo (6,5 que desliza). As três são calculadas sobre a mesma
        /// partida, sempre em 16:9. <c>-executeMethod LastResort.EditorTools.ArteA2a.MedirQuadro</c> (sem <c>-quit</c>).
        /// </summary>
        public static void MedirQuadro()
        {
            var probe = new FrameProbe();
            Etapa4_10.Run("ArteA2a", fight: true, timeout: 3000f, eachFrame: probe.Tick, atEnd: probe.Report);
        }

        sealed class FrameProbe
        {
            const float Aspect = 16f / 9f;
            static readonly string[] Cameras = { "8 parada", "6,5 parada", "6,5 desliza", "no jogo" };

            /// <summary>Acrescentado ao começo de cada linha (a fase do chefão, por exemplo).</summary>
            public string label = "";

            sealed class Tally
            {
                public int total;
                public readonly int[] outside = new int[4], far = new int[4];
                public readonly float[] worst = new float[4];
            }

            readonly SortedDictionary<string, Tally> tallies = new SortedDictionary<string, Tally>();
            readonly Dictionary<EnemyBrain, bool> known = new Dictionary<EnemyBrain, bool>();
            RoomCamera camera;
            PlayerController player;
            bool listening;

            public void Tick()
            {
                if (!listening)
                {
                    ProjectilePool.Fired += (at, team, source) => { if (team == Team.Enemy) Count("projetil  " + source, at); };
                    listening = true;
                }
                if (camera == null)
                {
                    camera = Object.FindAnyObjectByType<RoomCamera>();
                    player = Object.FindAnyObjectByType<PlayerController>();
                    known.Clear();
                }
                if (camera == null || player == null) return;
                foreach (var enemy in Object.FindObjectsByType<EnemyBrain>())
                {
                    if (!known.TryGetValue(enemy, out bool warning)) Count("nasce     " + enemy.name, enemy.transform.position);
                    if (enemy.IsWindingUp && !warning) Count("aviso     " + enemy.name, enemy.transform.position + Vector3.up);
                    known[enemy] = enemy.IsWindingUp;
                }
            }

            void Count(string what, Vector3 at)
            {
                if (camera == null || player == null) return;
                string key = "setor " + RunState.Sector + "  " + label + what;
                if (!tallies.TryGetValue(key, out var tally)) tallies[key] = tally = new Tally();
                tally.total++;
                Vector2 point = camera.ToScreenPlane(at), self = camera.ToScreenPlane(player.transform.position);
                var follow = CameraFraming.Offset(self, CameraSize, Aspect, RoomFrame);
                Add(0, CameraFraming.Outside(point, Vector2.zero, OldCameraSize, Aspect));
                Add(1, CameraFraming.Outside(point, Vector2.zero, CameraSize, Aspect));
                Add(2, CameraFraming.Outside(point, follow, CameraSize, Aspect));
                Add(3, CameraFraming.Outside(point, camera.Offset, CameraSize, Aspect)); // com o atraso da câmera
                void Add(int i, float outside)
                {
                    if (outside > 0f) tally.outside[i]++;
                    if (outside > 1f) tally.far[i]++;
                    tally.worst[i] = Mathf.Max(tally.worst[i], outside);
                }
            }

            public void Report()
            {
                foreach (var (key, t) in tallies)
                    Debug.Log("[ArteA2a] quadro | " + key + " | total " + t.total + " | " + string.Join(" | ", Cameras.Select((name, i) =>
                        name + ": fora " + t.outside[i] + ", mais de 1 m " + t.far[i] + ", pior " + t.worst[i].ToString("F1", CultureInfo.InvariantCulture) + " m")));
            }
        }
    }
}
