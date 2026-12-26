using System;

namespace LastResort.EditorTools
{
    /// <summary>
    /// O cenário de cada sala do setor 1, por dados. As peças ficam exatamente sobre os blocos de colisão da sala; os objetos soltos
    /// não têm colisão, por isso são baixos e ficam em cantos ou junto de paredes, cada sala com os seus (pedido do dono em 2026-12-24).
    /// </summary>
    public static partial class SalaTeste
    {
        sealed class Room
        {
            public int Index;
            public string Title;
            public (string model, float x, float z, float turn)[] Pieces = Array.Empty<(string, float, float, float)>();
            public (string model, float x, float z, float turn)[] Loose = Array.Empty<(string, float, float, float)>();
            /// <summary>Metade dos focos e todas as lâmpadas de parede em âmbar, para as salas de peças quase só azuis.</summary>
            public bool Warm;
            /// <summary>Quanto dos focos do teto: abaixo de 1 onde poucas peças seguram a luz.</summary>
            public float Level = 1f;
            /// <summary>Força das luzes que lavam as paredes.</summary>
            public float Walls = 1f;
            /// <summary>Força do foco quente do canto do fundo.</summary>
            public float Corner = 1f;
            /// <summary>Peça pintada de ocre, como o contêiner aceito, no lugar do azul (-1 = nenhuma).</summary>
            public int Ochre = -1;
            /// <summary>Módulo rasgado na parede do norte (-1 = nenhum).</summary>
            public int TornWall = -1;
            /// <summary>Setor 2: um módulo de parede por letra, da esquerda para a direita, no norte e no leste.</summary>
            public string North = "", East = "";
            /// <summary>O que continua à mostra do desenho de hoje.</summary>
            public string[] Keep = Array.Empty<string>();
        }

        static readonly Room[] Rooms =
        {
            new Room { Index = 0, Title = "Cápsula inicial", TornWall = 1, Keep = new[] { "Capsula" } },
            new Room { Index = 1, Title = "Porão de carga",
                Pieces = new[] { ("S1_Pilar_A", -3.5f, 1.5f, 0f), ("S1_Pilar_B", 3.5f, -1.5f, 0f) },
                Loose = new[] { ("S1_Solto_Cinta", -6.9f, 5.6f, 35f), ("S1_Solto_Tabuas", 6.7f, -6.5f, 70f) } },
            new Room { Index = 2, Title = "Corredor de contêineres",
                Pieces = new[] { ("S1_Conteiner_Azul", 4f, 0.5f, 0f), ("S1_Conteiner_Ocre", -4f, 0.5f, 0f) },
                Loose = new[] { ("S1_Solto_Mangueira", 6.8f, -6.6f, 160f), ("S1_Solto_Pano", -7f, 6.7f, 15f) } },
            new Room { Index = 3, Title = "Doca", Ochre = 0,
                Pieces = new[] { ("S1_Caixa_Doca", -5f, -1f, 0f), ("S1_Caixa_Doca", 5f, 2f, 0f), ("S1_Caixote_Longo", 0f, 3f, 0f) },
                Loose = new[] { ("S1_Solto_Papeis", 6.9f, 5.8f, -25f), ("S1_Solto_Cinta", -6.7f, -6.7f, 200f) }, Warm = true },
            new Room { Index = 4, Title = "Esteira",
                Pieces = new[] { ("S1_Esteira", -5f, 1f, 0f), ("S1_Esteira", 5f, 1f, 0f) },
                Loose = new[] { ("S1_Solto_Pecas", -6.8f, 2.5f, 80f), ("S1_Solto_Chave", -5.4f, 2.2f, 130f) }, Warm = true },
            new Room { Index = 5, Title = "Pilha de carga", Ochre = 0, Pieces = new[] { ("S1_Pilha_Carga", 0f, 1.5f, 0f) }, Warm = true },
            new Room { Index = 6, Title = "Pátio de guindastes",
                Pieces = new[] { ("S1_Base_Guindaste", -3f, 3f, 0f), ("S1_Base_Guindaste", 3f, 3f, 0f) },
                Loose = new[] { ("S1_Solto_Corrente", 6.7f, 6.6f, 110f), ("S1_Solto_Luvas", -7f, -4.8f, -40f) } },
            new Room { Index = 7, Title = "Câmara fria", Ochre = 1,
                Pieces = new[] { ("S1_Camara_Fria", -4f, 2f, 0f), ("S1_Camara_Fria", 4f, 2f, 0f), ("S1_Camara_Fria", 0f, 0.5f, 0f) },
                Loose = new[] { ("S1_Solto_Gelo", 6.8f, 4.4f, 55f), ("S1_Solto_Cobertor", -6.7f, 6.5f, 20f) }, Warm = true },
            new Room { Index = 8, Title = "Linha de inspeção",
                Pieces = new[] { ("S1_Linha_Inspecao", 0f, 2.5f, 0f) },
                Loose = new[] { ("S1_Solto_Papeis", -6.8f, 1.8f, 140f), ("S1_Solto_Luvas", 7f, 6.9f, 75f) }, Warm = true },
            new Room { Index = 9, Title = "Depósito de lacres",
                Pieces = new[] { ("S1_Gaiola_Lacres", -4f, 4f, 0f), ("S1_Gaiola_Lacres", 4f, 4f, 0f) },
                Loose = new[] { ("S1_Solto_Lacres", -4.2f, 6.2f, 10f) } },
            new Room { Index = 10, Title = "Antecâmara", Ochre = 1,
                Pieces = new[] { ("S1_Coluna_Antecamara", -3f, 2f, 0f), ("S1_Coluna_Antecamara", 3f, 2f, 0f) }, Warm = true },
            new Room { Index = 11, Title = "Posto de segurança",
                Pieces = new[] { ("S1_Barricada", -5f, 1.5f, 0f), ("S1_Barricada", 5f, 1.5f, 0f) }, Keep = new[] { "Armadilhas" }, Level = 0.8f },
        };
    }
}
