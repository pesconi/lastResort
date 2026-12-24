using System;
using System.IO;
using LastResort.Combat;
using LastResort.Core;
using LastResort.Data;
using LastResort.Enemies;
using LastResort.Room;
using UnityEngine;

namespace LastResort.Feedback
{
    /// <summary>
    /// Serviço de efeitos sonoros: um pequeno pool de <see cref="AudioSource"/> 2D num objeto que atravessa as cenas.
    /// <see cref="Play"/> resolve o clipe no <see cref="AudioCatalog"/> (carregado de <c>Resources/CatalogoAudio</c>),
    /// aplica volume mestre e variação de altura. Os sons de golpe (acerto, dano, mortes) saem sozinhos de
    /// <see cref="Combatant.AnyHit"/>; os demais são chamados nos pontos do código. Toca com o tempo parado (menus, hit stop).
    /// Sem catálogo, sem clipe ou sem placa de som, não faz nada e não lança. Todo pedido é contado
    /// (<see cref="Count"/>, <see cref="CuePlayed"/>) para os testes, mesmo sem som.
    /// </summary>
    public static class AudioService
    {
        const string CatalogResource = "CatalogoAudio";
        const int Voices = 10;
        const float MinRepeat = 0.04f; // o mesmo efeito não toca duas vezes dentro deste tempo (varredura que acerta vários)

        static readonly int CueCount = Enum.GetValues(typeof(SoundCue)).Length;
        static readonly int[] counts = new int[CueCount];
        static readonly float[] lastPlayed = new float[CueCount];
        static AudioCatalog catalog;
        static bool catalogLoaded, optionsLoaded;
        static float master = AudioMath.DefaultMaster;
        static AudioSource[] sources;
        static int nextSource;

        /// <summary>Todo pedido de som (inclusive os silenciados): para testes e fumaças.</summary>
        public static event Action<SoundCue> CuePlayed;

        /// <summary>Só conta e avisa, sem tocar. É o padrão nos testes automáticos (<see cref="AudioMath.IsMutedRun"/>).</summary>
        public static bool Silent { get; set; }

        /// <summary>Catálogo em uso; sem definir, vem de <c>Resources</c>.</summary>
        public static AudioCatalog Catalog
        {
            get
            {
                if (!catalogLoaded)
                {
                    catalogLoaded = true;
                    catalog = Resources.Load<AudioCatalog>(CatalogResource);
                }
                return catalog;
            }
            set
            {
                catalog = value;
                catalogLoaded = true;
            }
        }

        public static string OptionsPath => Path.Combine(Persistence.Folder, OptionsStore.FileName);

