using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LastResort.Style
{
    /// <summary>
    /// Fumaça que nasce na pele de um modelo com esqueleto (Arte A2a). Em vez de pedir à Unity a forma "malha com esqueleto", que recalcula
    /// a malha inteira na CPU em cada quadro em que nasce uma partícula (o pico de quadro da A1), sorteia entre pontos da pele escolhidos
    /// na montagem, cada um preso ao osso que mais pesa nele. Serve a qualquer modelo no esqueleto comum.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class SkinSmoke : MonoBehaviour
    {
        /// <summary>Um ponto da pele, no espaço do osso.</summary>
        [Serializable]
        public struct Point
        {
            public int bone;
            public Vector3 position, normal;
        }

        const float MinSpeed = 0.02f, MaxSpeed = 0.12f;

        [SerializeField] private Transform[] bones = new Transform[0];
        [SerializeField] private Point[] points = new Point[0];

        ParticleSystem particles;
        float owed;

        /// <summary>Partículas por segundo.</summary>
        public float Rate { get; set; }
        public int PointCount => points.Length;

        void Awake() => particles = GetComponent<ParticleSystem>();

        /// <summary>Escolhe <paramref name="count"/> pontos, espalhados pela área da malha. Precisa da malha legível (só na montagem).</summary>
        public void Sample(SkinnedMeshRenderer skin, int count, int seed)
        {
            var mesh = skin.sharedMesh;
            Vector3[] vertices = mesh.vertices, normals = mesh.normals;
            var weights = mesh.boneWeights;
            var binds = mesh.bindposes;
            int[] triangles = mesh.triangles;
            var total = new float[triangles.Length / 3];
            float area = 0f;
            for (int t = 0; t < total.Length; t++)
            {
                Vector3 a = vertices[triangles[t * 3]], b = vertices[triangles[t * 3 + 1]], c = vertices[triangles[t * 3 + 2]];
                total[t] = area += Vector3.Cross(b - a, c - a).magnitude;
            }
            var random = new System.Random(seed);
            var chosen = new List<Point>(count);
            for (int i = 0; i < count; i++)
            {
                int t = Array.BinarySearch(total, (float)((i + random.NextDouble()) / count * area));
                if (t < 0) t = Mathf.Min(~t, total.Length - 1);
                int v = triangles[t * 3 + random.Next(3)];
                int bone = weights[v].boneIndex0; // o de maior peso vem primeiro
                chosen.Add(new Point { bone = bone, position = binds[bone].MultiplyPoint3x4(vertices[v]), normal = binds[bone].MultiplyVector(normals[v]).normalized });
            }
            bones = skin.bones;
            points = chosen.ToArray();
        }

        /// <summary>Onde o ponto está agora, no mundo.</summary>
        public Vector3 WorldPoint(int index) => bones[points[index].bone].TransformPoint(points[index].position);

        void LateUpdate()
        {
            if (Rate <= 0f || points.Length == 0) { owed = 0f; return; }
            owed = Mathf.Min(owed + Rate * Time.deltaTime, 8f); // depois de um engasgo não solta tudo de uma vez
            while (owed >= 1f)
            {
                owed -= 1f;
                int i = Random.Range(0, points.Length);
                particles.Emit(new ParticleSystem.EmitParams
                {
                    position = WorldPoint(i),
                    velocity = bones[points[i].bone].TransformDirection(points[i].normal) * Random.Range(MinSpeed, MaxSpeed),
                }, 1);
            }
        }
    }
}
