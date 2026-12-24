using System;
using System.Collections.Generic;
using System.IO;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Feedback;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.6c: efeitos sonoros provisórios. <see cref="GerarSons"/> sintetiza cada som por código (ondas,
    /// ruído e envelopes; nada baixado, nada de terceiros), grava WAV 16 bits mono 44,1 kHz em
    /// <c>Assets/_Project/Audio/Sfx</c> e monta o catálogo <c>Dados/Resources/CatalogoAudio.asset</c>.
    /// É determinístico (semente fixa) e idempotente: não sobrescreve os volumes que o dono já ajustou.
    /// </summary>
    public static class Etapa3_6c
    {
        const int Rate = 44100;
        const string SfxFolder = "Assets/_Project/Audio/Sfx";
        const string CatalogFolder = "Assets/_Project/Dados/Resources";
        const string CatalogPath = CatalogFolder + "/CatalogoAudio.asset";

        // ================================================================== Gerador

        sealed class Def
        {
            public SoundCue cue;
            public string file;
            public float volume;
            public float pitchVariation;
            public Func<float[]> make;
        }

        static List<Def> Defs()
        {
            return new List<Def>
            {
                new Def { cue = SoundCue.PlayerSwing, file = "golpe", volume = 0.55f, pitchVariation = 0.12f, make = Swing },
                new Def { cue = SoundCue.EnemyHit, file = "acerto", volume = 0.8f, pitchVariation = 0.12f, make = Hit },
                new Def { cue = SoundCue.PlayerHurt, file = "dano", volume = 0.9f, pitchVariation = 0.05f, make = Hurt },
                new Def { cue = SoundCue.PlayerDodge, file = "esquiva", volume = 0.5f, pitchVariation = 0.08f, make = Dodge },
                new Def { cue = SoundCue.EnemyDeath, file = "inimigo-morre", volume = 0.8f, pitchVariation = 0.1f, make = EnemyDeath },
                new Def { cue = SoundCue.PlayerDeath, file = "jogador-morre", volume = 0.95f, pitchVariation = 0f, make = PlayerDeath },
                new Def { cue = SoundCue.ShooterShot, file = "tiro", volume = 0.5f, pitchVariation = 0.1f, make = Shot },
                new Def { cue = SoundCue.RamWarning, file = "ariete-aviso", volume = 0.75f, pitchVariation = 0.04f, make = RamWarning },
                new Def { cue = SoundCue.BossWarning, file = "chefe-aviso", volume = 0.8f, pitchVariation = 0.03f, make = BossWarning },
                new Def { cue = SoundCue.BossDeath, file = "chefe-morre", volume = 1f, pitchVariation = 0f, make = BossDeath },
                new Def { cue = SoundCue.RoomCleared, file = "sala-limpa", volume = 0.8f, pitchVariation = 0f, make = RoomCleared },
                new Def { cue = SoundCue.UpgradeChosen, file = "melhoria", volume = 0.8f, pitchVariation = 0f, make = Upgrade },
                new Def { cue = SoundCue.MenuMove, file = "menu-mover", volume = 0.5f, pitchVariation = 0.03f, make = MenuMove },
                new Def { cue = SoundCue.MenuConfirm, file = "menu-confirmar", volume = 0.7f, pitchVariation = 0f, make = MenuConfirm },
                new Def { cue = SoundCue.VoiceLine, file = "voz", volume = 0.45f, pitchVariation = 0f, make = Voice },
                new Def { cue = SoundCue.MemoryShown, file = "memoria", volume = 0.7f, pitchVariation = 0f, make = Memory },
                new Def { cue = SoundCue.WelderWarning, file = "soldador-aviso", volume = 0.6f, pitchVariation = 0.05f, make = WelderWarning },
                new Def { cue = SoundCue.FireIgnite, file = "fogo-acende", volume = 0.7f, pitchVariation = 0.08f, make = FireIgnite },
                new Def { cue = SoundCue.ShieldBlock, file = "escudo-bloqueio", volume = 0.8f, pitchVariation = 0.06f, make = ShieldBlock },
                new Def { cue = SoundCue.ShieldWarning, file = "escudeiro-aviso", volume = 0.65f, pitchVariation = 0.04f, make = ShieldWarning },
                new Def { cue = SoundCue.RunnerWarning, file = "corredor-aviso", volume = 0.45f, pitchVariation = 0.1f, make = RunnerWarning },
                new Def { cue = SoundCue.CivilianWarning, file = "civil-aviso", volume = 0.4f, pitchVariation = 0.08f, make = CivilianWarning },
                new Def { cue = SoundCue.GuardWarning, file = "guarda-aviso", volume = 0.75f, pitchVariation = 0.04f, make = GuardWarning },
                new Def { cue = SoundCue.GuardLand, file = "guarda-queda", volume = 1f, pitchVariation = 0.05f, make = GuardLand },
                new Def { cue = SoundCue.WeaponPicked, file = "arma-pega", volume = 0.5f, pitchVariation = 0.06f, make = WeaponPicked },
                new Def { cue = SoundCue.WeaponBroke, file = "arma-quebra", volume = 0.85f, pitchVariation = 0.05f, make = WeaponBroke },
                new Def { cue = SoundCue.WeaponRefused, file = "arma-recusa", volume = 0.5f, pitchVariation = 0f, make = WeaponRefused },
                // O final novo (D-ARTE-12): tudo grave e abafado, menos o estouro de perto.
                new Def { cue = SoundCue.FinalTremor, file = "final-tremor", volume = 0.8f, pitchVariation = 0f, make = FinalTremor },
                new Def { cue = SoundCue.FinalFall, file = "final-queda", volume = 0.45f, pitchVariation = 0f, make = FinalFall },
                new Def { cue = SoundCue.FinalSilence, file = "final-silencio", volume = 0.35f, pitchVariation = 0f, make = FinalSilence },
                new Def { cue = SoundCue.FinalRumble, file = "final-ronco", volume = 0.7f, pitchVariation = 0f, make = FinalRumble },
                new Def { cue = SoundCue.FinalBlastFar, file = "final-estouro-longe", volume = 1f, pitchVariation = 0.05f, make = FinalBlastFar },
                new Def { cue = SoundCue.FinalBlastNear, file = "final-estouro-perto", volume = 1f, pitchVariation = 0.05f, make = FinalBlastNear },
                new Def { cue = SoundCue.FinalFlash, file = "final-clarao", volume = 0.5f, pitchVariation = 0f, make = FinalFlash },
            };
        }

        [MenuItem("LastResort/Etapa 3.6c - Gerar sons provisórios")]
        public static void GerarSons()
        {
            Directory.CreateDirectory(SfxFolder);
            var defs = Defs();
            foreach (var d in defs)
            {
                var samples = d.make();
                Normalize(samples, 0.9f);
                WriteWav(Path.Combine(SfxFolder, d.file + ".wav"), samples);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (var d in defs)
            {
                string path = SfxFolder + "/" + d.file + ".wav";
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) continue;
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = settings;
                importer.forceToMono = true;
                importer.SaveAndReimport();
            }

            EnsureFolder(CatalogFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(CatalogPath);
            bool created = catalog == null;
            if (created)
            {
                catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            var entries = new List<AudioCatalog.Entry>(catalog.entries ?? new AudioCatalog.Entry[0]);
            foreach (var d in defs)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxFolder + "/" + d.file + ".wav");
                int i = entries.FindIndex(e => e.cue == d.cue);
                if (i < 0)
                {
                    entries.Add(new AudioCatalog.Entry { cue = d.cue, clip = clip, volume = d.volume, pitchVariation = d.pitchVariation });
                }
                else if (entries[i].clip == null)
                {
                    var e = entries[i];
                    e.clip = clip;
                    entries[i] = e;
                }
            }
            catalog.entries = entries.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa3_6c] " + defs.Count + " sons gerados; catálogo " + (created ? "criado" : "atualizado") + ".");
        }

        // ------------------------------------------------------------------ Síntese

        enum Wave { Sine, Square, Saw, Tri }

        static System.Random rng;

        static float Osc(Wave w, double phase)
        {
            double p = phase - Math.Floor(phase);
            switch (w)
            {
                case Wave.Square: return p < 0.5 ? 1f : -1f;
                case Wave.Saw: return (float)(2 * p - 1);
                case Wave.Tri: return (float)(4 * Math.Abs(p - 0.5) - 1);
                default: return (float)Math.Sin(2 * Math.PI * p);
            }
        }

        static float[] Buf(float seconds) => new float[(int)(seconds * Rate)];

        /// <summary>Tom com frequência indo de f0 a f1 (curva exponencial) e envelope de ataque curto e queda.</summary>
        static void Tone(float[] b, float start, float dur, float f0, float f1, Wave w, float amp, float attack = 0.005f, float decayPower = 2f, float vibHz = 0f, float vibDepth = 0f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = (float)i / n;
                double f = f0 * Math.Pow(Math.Max(f1, 1f) / Math.Max(f0, 1f), t);
                if (vibHz > 0f) f *= 1.0 + vibDepth * Math.Sin(2 * Math.PI * vibHz * i / Rate);
                phase += f / Rate;
                float env = Math.Min(1f, i / Math.Max(1f, attack * Rate)) * (float)Math.Pow(1f - t, decayPower);
                b[s0 + i] += Osc(w, phase) * amp * env;
            }
        }

        /// <summary>Ruído branco passado por um filtro de um polo (passa-baixa ou passa-alta) com corte variável.</summary>
        static void Noise(float[] b, float start, float dur, float cut0, float cut1, bool highPass, float amp, float attack = 0.003f, float decayPower = 2f)
        {
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float low = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = (float)i / n;
                float cut = cut0 * (float)Math.Pow(Math.Max(cut1, 1f) / Math.Max(cut0, 1f), t);
                float a = 1f - (float)Math.Exp(-2 * Math.PI * cut / Rate);
                float x = (float)(rng.NextDouble() * 2 - 1);
                low += a * (x - low);
                float y = highPass ? x - low : low;
                float env = Math.Min(1f, i / Math.Max(1f, attack * Rate)) * (float)Math.Pow(1f - t, decayPower);
                b[s0 + i] += y * amp * env;
            }
        }

        static void LowPass(float[] b, float cut)
        {
            float a = 1f - (float)Math.Exp(-2 * Math.PI * cut / Rate), y = 0f;
            for (int i = 0; i < b.Length; i++) { y += a * (b[i] - y); b[i] = y; }
        }

        static void Normalize(float[] b, float peak)
        {
            float max = 0f;
            foreach (var s in b) max = Math.Max(max, Math.Abs(s));
            if (max < 1e-6f) return;
            float g = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] *= g;
            // Fade-out final de 5 ms para nunca terminar com estalo.
            int fade = Math.Min(b.Length, (int)(0.005f * Rate));
            for (int i = 0; i < fade; i++) b[b.Length - 1 - i] *= (float)i / fade;
        }

        static void WriteWav(string path, float[] samples)
        {
            using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (var w = new BinaryWriter(fs))
            {
                int dataBytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataBytes);
                w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(Rate);
                w.Write(Rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataBytes);
                foreach (var s in samples) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767f), -32767, 32767));
            }
        }

        // ------------------------------------------------------------------ Os sons

        static float[] Swing() { rng = new System.Random(1); var b = Buf(0.2f); Noise(b, 0, 0.2f, 700, 5500, true, 1f, 0.03f, 1.6f); return b; }

        static float[] Hit()
        {
            rng = new System.Random(2); var b = Buf(0.18f);
            Tone(b, 0, 0.16f, 200, 55, Wave.Sine, 1f, 0.002f, 2.5f);
            Noise(b, 0, 0.05f, 4000, 1500, false, 0.9f, 0.001f, 3f);
            return b;
        }

        static float[] Hurt()
        {
            rng = new System.Random(3); var b = Buf(0.34f);
            Tone(b, 0, 0.32f, 150, 70, Wave.Square, 0.6f, 0.003f, 1.8f);
            Tone(b, 0, 0.32f, 157, 74, Wave.Saw, 0.5f, 0.003f, 1.8f);
            Noise(b, 0, 0.08f, 2500, 800, false, 0.7f, 0.001f, 2.5f);
            LowPass(b, 1800);
            return b;
        }

        static float[] Dodge() { rng = new System.Random(4); var b = Buf(0.25f); Noise(b, 0, 0.25f, 400, 3000, false, 1f, 0.09f, 1.3f); LowPass(b, 5000); return b; }

        static float[] EnemyDeath()
        {
            rng = new System.Random(5); var b = Buf(0.5f);
            Tone(b, 0, 0.45f, 420, 70, Wave.Saw, 0.6f, 0.003f, 1.6f);
            Noise(b, 0, 0.3f, 3500, 500, false, 0.8f, 0.001f, 2f);
            LowPass(b, 3500);
            return b;
        }

        static float[] PlayerDeath()
        {
            rng = new System.Random(6); var b = Buf(1.2f);
            Tone(b, 0, 1.15f, 330, 45, Wave.Saw, 0.7f, 0.01f, 1.4f, 6f, 0.03f);
            Tone(b, 0, 1.15f, 165, 40, Wave.Sine, 0.6f, 0.01f, 1.2f);
            Noise(b, 0, 0.4f, 2000, 200, false, 0.4f, 0.001f, 2f);
            LowPass(b, 1500);
            return b;
        }

        static float[] Shot()
        {
            rng = new System.Random(7); var b = Buf(0.28f);
            Tone(b, 0, 0.25f, 1500, 180, Wave.Square, 0.7f, 0.002f, 1.8f);
            Noise(b, 0, 0.03f, 6000, 3000, true, 0.5f, 0.001f, 2f);
            return b;
        }

        static float[] WelderWarning()
        {
            rng = new System.Random(21); var b = Buf(0.8f);
            Noise(b, 0, 0.75f, 2500, 6500, false, 0.45f, 0.25f, 0.8f); // chiado de gás subindo
            Tone(b, 0.55f, 0.2f, 900, 1700, Wave.Square, 0.3f, 0.004f, 1.2f); // faísca do maçarico
            LowPass(b, 7000);
            return b;
        }

        // Prova da arma: cano raspando no metal do piso, cano partindo, e a negativa curta da trava genética.
        static float[] WeaponPicked()
        {
            rng = new System.Random(51); var b = Buf(0.22f);
            Noise(b, 0, 0.09f, 3000, 5200, true, 0.35f, 0.01f, 2f);
            Tone(b, 0.05f, 0.16f, 980, 940, Wave.Square, 0.28f, 0.001f, 3f);
            return b;
        }

        static float[] WeaponBroke()
        {
            rng = new System.Random(52); var b = Buf(0.55f);
            Noise(b, 0, 0.08f, 6500, 2200, true, 0.8f, 0.001f, 2.2f);
            Tone(b, 0, 0.2f, 620, 380, Wave.Square, 0.5f, 0.001f, 2.4f);
            Tone(b, 0.13f, 0.18f, 1420, 1360, Wave.Square, 0.25f, 0.001f, 3f);
            Tone(b, 0.27f, 0.2f, 1130, 1090, Wave.Square, 0.18f, 0.001f, 3f);
            return b;
        }

        // Final novo: o casco que range longe, os joelhos no piso, o canal da Voz que fecha, o fogo que chega e o clarão.
        static float[] FinalTremor()
        {
            rng = new System.Random(61); var b = Buf(3f);
            Tone(b, 0, 2.9f, 46, 31, Wave.Sine, 1f, 0.12f, 1.4f, 5f, 3f);
            Tone(b, 0.25f, 1.8f, 118, 92, Wave.Saw, 0.16f, 0.4f, 1.6f, 3f, 6f);
            Noise(b, 0, 2.9f, 420, 90, false, 0.8f, 0.1f, 1.6f);
            LowPass(b, 700);
            return b;
        }

        static float[] FinalFall()
        {
            rng = new System.Random(62); var b = Buf(0.55f);
            Tone(b, 0, 0.22f, 120, 55, Wave.Sine, 1f, 0.002f, 2.4f);
            Noise(b, 0, 0.12f, 1500, 300, false, 0.6f, 0.002f, 2.4f);
            Tone(b, 0.13f, 0.2f, 105, 50, Wave.Sine, 0.6f, 0.002f, 2.4f);
            Noise(b, 0.13f, 0.35f, 900, 200, false, 0.35f, 0.01f, 2f);
            return b;
        }

        static float[] FinalSilence()
        {
            rng = new System.Random(63); var b = Buf(0.7f);
            Noise(b, 0, 0.3f, 4200, 1400, true, 0.45f, 0.002f, 1.4f);
            Tone(b, 0.02f, 0.6f, 620, 48, Wave.Sine, 0.7f, 0.004f, 1.6f);
            return b;
        }

        /// <summary>Cresce de quase nada até o corte dos 14 s: quem o faz calar é o AudioService.StopAll.</summary>
        static float[] FinalRumble()
        {
            const float length = 6.2f;
            rng = new System.Random(64); var b = Buf(length);
            Tone(b, 0, length, 38, 62, Wave.Sine, 0.7f, 0.05f, 0.05f, 4f, 2f);
            Noise(b, 0, length, 260, 1500, false, 1f, 0.05f, 0.05f);
            for (int i = 0; i < 46; i++) // estalos do fogo, cada vez mais juntos
                Noise(b, length * Mathf.Sqrt((float)rng.NextDouble()) * 0.97f, 0.05f, 5200, 1600, false, 0.7f, 0.001f, 2.6f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = (float)i / b.Length;
                b[i] *= Mathf.Lerp(0.08f, 1f, t * t) * Mathf.Clamp01((1f - t) / 0.03f);
            }
            return b;
        }

        static float[] FinalBlastFar()
        {
            rng = new System.Random(65); var b = Buf(2f);
            Tone(b, 0, 1.5f, 72, 28, Wave.Sine, 1f, 0.02f, 2f);
            Noise(b, 0, 1.9f, 700, 90, false, 0.9f, 0.02f, 2.2f);
            LowPass(b, 800);
            return b;
        }

        static float[] FinalBlastNear()
        {
            rng = new System.Random(66); var b = Buf(2.2f);
            Tone(b, 0, 1.4f, 95, 26, Wave.Sine, 1f, 0.003f, 2f);
            Noise(b, 0, 0.35f, 6500, 900, false, 0.9f, 0.002f, 2.2f);
            Noise(b, 0, 2.1f, 1800, 110, false, 0.8f, 0.01f, 2f);
            for (int i = 0; i < 9; i++) // metal que cai depois
                Tone(b, 0.35f + 0.13f * i, 0.12f, 900 + 500 * (float)rng.NextDouble(), 500, Wave.Square, 0.05f, 0.002f, 2.6f);
            LowPass(b, 5200);
            return b;
        }

        static float[] FinalFlash()
        {
            rng = new System.Random(67); var b = Buf(2.4f);
            Tone(b, 0, 2.3f, 392, 388, Wave.Sine, 0.6f, 0.02f, 1.8f);
            Tone(b, 0, 2.3f, 587, 583, Wave.Sine, 0.35f, 0.02f, 2.2f);
            Noise(b, 0, 1.6f, 2600, 300, false, 0.5f, 0.01f, 2.4f);
            return b;
        }

        static float[] WeaponRefused()
        {
            rng = new System.Random(53); var b = Buf(0.32f);
            Tone(b, 0, 0.11f, 330, 330, Wave.Square, 0.4f, 0.004f, 1.2f);
            Tone(b, 0.14f, 0.16f, 247, 247, Wave.Square, 0.4f, 0.004f, 1.2f);
            return b;
        }

        // 4.4: o clangor do escudo é seco e metálico, bem diferente do acerto na carne (EnemyHit).
        static float[] ShieldBlock()
        {
            rng = new System.Random(31); var b = Buf(0.4f);
            Tone(b, 0, 0.3f, 1250, 1100, Wave.Square, 0.5f, 0.001f, 2.4f);
            Tone(b, 0, 0.25f, 1870, 1700, Wave.Square, 0.3f, 0.001f, 2.8f);
            Noise(b, 0, 0.05f, 7000, 4000, true, 0.6f, 0.001f, 2.5f);
            return b;
        }

        static float[] ShieldWarning()
        {
            rng = new System.Random(32); var b = Buf(0.7f);
            Tone(b, 0, 0.65f, 90, 150, Wave.Saw, 0.7f, 0.2f, 1f);
            Noise(b, 0.3f, 0.3f, 400, 200, false, 0.4f, 0.1f, 1.2f);
            LowPass(b, 1200);
            return b;
        }

        static float[] RunnerWarning()
        {
            rng = new System.Random(33); var b = Buf(0.25f);
            Tone(b, 0, 0.2f, 700, 1500, Wave.Square, 0.4f, 0.01f, 1.6f);
            LowPass(b, 5000);
            return b;
        }

        static float[] CivilianWarning()
        {
            rng = new System.Random(34); var b = Buf(0.45f);
            Noise(b, 0, 0.4f, 900, 300, false, 0.45f, 0.15f, 1.3f);
            Tone(b, 0.1f, 0.3f, 200, 150, Wave.Square, 0.2f, 0.05f, 1.5f);
            LowPass(b, 2500);
            return b;
        }

        // 4.7: o Guarda é grave e pesado; o aviso sobe como um motor hidráulico e a queda é um baque seco com poeira.
        static float[] GuardWarning()
        {
            rng = new System.Random(35); var b = Buf(1.2f);
            Tone(b, 0, 1.1f, 60, 130, Wave.Saw, 0.7f, 0.4f, 0.9f, 7f, 0.05f);
            Noise(b, 0, 1.1f, 300, 1100, false, 0.35f, 0.5f, 0.9f);
            LowPass(b, 1000);
            return b;
        }

        static float[] GuardLand()
        {
            rng = new System.Random(36); var b = Buf(0.8f);
            Tone(b, 0, 0.5f, 90, 35, Wave.Sine, 1f, 0.002f, 2.2f);
            Noise(b, 0, 0.45f, 1800, 120, false, 0.9f, 0.002f, 2f);
            LowPass(b, 2500);
            return b;
        }

        static float[] FireIgnite()
        {
            rng = new System.Random(22); var b = Buf(0.6f);
            Noise(b, 0, 0.5f, 700, 150, false, 0.9f, 0.01f, 1.4f); // ronco da chama
            Noise(b, 0.05f, 0.4f, 5000, 1500, true, 0.35f, 0.002f, 2.2f); // estalos
            Tone(b, 0, 0.35f, 110, 70, Wave.Saw, 0.4f, 0.01f, 1.5f);
            LowPass(b, 4500);
            return b;
        }

        static float[] RamWarning()
        {
            rng = new System.Random(8); var b = Buf(0.75f);
            Tone(b, 0, 0.7f, 55, 160, Wave.Saw, 0.8f, 0.2f, 0.8f, 14f, 0.04f);
            Noise(b, 0, 0.7f, 150, 900, false, 0.5f, 0.3f, 0.9f);
            LowPass(b, 900);
            return b;
        }

        static float[] BossWarning()
        {
            rng = new System.Random(9); var b = Buf(0.65f);
            for (int i = 0; i < 3; i++)
            {
                float t = i * 0.2f;
                Tone(b, t, 0.17f, 440, 440, Wave.Square, 0.5f, 0.004f, 0.6f);
                Tone(b, t, 0.17f, 554, 554, Wave.Square, 0.4f, 0.004f, 0.6f);
            }
            LowPass(b, 2800);
            return b;
        }

        static float[] BossDeath()
        {
            rng = new System.Random(10); var b = Buf(1.7f);
            Noise(b, 0, 1.5f, 3500, 120, false, 1f, 0.002f, 1.5f);
            Tone(b, 0, 1.6f, 140, 30, Wave.Sine, 1f, 0.005f, 1.2f);
            Tone(b, 0.25f, 1.2f, 300, 50, Wave.Saw, 0.4f, 0.005f, 1.5f, 5f, 0.04f);
            Noise(b, 0.5f, 0.6f, 2500, 200, false, 0.6f, 0.001f, 2f);
            LowPass(b, 3500);
            return b;
        }

        static float[] RoomCleared()
        {
            rng = new System.Random(11); var b = Buf(0.75f);
            Tone(b, 0, 0.25f, 90, 45, Wave.Sine, 1f, 0.003f, 2f);
            Noise(b, 0, 0.1f, 1500, 300, false, 0.6f, 0.001f, 2.5f);
            float[] notes = { 392f, 494f, 587f, 784f };
            for (int i = 0; i < notes.Length; i++)
                Tone(b, 0.2f + i * 0.1f, 0.3f, notes[i], notes[i], Wave.Tri, 0.45f, 0.004f, 1.8f);
            return b;
        }

        static float[] Upgrade()
        {
            rng = new System.Random(12); var b = Buf(0.4f);
            Tone(b, 0, 0.18f, 660, 660, Wave.Tri, 0.6f, 0.003f, 1.5f);
            Tone(b, 0.09f, 0.3f, 990, 990, Wave.Tri, 0.55f, 0.003f, 1.8f);
            Tone(b, 0.09f, 0.3f, 1980, 1980, Wave.Sine, 0.2f, 0.003f, 2.5f);
            return b;
        }

        static float[] MenuMove() { rng = new System.Random(13); var b = Buf(0.07f); Tone(b, 0, 0.06f, 900, 700, Wave.Square, 0.5f, 0.001f, 2f); LowPass(b, 3000); return b; }

        static float[] MenuConfirm()
        {
            rng = new System.Random(14); var b = Buf(0.15f);
            Tone(b, 0, 0.06f, 500, 500, Wave.Square, 0.5f, 0.001f, 1f);
            Tone(b, 0.06f, 0.09f, 750, 750, Wave.Square, 0.5f, 0.001f, 1.5f);
            LowPass(b, 3500);
            return b;
        }

        static float[] Voice()
        {
            rng = new System.Random(15); var b = Buf(0.45f);
            Tone(b, 0, 0.4f, 523, 523, Wave.Sine, 0.6f, 0.02f, 2f, 5f, 0.01f);
            Tone(b, 0, 0.4f, 784, 784, Wave.Sine, 0.25f, 0.02f, 2.4f);
            return b;
        }

        static float[] Memory()
        {
            rng = new System.Random(16); var b = Buf(1f);
            float[] notes = { 220f, 277f, 330f, 440f };
            for (int i = 0; i < notes.Length; i++)
                Tone(b, i * 0.05f, 0.9f, notes[i], notes[i], Wave.Sine, 0.4f, 0.25f, 1.6f, 4f, 0.004f);
            return b;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ================================================================== Fumaça

        enum Phase { Menu, Run, Done }

        /// <summary>
        /// Sem -quit. Do menu até uma sala de combate: confere que os eventos principais chamam o serviço de áudio
        /// (sem tocar nada: <see cref="AudioService.Silent"/>), então não depende de placa de som.
        /// </summary>
        [MenuItem("LastResort/Etapa 3.6c - Fumaça (sons)")]
        public static void SmokeTest()
        {
            const float Timeout = 150f;
            string folder = Path.Combine(Path.GetTempPath(), "lastresort-fumaca-" + Guid.NewGuid().ToString("N"));
            var phase = Phase.Menu;
            float start = -1f, roomStart = 0f, doneAt = -1f;
            bool done = false, hurt = false, killed = false, chose = false, deathTried = false, voiced = false;
            RoomDirector seen = null;
            string dbg = "";

            SmokeRunner.Run(Etapa3_5.MenuScenePath, "Etapa3_6c", int.MaxValue, (frame, errors) =>
            {
                if (done) return;
                float now = Time.unscaledTime;
                if (start < 0f) start = now;
                if (now - start > Timeout)
                {
                    errors.Add("Tempo esgotado (" + dbg + ")");
                    Finish(errors);
                    return;
                }

                if (phase == Phase.Menu)
                {
                    var menu = UnityEngine.Object.FindAnyObjectByType<MainMenu>();
                    if (menu == null || frame < 3) return;
                    Persistence.FolderOverride = folder;
                    AudioService.Silent = true;
                    AudioService.ResetCounts();
                    if (AudioService.Catalog == null) errors.Add("Catálogo de áudio não carregou de Resources");
                    else
                        foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
                        {
                            if (cue == SoundCue.None) continue;
                            if (!AudioService.Resolve(cue, 0.5f, out var clip, out _, out _) || clip == null)
                                errors.Add("Sem clipe para " + cue);
                        }
                    menu.Refresh();
                    menu.PlayNew();
                    if (AudioService.Count(SoundCue.MenuConfirm) < 1) errors.Add("Jogo novo não tocou MenuConfirm");
                    phase = Phase.Run;
                    return;
                }

                var director = UnityEngine.Object.FindAnyObjectByType<RoomDirector>();
                var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
                var memory = UnityEngine.Object.FindAnyObjectByType<MemoryOverlay>();
                if (director == null || player == null || memory == null) return;
                if (director != seen) { seen = director; roomStart = now; }
                float inRoom = now - roomStart;
                dbg = "fase=" + phase + " sala=" + RunState.Index + " hurt=" + hurt + " killed=" + killed + " chose=" + chose;

                if (phase == Phase.Done)
                {
                    if (now - doneAt > 0.5f) { Verify(errors); Finish(errors); }
                    return;
                }

                if (memory.IsShowing) { memory.Skip(); return; }
                var upgrades = UnityEngine.Object.FindAnyObjectByType<UpgradeScreen>();
                if (upgrades != null && upgrades.IsShowing)
                {
                    upgrades.Choose(0);
                    chose = true;
                    return;
                }
                if (player.IsDead) return;
                if (player.Combatant.Health.Current < player.Combatant.Health.Max)
                    player.Combatant.Health.SetCurrent(player.Combatant.Health.Max);
                if (inRoom < 0.6f) return;

                int index = RunState.Index;
                if (index == 0)
                {
                    // Cápsula: leva o jogador à porta.
                    if (director.Exit != null) Etapa3_4.Teleport(player, director.Exit.PassPoint);
                    return;
                }

                if (!hurt && director.Status == RoomDirector.Outcome.Fighting)
                {
                    hurt = true;
                    player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 1, Vector3.forward, 0f));
                    if (AudioService.Count(SoundCue.PlayerHurt) < 1) errors.Add("Dano no jogador não tocou PlayerHurt");
                    return;
                }
                if (hurt && !killed && director.Status == RoomDirector.Outcome.Fighting)
                {
                    killed = true;
                    Etapa3_4.KillAll();
                    return;
                }
                if (killed && !voiced && director.Status == RoomDirector.Outcome.Cleared)
                {
                    voiced = true;
                    if (AudioService.Count(SoundCue.EnemyDeath) < 1) errors.Add("Inimigos mortos não tocaram EnemyDeath");
                    if (AudioService.Count(SoundCue.RoomCleared) < 1) errors.Add("Sala limpa não tocou RoomCleared");
                    return;
                }
                if (chose && !deathTried)
                {
                    deathTried = true;
                    if (AudioService.Count(SoundCue.UpgradeChosen) < 1) errors.Add("Melhoria escolhida não tocou UpgradeChosen");
                    player.Combatant.ReceiveHit(new HitInfo(Team.Enemy, 100000, Vector3.forward, 0f));
                    phase = Phase.Done;
                    doneAt = now;
                }
            }, null);

            void Verify(List<string> errors)
            {
                if (AudioService.Count(SoundCue.PlayerDeath) < 1) errors.Add("Morte do jogador não tocou PlayerDeath");
                var sb = new System.Text.StringBuilder();
                foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
                    if (cue != SoundCue.None && AudioService.Count(cue) > 0) sb.Append(cue).Append('=').Append(AudioService.Count(cue)).Append(' ');
                Debug.Log("[Etapa3_6c] Cues tocados: " + sb);
            }

            void Finish(List<string> errors)
            {
                done = true;
                Debug.Log("[Etapa3_6c] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa3_6c] " + e);
                AudioService.Silent = false;
                Persistence.FolderOverride = null;
                try { Directory.Delete(folder, true); } catch (Exception) { /* pasta temporária */ }
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            }
        }
    }
}