        /// <summary>Volume mestre (0 a 1). Lido de <c>opcoes.json</c> no primeiro uso; mudar não grava (use <see cref="SetMaster"/>).</summary>
        public static float Master
        {
            get
            {
                EnsureOptions();
                return master;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            catalog = null;
            catalogLoaded = false;
            optionsLoaded = false;
            master = AudioMath.DefaultMaster;
            sources = null;
            nextSource = 0;
            Silent = AudioMath.IsMutedRun(Application.isBatchMode, Environment.GetCommandLineArgs());
            // Também na saída: cala o que não passa por aqui (o áudio da Voz) e a fumaça que liga as fontes de propósito.
            if (Silent) AudioListener.volume = 0f;
            CuePlayed = null;
            ResetCounts();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            // Combatant.AnyHit é zerado no SubsystemRegistration; ligar aqui, depois.
            Combatant.AnyHit -= OnAnyHit;
            Combatant.AnyHit += OnAnyHit;
        }

        /// <summary>Muda o volume mestre e grava em disco. Devolve false se o disco recusou (o volume vale mesmo assim).</summary>
        public static bool SetMaster(float volume)
        {
            optionsLoaded = true;
            master = AudioMath.ClampVolume(volume);
            return OptionsStore.SaveVolume(OptionsPath, master);
        }

        /// <summary>Relê o volume do disco (testes, ou depois de mudar <see cref="Persistence.FolderOverride"/>).</summary>
        public static LoadStatus ReloadOptions()
        {
            optionsLoaded = true;
            master = OptionsStore.LoadVolume(OptionsPath, out var status);
            return status;
        }

        static void EnsureOptions()
        {
            if (!optionsLoaded) ReloadOptions();
        }

        public static int Count(SoundCue cue) => counts[(int)cue];

        public static void ResetCounts()
        {
            Array.Clear(counts, 0, counts.Length);
            for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = float.NegativeInfinity;
        }

        /// <summary>
        /// O clipe, o ganho e a altura de um efeito, sem tocar. Falso quando o efeito não tem clipe no catálogo ou o
        /// ganho é zero. <paramref name="random01"/> em [0, 1] escolhe a altura dentro da variação.
        /// </summary>
        public static bool Resolve(SoundCue cue, float random01, out AudioClip clip, out float gain, out float pitch)
        {
            clip = null;
            gain = 0f;
            pitch = 1f;
            var cat = Catalog;
            if (cue == SoundCue.None || cat == null || !cat.TryGet(cue, out var entry) || entry.clip == null) return false;
            gain = AudioMath.Gain(Master, entry.volume);
            pitch = AudioMath.Pitch(entry.pitchVariation, random01);
            clip = entry.clip;
            return gain > 0f;
        }

        /// <summary>Quantas vezes o som foi cortado de uma vez (para os testes).</summary>
        public static int Cuts { get; private set; }

        /// <summary>Corta tudo o que está tocando, no mesmo instante.</summary>
        public static void StopAll()
        {
            Cuts++;
            if (sources == null) return;
            foreach (var source in sources) if (source != null) source.Stop();
        }

        /// <param name="level">De 0 a 1, multiplica o volume do som (o mesmo estouro mais longe ou mais perto).</param>
        public static void Play(SoundCue cue, float level = 1f)
        {
            if (cue == SoundCue.None) return;
            counts[(int)cue]++;
            CuePlayed?.Invoke(cue);
            if (Silent) return;

            float now = Time.realtimeSinceStartup;
            if (now - lastPlayed[(int)cue] < MinRepeat) return;
            if (!Resolve(cue, UnityEngine.Random.value, out var clip, out float gain, out float pitch)) return;
            lastPlayed[(int)cue] = now;

            var source = NextSource();
            if (source == null) return;
            source.Stop();
            source.clip = clip;
            source.volume = gain * Mathf.Clamp01(level);
            source.pitch = pitch;
            source.Play();
        }

        static AudioSource NextSource()
        {
            if (sources == null || sources[0] == null)
            {
                if (!Application.isPlaying) return null;
                var go = new GameObject("AudioService") { hideFlags = HideFlags.HideAndDontSave };
                UnityEngine.Object.DontDestroyOnLoad(go);
                sources = new AudioSource[Voices];
                for (int i = 0; i < Voices; i++)
                {
                    var s = go.AddComponent<AudioSource>();
                    s.playOnAwake = false;
                    s.spatialBlend = 0f; // 2D
                    s.ignoreListenerPause = true;
                    sources[i] = s;
                }
            }
            // Prefere uma voz livre; senão, rouba a mais antiga (rodízio).
            for (int i = 0; i < Voices; i++)
            {
                var s = sources[(nextSource + i) % Voices];
                if (!s.isPlaying)
                {
                    nextSource = (nextSource + i + 1) % Voices;
                    return s;
                }
            }
            var stolen = sources[nextSource];
            nextSource = (nextSource + 1) % Voices;
            return stolen;
        }

        static void OnAnyHit(Combatant target, HitResult result)
        {
            if (target == null) return;
            bool player = target.Team == Team.Player;
            if (result.killed)
            {
                if (player) Play(SoundCue.PlayerDeath);
                else Play(target.GetComponent<BossEnemy>() != null || target.GetComponent<CommanderEnemy>() != null ? SoundCue.BossDeath : SoundCue.EnemyDeath);
                return;
            }
            Play(player ? SoundCue.PlayerHurt : SoundCue.EnemyHit);
        }
    }
}
