using System;

namespace LastResort.Core
{
    /// <summary>Contas puras do áudio: volume mestre, ganho final e variação de altura.</summary>
    public static class AudioMath
    {
        public const float DefaultMaster = 0.7f;
        public const float MaxPitchVariation = 0.5f;

        /// <summary>Pede som num teste automático (só quando o teste for de áudio).</summary>
        public const string SoundArg = "-lr-som";
        public const string AutoPlayArg = "-lr-autoplay";
        /// <summary>Conferência da prova de arte dentro do <c>.exe</c> (<c>ArtProofRun</c>).</summary>
        public const string ArtProofRunArg = "-lr-arte-fotos";
        /// <summary>Conferência da sala de teste do cenário dentro do <c>.exe</c> (<c>SceneryRun</c>).</summary>
        public const string SceneryRunArg = "-lr-cenario-provar";
        /// <summary>Conferência do final dentro do <c>.exe</c> (<c>FinalRun</c>).</summary>
        public const string FinalRunArg = "-lr-final-provar";

        /// <summary>Teste automático (batch, piloto ou conferência de arte) roda mudo, a não ser que peça som; o jogo normal nunca é mudo por isto.</summary>
        public static bool IsMutedRun(bool batchMode, string[] args)
        {
            bool Has(string arg) => args != null && Array.IndexOf(args, arg) >= 0;
            return (batchMode || Has(AutoPlayArg) || Has(ArtProofRunArg) || Has(SceneryRunArg) || Has(FinalRunArg)) && !Has(SoundArg);
        }

        /// <summary>Volume entre 0 e 1; valor inválido (NaN, infinito) vira o padrão.</summary>
        public static float ClampVolume(float volume)
        {
            if (float.IsNaN(volume) || float.IsInfinity(volume)) return DefaultMaster;
            return Math.Max(0f, Math.Min(1f, volume));
        }

        /// <summary>Ganho que vai para o AudioSource: volume mestre vezes o volume do efeito.</summary>
        public static float Gain(float master, float cueVolume) => ClampVolume(master) * ClampVolume(cueVolume);

        /// <summary>Altura (1 = normal) com variação de até ± <paramref name="variation"/>; <paramref name="random01"/> em [0, 1].</summary>
        public static float Pitch(float variation, float random01)
        {
            float v = Math.Max(0f, Math.Min(MaxPitchVariation, float.IsNaN(variation) ? 0f : variation));
            float r = Math.Max(0f, Math.Min(1f, float.IsNaN(random01) ? 0.5f : random01));
            return 1f + (r * 2f - 1f) * v;
        }
    }
}
