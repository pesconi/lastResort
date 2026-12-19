namespace LastResort.Core
{
    /// <summary>Etapas do final trágico, na ordem em que acontecem.</summary>
    public enum FinalStage { Corridor, WifeMemory, Approach, Reveal, FinalMemory, Credits, Done }

    /// <summary>
    /// A sequência do final trágico como máquina de estados pura: corredor, memória da esposa, caminho até o botão,
    /// revelação (o filtro cai), memória final, créditos. Só anda para a frente, uma etapa por vez: uma chamada fora
    /// de hora devolve falso e não muda nada (o botão não dispara antes da memória da esposa, nada volta).
    /// </summary>
    public sealed class FinalSequence
    {
        public FinalStage Stage { get; private set; } = FinalStage.Corridor;

        /// <summary>O jogador chegou diante da esposa (toca a memória 21).</summary>
        public bool WifeReached() => Move(FinalStage.Corridor, FinalStage.WifeMemory);

        /// <summary>A memória 21 fechou: o caminho até o botão está livre.</summary>
        public bool WifeMemoryClosed() => Move(FinalStage.WifeMemory, FinalStage.Approach);

        /// <summary>O botão foi apertado: o filtro cai.</summary>
        public bool ButtonPressed() => Move(FinalStage.Approach, FinalStage.Reveal);

        /// <summary>A revelação acabou e a Voz se calou (vem a memória 22).</summary>
        public bool RevealFinished() => Move(FinalStage.Reveal, FinalStage.FinalMemory);

        /// <summary>A memória 22 fechou (começam os créditos).</summary>
        public bool FinalMemoryClosed() => Move(FinalStage.FinalMemory, FinalStage.Credits);

        /// <summary>Os créditos acabaram (volta ao menu).</summary>
        public bool CreditsFinished() => Move(FinalStage.Credits, FinalStage.Done);

        /// <summary>O filtro já caiu (a partir do botão).</summary>
        public bool FilterDown => Stage >= FinalStage.Reveal;

        /// <summary>O jogador pode andar e agir (não há memória nem revelação em curso).</summary>
        public bool PlayerFree => Stage == FinalStage.Corridor || Stage == FinalStage.Approach;

        /// <summary>Regra da cena: a esposa nunca pode ser atacada nem ferida.</summary>
        public static bool WifeCanBeHurt => false;

        bool Move(FinalStage from, FinalStage to)
        {
            if (Stage != from) return false;
            Stage = to;
            return true;
        }
    }
}
