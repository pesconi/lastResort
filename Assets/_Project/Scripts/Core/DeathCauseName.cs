namespace LastResort.Core
{
    /// <summary>
    /// Nome legível de quem matou o jogador: o nome do objeto do inimigo traz o prefixo do molde ("Molde Escudeiro") e a onda
    /// ("(onda 2)", "(Clone)"); a medição guarda só o nome do inimigo.
    /// </summary>
    public static class DeathCauseName
    {
        public static string Clean(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "desconhecido";
            string name = raw.Trim();
            const string Prefix = "Molde ";
            if (name.StartsWith(Prefix, System.StringComparison.Ordinal)) name = name.Substring(Prefix.Length);
            int paren = name.IndexOf('(');
            if (paren > 0) name = name.Substring(0, paren);
            name = name.Trim();
            return name.Length == 0 ? "desconhecido" : name;
        }
    }
}
