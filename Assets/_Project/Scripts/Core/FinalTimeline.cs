using System;

namespace LastResort.Core
{
    /// <summary>
    /// O relógio do final novo (D-ARTE-12), do botão até a última memória. Tudo aqui é função só dos segundos
    /// passados desde o botão: quem chama usa o tempo real, porque nesse trecho o jogo está parado.
    /// </summary>
    public static class FinalTimeline
    {
        /// <summary>Uma explosão: quando, com que força (0 a 1).</summary>
        public readonly struct Blast
        {
            public readonly float At, Power;
            public Blast(float at, float power) { At = at; Power = power; }
        }

        public const int Columns = 13;
        /// <summary>A coluna de cápsulas mais perto dela: as últimas a apagar.</summary>
        public const int Center = 5;

        public const float RevealSeconds = 3f;
        /// <summary>No escuro do começo da queda do filtro: as caixas congeladas viram cápsulas com gente.</summary>
        public const float SwapReveal = 0.12f;
        public const float FallAt = 3.3f;
        public const float VoiceAt = 5f;
        public const float VoiceSeconds = 3.5f;
        public const float SilenceAt = VoiceAt + VoiceSeconds;
        public const float EndAt = 14f;
        /// <summary>O clarão curto entre a última memória e os créditos.</summary>
        public const float FlashSeconds = 0.35f;
        /// <summary>Quanto uma coluna leva para apagar: suave, sem piscar.</summary>
        public const float OffSeconds = 0.35f;

        public const float RestSize = 6.5f, NearSize = 5.2f, LastSize = 4.9f;

        /// <summary>Quanto do clarão de uma explosão continua aceso depois dela.</summary>
        public const float EmberShare = 0.25f;

        public static readonly Blast[] Blasts =
        {
            new Blast(3f, 0.35f), // longe: só o tremor
            new Blast(8.7f, 0.5f), new Blast(10.2f, 0.65f), new Blast(11.6f, 0.75f), new Blast(12.8f, 0.9f), new Blast(13.6f, 1f)
        };

        static readonly float[] offByDistance = { float.PositiveInfinity, float.PositiveInfinity, 12.9f, 11.8f, 11.1f, 10.3f, 9.6f, 8.8f };

        public static float Reveal(float since) => Clamp01(since / RevealSeconds);

        /// <summary>Quando a coluna apaga: das pontas para o centro. As de perto dela não apagam.</summary>
        public static float OffAt(int column) => offByDistance[Math.Min(Math.Abs(column - Center), offByDistance.Length - 1)];

        /// <summary>1 acesa, 0 apagada.</summary>
        public static float ColumnPower(int column, float since) => 1f - Smooth((since - OffAt(column)) / OffSeconds);

        /// <summary>A luz do corredor inteiro: cai aos poucos com as explosões e nunca some.</summary>
        public static float Dim(float since) => 1f - 0.4f * Smooth((since - SilenceAt) / (EndAt - SilenceAt));

        /// <summary>Força do tremor (0 a cerca de 1). Para com o som, na última memória.</summary>
        public static float Shake(float since)
        {
            if (since >= EndAt) return 0f;
            float sum = 0f;
            foreach (var blast in Blasts)
            {
                float t = since - blast.At;
                if (t >= 0f) sum += blast.Power * Clamp01(t / 0.08f) * (float)Math.Exp(-t / 0.55f);
            }
            return Math.Min(1.1f, sum + 0.06f * Smooth((since - SilenceAt) / 4f));
        }

        /// <summary>O brilho de uma explosão: sobe em 0,15 s e some em cerca de 1 s, uma vez só.</summary>
        public static float Glow(int blast, float since)
        {
            float t = since - Blasts[blast].At;
            if (t <= 0f) return 0f;
            return Blasts[blast].Power * Smooth(t / 0.15f) * (1f - Smooth((t - 0.15f) / 0.95f));
        }

        /// <summary>O fogo que fica: a explosão desce até uma brasa firme e não some mais, sem nunca piscar.</summary>
        public static float Burn(int blast, float since)
        {
            float t = since - Blasts[blast].At;
            if (t <= 0f) return 0f;
            return Math.Max(Glow(blast, since), EmberShare * Blasts[blast].Power * Smooth(t / 0.15f));
        }

        /// <summary>0 na câmera de sempre, 1 no ponto mais perto dela.</summary>
        public static float Approach(float since) =>
            (0.8125f * Smooth((since - 3f) / 2.8f)) + (0.1875f * Smooth((since - 5.8f) / (EndAt - 5.8f)));

        public static float CameraSize(float since) => RestSize + (LastSize - RestSize) * Approach(since);

        /// <summary>O clarão da abertura dos créditos: começa cheio e se desfaz, sem repetir.</summary>
        public static float Flash(float sinceCredits) => 1f - Smooth(sinceCredits / FlashSeconds);

        static float Clamp01(float value) => value < 0f ? 0f : value > 1f ? 1f : value;

        static float Smooth(float value)
        {
            value = Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
