using System.IO;
using LastResort.Core;
using LastResort.Data;
using LastResort.Feedback;
using LastResort.Room;
using NUnit.Framework;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>Efeitos sonoros (fatia 3.6c): contas de volume e altura, opcoes.json tolerante e resolução de clipes.</summary>
    public sealed class AudioTests
    {
        string folder, previousOverride;
        AudioCatalog previousCatalog;
        bool previousSilent;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "LastResortTests_" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            previousOverride = Persistence.FolderOverride;
            previousCatalog = AudioService.Catalog;
            previousSilent = AudioService.Silent;
            Persistence.FolderOverride = folder;
            AudioService.Silent = true;
            AudioService.ReloadOptions();
            AudioService.ResetCounts();
        }

        [TearDown]
        public void TearDown()
        {
            AudioService.Catalog = previousCatalog;
            AudioService.Silent = previousSilent;
            Persistence.FolderOverride = previousOverride;
            AudioService.ReloadOptions();
            AudioService.ResetCounts();
            try { Directory.Delete(folder, true); } catch (System.Exception) { }
        }

        [Test]
        public void ClampVolume_LimitaENaoQuebraComNaN()
        {
            Assert.AreEqual(0f, AudioMath.ClampVolume(-3f));
            Assert.AreEqual(1f, AudioMath.ClampVolume(7f));
            Assert.AreEqual(0.4f, AudioMath.ClampVolume(0.4f), 1e-6f);
            Assert.AreEqual(AudioMath.DefaultMaster, AudioMath.ClampVolume(float.NaN));
            Assert.AreEqual(AudioMath.DefaultMaster, AudioMath.ClampVolume(float.PositiveInfinity));
            Assert.AreEqual(0.7f, AudioMath.DefaultMaster, 1e-6f);
        }

        [Test]
        public void IsMutedRun_TesteAutomaticoRodaSemSom()
        {
            var none = new[] { "LastResort.exe" };
            var pilot = new[] { "LastResort.exe", "-lr-autoplay" };
            Assert.IsFalse(AudioMath.IsMutedRun(false, none), "quem joga ouve o jogo");
            Assert.IsFalse(AudioMath.IsMutedRun(false, null));
            Assert.IsTrue(AudioMath.IsMutedRun(true, none), "batch");
            Assert.IsTrue(AudioMath.IsMutedRun(false, pilot), "piloto automático");
            Assert.IsTrue(AudioMath.IsMutedRun(false, new[] { "LastResort.exe", "-lr-teste", "cenario", AudioMath.SceneryRunArg, "C:/fotos" }), "conferência da sala nova");
            Assert.IsTrue(AudioMath.IsMutedRun(false, new[] { "LastResort.exe", "-lr-teste", "final", AudioMath.FinalRunArg, "C:/fotos" }), "conferência do final");
            Assert.IsTrue(AudioMath.IsMutedRun(false, new[] { "LastResort.exe", "-lr-teste", "arte", "-lr-arte-fotos", "pasta" }), "conferência de arte");
            Assert.IsFalse(AudioMath.IsMutedRun(false, new[] { "LastResort.exe", "-lr-teste", "arte" }), "o dono jogando a prova ouve o jogo");
            Assert.IsFalse(AudioMath.IsMutedRun(true, new[] { "Unity.exe", "-lr-som" }), "teste de áudio pede som");
            Assert.IsFalse(AudioMath.IsMutedRun(false, new[] { "LastResort.exe", "-lr-autoplay", "-lr-som" }));
        }

        [Test]
        public void Gain_EOProdutoDosDoisVolumes()
        {
            Assert.AreEqual(0.35f, AudioMath.Gain(0.7f, 0.5f), 1e-6f);
            Assert.AreEqual(0f, AudioMath.Gain(0f, 1f));
            Assert.AreEqual(1f, AudioMath.Gain(5f, 5f));
        }

        [Test]
        public void Pitch_FicaDentroDaFaixaPedida()
        {
            Assert.AreEqual(1f, AudioMath.Pitch(0f, 0.9f), 1e-6f);
            Assert.AreEqual(0.9f, AudioMath.Pitch(0.1f, 0f), 1e-6f);
            Assert.AreEqual(1.1f, AudioMath.Pitch(0.1f, 1f), 1e-6f);
            for (int i = 0; i <= 20; i++)
            {
                float p = AudioMath.Pitch(0.15f, i / 20f);
                Assert.GreaterOrEqual(p, 0.85f - 1e-5f);
                Assert.LessOrEqual(p, 1.15f + 1e-5f);
            }
            Assert.LessOrEqual(AudioMath.Pitch(9f, 1f), 1.5f + 1e-5f); // variação absurda é limitada
        }

        [Test]
        public void OptionsStore_IdaEVolta()
        {
            string path = Path.Combine(folder, OptionsStore.FileName);
            Assert.IsTrue(OptionsStore.SaveVolume(path, 0.3f));
            Assert.AreEqual(0.3f, OptionsStore.LoadVolume(path, out var status), 1e-6f);
            Assert.AreEqual(LoadStatus.Loaded, status);
        }

        [Test]
        public void OptionsStore_SemArquivo_DaPadrao()
        {
            Assert.AreEqual(AudioMath.DefaultMaster, OptionsStore.LoadVolume(Path.Combine(folder, "nada.json"), out var status), 1e-6f);
            Assert.AreEqual(LoadStatus.Missing, status);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("{")]
        [TestCase("lixo qualquer")]
        [TestCase("[1,2,3]")]
        [TestCase("{\"version\":999,\"masterVolume\":0.1}")]
        public void OptionsStore_Corrompido_DaPadraoENaoLanca(string content)
        {
            string path = Path.Combine(folder, OptionsStore.FileName);
            File.WriteAllText(path, content);
            float v = 0f;
            Assert.DoesNotThrow(() => v = OptionsStore.LoadVolume(path, out _));
            Assert.AreEqual(AudioMath.DefaultMaster, v, 1e-6f);
        }

        [Test]
        public void OptionsStore_VolumeForaDaFaixa_ELimitado()
        {
            string path = Path.Combine(folder, OptionsStore.FileName);
            File.WriteAllText(path, "{\"version\":1,\"masterVolume\":9}");
            Assert.AreEqual(1f, OptionsStore.LoadVolume(path, out _), 1e-6f);
        }

        [Test]
        public void SetMaster_GravaELeDeNovo()
        {
            Assert.AreEqual(AudioMath.DefaultMaster, AudioService.Master, 1e-6f);
            Assert.IsTrue(AudioService.SetMaster(0.2f));
            Assert.AreEqual(0.2f, AudioService.Master, 1e-6f);
            Assert.IsTrue(File.Exists(AudioService.OptionsPath));
            AudioService.SetMaster(0.9f);
            Assert.AreEqual(LoadStatus.Loaded, AudioService.ReloadOptions());
            Assert.AreEqual(0.9f, AudioService.Master, 1e-6f);
            AudioService.SetMaster(3f);
            Assert.AreEqual(1f, AudioService.Master, 1e-6f);
        }

        [Test]
        public void Resolve_UsaOClipeOVolumeEAAltura()
        {
            var catalog = ScriptableObject.CreateInstance<AudioCatalog>();
            var clip = AudioClip.Create("teste", 100, 1, 44100, false);
            catalog.entries = new[]
            {
                new AudioCatalog.Entry { cue = SoundCue.EnemyHit, clip = clip, volume = 0.5f, pitchVariation = 0.1f },
                new AudioCatalog.Entry { cue = SoundCue.MenuMove, clip = null, volume = 1f },
            };
            AudioService.Catalog = catalog;
            AudioService.SetMaster(0.8f);

            Assert.IsTrue(AudioService.Resolve(SoundCue.EnemyHit, 1f, out var c, out var gain, out var pitch));
            Assert.AreSame(clip, c);
            Assert.AreEqual(0.4f, gain, 1e-5f);
            Assert.AreEqual(1.1f, pitch, 1e-5f);
            Assert.IsFalse(AudioService.Resolve(SoundCue.MenuMove, 0.5f, out _, out _, out _), "entrada sem clipe");
            Assert.IsFalse(AudioService.Resolve(SoundCue.BossDeath, 0.5f, out _, out _, out _), "cue fora do catálogo");
            Assert.IsFalse(AudioService.Resolve(SoundCue.None, 0.5f, out _, out _, out _));

            AudioService.SetMaster(0f);
            AudioService.Resolve(SoundCue.EnemyHit, 0.5f, out _, out gain, out _);
            Assert.AreEqual(0f, gain);

            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(clip);
        }

        [Test]
        public void Play_ContaENotifica_SemTocar()
        {
            AudioService.Catalog = null;
            var heard = new System.Collections.Generic.List<SoundCue>();
            System.Action<SoundCue> listener = heard.Add;
            AudioService.CuePlayed += listener;
            try
            {
                AudioService.Play(SoundCue.PlayerSwing);
                AudioService.Play(SoundCue.PlayerSwing);
                AudioService.Play(SoundCue.None);
            }
            finally { AudioService.CuePlayed -= listener; }
            Assert.AreEqual(2, AudioService.Count(SoundCue.PlayerSwing));
            Assert.AreEqual(0, AudioService.Count(SoundCue.EnemyHit));
            Assert.AreEqual(2, heard.Count);
            AudioService.ResetCounts();
            Assert.AreEqual(0, AudioService.Count(SoundCue.PlayerSwing));
        }

        [Test]
        public void StopAll_CortaUmaVez_ESemFontesNaoFalha()
        {
            int cuts = AudioService.Cuts;
            AudioService.Play(SoundCue.FinalBlastFar, 0.5f);
            AudioService.StopAll();
            Assert.AreEqual(cuts + 1, AudioService.Cuts);
            Assert.AreEqual(1, AudioService.Count(SoundCue.FinalBlastFar));
            AudioService.ResetCounts();
        }

        [Test]
        public void CatalogoDoProjeto_TemClipeParaTodoCue()
        {
            AudioService.Catalog = Resources.Load<AudioCatalog>("CatalogoAudio");
            Assert.IsNotNull(AudioService.Catalog, "Dados/Resources/CatalogoAudio.asset (rode Etapa3_6c.GerarSons)");
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue)))
            {
                if (cue == SoundCue.None) continue;
                Assert.IsTrue(AudioService.Resolve(cue, 0.5f, out var clip, out _, out _) && clip != null, "sem clipe: " + cue);
            }
        }
    }
}
