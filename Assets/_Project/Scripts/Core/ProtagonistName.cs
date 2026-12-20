namespace LastResort.Core
{
    /// <summary>
    /// O nome do protagonista, num lugar só. O dono ainda não decidiu o nome (2026-12-20): enquanto <see cref="Real"/> for
    /// nulo, toda fala que o diz mostra blocos no lugar das letras ("coberto pelo ruído"). Para pôr o nome de verdade,
    /// basta preencher <see cref="Real"/>; as falas usam o marcador <see cref="Token"/>.
    /// </summary>
    public static class ProtagonistName
    {
        /// <summary>Marcador do nome nos textos das falas.</summary>
        public const string Token = "{nome}";
        /// <summary>O nome real; nulo = ainda não existe.</summary>
        public static readonly string Real = null;
        /// <summary>Blocos que cobrem o nome enquanto ele não existe.</summary>
        public const string Covered = "■■■■■";

        public static bool IsCovered => string.IsNullOrEmpty(Real);

        /// <summary>O texto com o marcador trocado pelo nome (ou pelos blocos).</summary>
        public static string Fill(string text) => string.IsNullOrEmpty(text) ? text : text.Replace(Token, IsCovered ? Covered : Real);
    }
}
