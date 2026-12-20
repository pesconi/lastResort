using System;

namespace LastResort.Core
{
    /// <summary>Números dos lampejos de rosto (4.7), dado do setor: raros, curtos e nunca em sequência.</summary>
    [Serializable]
    public struct FaceFlashRules
    {
        public bool enabled;
        /// <summary>Espera antes do primeiro lampejo da sala (mínimo e máximo, s).</summary>
        public float firstDelayMin, firstDelayMax;
        /// <summary>Pausa entre o fim de um lampejo e o início do próximo (mínimo e máximo, s).</summary>
        public float gapMin, gapMax;
        /// <summary>Duração do lampejo (s).</summary>
        public float durationMin, durationMax;
        /// <summary>No máximo quantos por sala.</summary>
        public int maxPerRoom;

        public static FaceFlashRules Sector3 => new FaceFlashRules
        {
            enabled = true, firstDelayMin = 9f, firstDelayMax = 16f, gapMin = 14f, gapMax = 28f,
            durationMin = 0.22f, durationMax = 0.34f, maxPerRoom = 3,
        };
    }

    /// <summary>Quando um lampejo pode acontecer. Lógica pura, testada em EditMode.</summary>
    public static class FaceFlashPlanner
    {
        public static float FirstDelay(Random rng, in FaceFlashRules r) => Between(rng, r.firstDelayMin, r.firstDelayMax);
        public static float Gap(Random rng, in FaceFlashRules r) => Between(rng, r.gapMin, r.gapMax);
        public static float Duration(Random rng, in FaceFlashRules r) => Between(rng, r.durationMin, r.durationMax);

        /// <summary>Pode começar um lampejo agora? Nunca com outro em curso, com aviso de golpe na sala, acima do teto da sala ou antes da pausa.</summary>
        public static bool CanStart(in FaceFlashRules r, float now, float notBefore, int doneInRoom, bool flashing, bool anyWarning) =>
            r.enabled && !flashing && !anyWarning && doneInRoom < r.maxPerRoom && now >= notBefore;

        static float Between(Random rng, float a, float b) => a + (float)rng.NextDouble() * Math.Max(0f, b - a);
    }
}
