using System.Collections.Generic;
using LastResort.Core;
using LastResort.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;

namespace LastResort.Tests.EditMode
{
    /// <summary>
    /// Defeitos achados na fumaça Etapa3_7f (sala "Pilha de carga"): o Soldador/Atirador recuava sem enxergar o alvo e ficava
    /// preso na fronteira da distância mínima; o Aríete investia contra a quina da pilha, onde a malha corta a linha reta.
    /// </summary>
    public class Retreat48Tests
    {
        NavMeshDataInstance instance;
        NavMeshData data;

        [SetUp]
        public void BuildPile()
        {
            // Mesma pilha da sala: 3 x 3 de base, 2 de altura, de x -1.5 a 1.5 e z 0 a 3, num piso de 24 x 24.
            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(24f, 0.1f, 24f),
                    transform = Matrix4x4.TRS(new Vector3(0f, -0.05f, 0f), Quaternion.identity, Vector3.one), area = 0 },
                new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = new Vector3(3f, 2f, 3f),
                    transform = Matrix4x4.TRS(new Vector3(0f, 1f, 1.5f), Quaternion.identity, Vector3.one), area = 1 },
            };
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.5f;
            data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Vector3.zero, new Vector3(30f, 10f, 30f)), Vector3.zero, Quaternion.identity);
            instance = NavMesh.AddNavMeshData(data);
        }

        [TearDown]
        public void RemovePile()
        {
            instance.Remove();
            if (data != null) Object.DestroyImmediate(data);
        }

        [Test]
        public void LungeAlongThePileCornerIsNotWalkable()
        {
            // Posição da falha: Aríete colado à borda da malha ao lado da pilha, jogador do outro lado da quina.
            Assert.IsFalse(NavLine.IsWalkable(new Vector3(-2f, 0f, 0.1f), new Vector3(0f, 0f, -1f)));
        }

        [Test]
        public void LungeThroughThePileIsNotWalkable() =>
            Assert.IsFalse(NavLine.IsWalkable(new Vector3(0f, 0f, -3f), new Vector3(0f, 0f, 5f)));

        [Test]
        public void LungeInTheOpenIsWalkable()
        {
            Assert.IsTrue(NavLine.IsWalkable(new Vector3(-6f, 0f, -1f), new Vector3(0f, 0f, -1f)));
            Assert.IsTrue(NavLine.IsWalkable(new Vector3(0f, 0f, -6f), new Vector3(0f, 0f, -1f)));
        }

        [Test]
        public void LungeAtATargetLeaningOnTheEdgeIsStillWalkable() =>
            Assert.IsTrue(NavLine.IsWalkable(new Vector3(-6f, 0f, -1f), new Vector3(-1.9f, 0f, 1f)));

        [Test]
        public void RetreatsOnlyWhenItSeesTheTargetCloserThanTheMinimum()
        {
            Assert.IsTrue(RetreatRules.ShouldRetreat(3.86f, 4f, true));
            Assert.IsFalse(RetreatRules.ShouldRetreat(3.86f, 4f, false), "sem linha de visão não recua: anda até enxergar");
            Assert.IsFalse(RetreatRules.ShouldRetreat(4f, 4f, true));
            Assert.IsFalse(RetreatRules.ShouldRetreat(6f, 4f, true));
        }

        [Test]
        public void WelderBehindThePileCannotSeeAndSoDoesNotRetreat()
        {
            // Posição observada na falha: Soldador (-2.28, 2.12), jogador (0, -1), a 3,86 m (< 4), com a pilha no meio.
            var pile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                pile.transform.position = new Vector3(0f, 1f, 1.5f);
                pile.transform.localScale = new Vector3(3f, 2f, 3f);
                Physics.SyncTransforms();
                Vector3 welder = new Vector3(-2.28f, 0f, 2.12f), player = new Vector3(0f, 0f, -1f);
                bool sees = !Physics.Linecast(welder + Vector3.up, player + Vector3.up, ~0, QueryTriggerInteraction.Ignore);
                float distance = Vector3.Distance(welder, player);
                Assert.IsFalse(sees, "a pilha esconde o jogador");
                Assert.Less(distance, 4f);
                Assert.IsFalse(RetreatRules.ShouldRetreat(distance, 4f, sees), "sem ver, anda até enxergar em vez de recuar");
            }
            finally { Object.DestroyImmediate(pile); }
        }

        [Test]
        public void RetreatLimiterForcesAFightAfterTooMuchBackingUp()
        {
            var limiter = new RetreatLimiter();
            float t = 0f;
            while (limiter.Allows(0.1f) && t < 10f) { limiter.Report(true, 0.1f); t += 0.1f; }
            Assert.That(t, Is.InRange(RetreatLimiter.MaxRetreat - 0.2f, RetreatLimiter.MaxRetreat + 0.2f));
            float blocked = 0f;
            while (!limiter.Allows(0.1f) && blocked < 10f) blocked += 0.1f;
            Assert.That(blocked, Is.InRange(RetreatLimiter.Cooldown - 0.3f, RetreatLimiter.Cooldown + 0.3f));
            Assert.IsTrue(limiter.Allows(0.1f), "depois da pausa pode recuar de novo");
        }

        [Test]
        public void RetreatLimiterForgetsShortRetreats()
        {
            var limiter = new RetreatLimiter();
            for (int i = 0; i < 20; i++)
            {
                limiter.Report(true, 0.5f);
                limiter.Report(false, 0.1f); // parou de recuar: zera a conta
                Assert.IsTrue(limiter.Allows(0.1f));
            }
        }
    }
}
