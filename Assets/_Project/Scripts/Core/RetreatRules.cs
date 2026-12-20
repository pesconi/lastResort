namespace LastResort.Core
{
    /// <summary>
    /// Quando um inimigo de longe (Atirador, Soldador) recua em vez de agir. Só recua quem enxerga o alvo: sem
    /// linha de visão (atrás de uma pilha) o recuo e a aproximação se anulavam na fronteira da distância mínima, e o
    /// inimigo ficava andando para lá e para cá sem nunca atacar.
    /// </summary>
    public static class RetreatRules
    {
        public static bool ShouldRetreat(float distance, float minDistance, bool seesTarget) =>
            seesTarget && distance < minDistance;
    }
}
