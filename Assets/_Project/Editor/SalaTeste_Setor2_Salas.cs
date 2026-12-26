namespace LastResort.EditorTools
{
    /// <summary>
    /// As doze salas do setor 2. As peças ficam exatamente sobre os blocos de colisão de <c>Etapa4_5.Specs</c>; os objetos soltos não têm
    /// colisor, mudam de sala para sala e cinco salas não têm nenhum. O bloco de brinquedo de hoje continua onde está.
    /// Paredes, um módulo de 3 m por letra: A vasos, B cortina azul, C varal, D cortina ocre.
    /// </summary>
    public static partial class SalaTeste
    {
        static readonly string[] Toy = { "Bloco de brinquedo" };

        static readonly Room[] Rooms2 =
        {
            Home(0, "Eclusa dos anéis", "BADBCAB", "DBACBDA",
                new[] { ("S2_BancoLongo", -7.6f, 0.5f, 270f), ("S2_BancoLongo", 7.6f, 0.5f, 90f), ("S2_Armario", -7.7f, 5.5f, 270f), ("S2_Armario", 7.7f, 5.5f, 90f) },
                new[] { ("S2_Sacola", -6.6f, -4.4f, 20f), ("S2_Sapatos2", 6.4f, 0.4f, 100f) }),
            Home(1, "Alojamento das fileiras", "BDBCDBD", "DBBDCBD",
                new[] { ("S2_BelicheA", -5.2f, 2.6f, 0f), ("S2_BelicheB", 5.2f, 2.6f, 0f), ("S2_BelicheB", 0f, 5.4f, 0f) },
                new[] { ("S2_Sapatos2", -4.3f, 1.2f, 15f), ("S2_PanoDobrado", 6.8f, -3.8f, 65f) }),
            Home(2, "Cabines de passagem", "DCBADCD", "BCDCABC",
                new[] { ("S2_Divisoria5", -2.3f, 1.8f, 90f), ("S2_Divisoria5", 2.3f, 1.8f, 90f), ("S2_Armario", -8f, 2f, 270f), ("S2_Armario", 8f, 2f, 90f) },
                null, Toy),
            Home(3, "Refeitório", "ACABACA", "CDACABD",
                new[] { ("S2_MesaRefeitorio", -4.6f, 3f, 0f), ("S2_MesaRefeitorio", 4.6f, 3f, 180f), ("S2_Banco", -4.6f, 1.6f, 0f), ("S2_Banco", 4.6f, 1.6f, 0f),
                    ("S2_Banco", -4.6f, 4.4f, 0f), ("S2_Banco", 4.6f, 4.4f, 0f) },
                new[] { ("S2_Canecas2", 6.9f, 1.3f, 40f) }, Toy),
            Home(4, "Hidroponia A", "ABDACBA", "CADBACB",
                new[] { ("S2_Floreira5B", -4.5f, 2.4f, 0f), ("S2_Floreira5C", 4.5f, 2.4f, 0f), ("S2_Haste", -4.5f, 2.4f, 0f), ("S2_Haste", 4.5f, 2.4f, 0f) },
                new[] { ("S2_Tapete", 5.6f, -2.6f, 8f), ("S2_Sapatos2", -4.6f, -1f, 25f) }),
            Home(5, "Estufa", "AACAABA", "ACAABAA",
                new[] { ("S2_Floreira4A", -5.2f, 1.6f, 0f), ("S2_Floreira4C", 5.2f, 1.6f, 0f), ("S2_Floreira4B", 0f, 4.4f, 0f),
                    ("S2_Haste4", -5.2f, 1.6f, 0f), ("S2_Haste4", 5.2f, 1.6f, 0f), ("S2_Haste4", 0f, 4.4f, 0f) },
                new[] { ("S2_Sacola", 6.8f, -4.4f, 200f) }),
            Home(6, "Cabines de tripulação", "CBDBDAC", "BDCBDCB",
                new[] { ("S2_Divisoria36", -4.5f, 2.4f, 90f), ("S2_Divisoria36", 4.5f, 2.4f, 90f), ("S2_Divisoria3", -6.9f, 5f, 0f), ("S2_Divisoria3", 6.9f, 5f, 0f),
                    ("S2_Cama", -8.3f, 2.2f, 270f), ("S2_Cama", 8.3f, 2.2f, 90f) },
                new[] { ("S2_Sapatos2", 6.9f, 1.2f, 80f) }, Toy),
            Home(7, "Anel do reator", "BBABDBB", "BABBDBA",
                new[] { ("S2_Reator", 0f, 3.2f, 0f) }, null),
            Home(8, "Casa de bombas", "CBADABC", "ABCBADB",
                new[] { ("S2_Coluna", -4.6f, 2.2f, 0f), ("S2_Coluna", 4.6f, 2.2f, 90f), ("S2_Coluna", -4.6f, 5.6f, 180f), ("S2_Coluna", 4.6f, 5.6f, 0f), ("S2_Poco", 0f, 3.8f, 0f) }, null),
            Home(9, "Berçário de mudas", "ADAACAD", "DAACADA",
                new[] { ("S2_Floreira52A", -6.2f, 3.2f, 90f), ("S2_Floreira52B", 6.2f, 3.2f, 90f), ("S2_Haste", -6.2f, 3.2f, 90f), ("S2_Haste", 6.2f, 3.2f, 90f), ("S2_Bancada", 0f, 5f, 0f) },
                null, Toy),
            Home(10, "Enfermaria", "BBCABBB", "BCBABCB",
                new[] { ("S2_Maca", -5.8f, 1.4f, 0f), ("S2_MacaB", -2f, 3.3f, 0f), ("S2_Maca", 2f, 5.2f, 0f), ("S2_BancadaMedica", 5.8f, 3f, 0f) },
                new[] { ("S2_PanoDobrado", -7.2f, -3.4f, 30f) }),
            Home(11, "Pátio dos anéis", "DACBCAD", "ACDBCDA",
                new[] { ("S2_Canteiro", -5f, 1.5f, 0f), ("S2_Canteiro", 5f, 1.5f, 90f) }, null),
        };

        /// <summary>Uma sala do setor 2: a luz é a mesma nas doze, medida na Hidroponia A.</summary>
        static Room Home(int index, string title, string north, string east, (string, float, float, float)[] pieces,
            (string, float, float, float)[] loose, string[] keep = null) => new Room
        {
            Index = index, Title = title, North = north, East = east, Pieces = pieces,
            Loose = loose ?? new (string, float, float, float)[0], Keep = keep ?? new string[0],
            Level = 0.78f, Walls = 2.6f, Corner = 0.35f,
        };
    }
}
