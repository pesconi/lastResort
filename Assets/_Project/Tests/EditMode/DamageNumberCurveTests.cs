using LastResort.Core;
using LastResort.Data;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Curvas do número de dano (4.11b): pop de entrada, subida curta que desacelera e fade final.</summary>
    public sealed class DamageNumberCurveTests
    {
        DamageNumberTuning t;
        [SetUp] public void SetUp() => t = ScriptableObject.CreateInstance<DamageNumberTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(t);

        [Test]
        public void Escala_ComecaPequena_PassaDeUm_EVoltaAUm()
        {
            float d = t.lifeNormal;
            Assert.Less(DamageNumberModel.Scale(0f, d, t.popPeakNormal, t), 0.7f, "nasce pequeno");
            float max = 0f;
            for (float x = 0f; x <= t.popTime; x += 0.002f) max = Mathf.Max(max, DamageNumberModel.Scale(x, d, t.popPeakNormal, t));
            Assert.Greater(max, 1.15f, "passa do tamanho final");
            Assert.AreEqual(1f, DamageNumberModel.Scale(t.popTime + 0.01f, d, t.popPeakNormal, t), 1e-3f, "assenta em 1");
            Assert.Less(DamageNumberModel.Scale(d, d, t.popPeakNormal, t), t.endScale + 1e-3f, "encolhe no fim");
        }

        [Test]
        public void PopDoDanoAlto_EMaiorQueODoComum()
        {
            float high = 0f, normal = 0f;
            for (float x = 0f; x <= t.popTime; x += 0.002f)
            {
                high = Mathf.Max(high, DamageNumberModel.Scale(x, t.lifeHigh, t.popPeakHigh, t));
                normal = Mathf.Max(normal, DamageNumberModel.Scale(x, t.lifeNormal, t.popPeakNormal, t));
            }
            Assert.Greater(high, normal);
        }

        [Test]
        public void Altura_SobePoucoEDesacelera_DentroDoLimite()
        {
            float d = t.lifeNormal;
            Assert.AreEqual(0f, DamageNumberModel.Travel(0f, d), 1e-4f);
            Assert.AreEqual(1f, DamageNumberModel.Travel(d, d), 1e-4f);
            float firstHalf = DamageNumberModel.Travel(d * 0.5f, d);
            Assert.Greater(firstHalf, 0.7f, "ease-out: já fez a maior parte na primeira metade");
            float prev = 0f, prevStep = float.MaxValue;
            for (int i = 1; i <= 10; i++)
            {
                float v = DamageNumberModel.Travel(d * i / 10f, d);
                Assert.GreaterOrEqual(v, prev);
                Assert.LessOrEqual(v - prev, prevStep + 1e-4f, "cada passo é menor que o anterior");
                prevStep = v - prev; prev = v;
            }
            float riseInHeads = DamageNumberModel.RiseMeters(t) / t.headSize;
            Assert.That(riseInHeads, Is.InRange(0.5f, 0.8f));
        }

        [Test]
        public void Alfa_UmAteOFade_ZeroNoFim_SemCorte()
        {
            float d = t.lifeNormal;
            Assert.AreEqual(1f, DamageNumberModel.Alpha(0f, d, t), 1e-4f);
            Assert.AreEqual(1f, DamageNumberModel.Alpha(d - t.fadeTime, d, t), 1e-4f);
            Assert.AreEqual(0f, DamageNumberModel.Alpha(d, d, t), 1e-4f);
            float prev = 1f;
            for (float x = d - t.fadeTime; x <= d; x += 0.005f)
            {
                float a = DamageNumberModel.Alpha(x, d, t);
                Assert.LessOrEqual(a, prev + 1e-4f);
                Assert.Less(prev - a, 0.2f, "sem salto");
                prev = a;
            }
        }

        [Test]
        public void Vida_DentroDaFaixa_ParaTodosOsTipos()
        {
            foreach (var kind in new[] { NumberKind.Taken, NumberKind.Dealt, NumberKind.Heal })
                foreach (var tier in new[] { NumberTier.Normal, NumberTier.High, NumberTier.Fusion })
                    Assert.That(DamageNumberModel.Style(kind, NumberLayer.Life, tier, t).duration, Is.InRange(0.45f, 0.6f));
        }

        [Test]
        public void Brilho_SoNoAltoEFusao_ECaiRapido()
        {
            var normal = DamageNumberModel.Style(NumberKind.Dealt, NumberLayer.Life, NumberTier.Normal, t);
            var fusion = DamageNumberModel.Style(NumberKind.Dealt, NumberLayer.Life, NumberTier.Fusion, t);
            Assert.IsFalse(normal.flash);
            Assert.IsTrue(fusion.flash);
            Assert.Greater(DamageNumberModel.Flash(0f, true, t), 0.5f);
            Assert.AreEqual(0f, DamageNumberModel.Flash(t.flashTime, true, t), 1e-4f);
            Assert.AreEqual(0f, DamageNumberModel.Flash(0f, false, t));
        }

        [Test]
        public void Valores_PadraoDoAsset_SaoOsDaTarefa()
        {
            var asset = Resources.Load<DamageNumberTuning>(DamageNumberTuning.ResourceName);
            Assert.IsNotNull(asset, "Dados/Resources/AjustesNumerosDano.asset precisa existir");
            Assert.That(asset.lifeNormal, Is.InRange(0.45f, 0.6f));
        }
    }
}
