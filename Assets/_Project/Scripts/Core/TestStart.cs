using System;
using System.IO;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Onde o atalho de teste começa a partida.</summary>
    public enum TestStartMode { Sector1, Sector2, Sector3, Final, Welder, NewEnemies, Boss2, Guard, Boss3, Boss1, Upgrades, Fusions, Art, Scenery, FinalMock, SceneryBoss, Scenery2, SceneryBoss2 }

    /// <summary>
    /// Atalho de TESTE (fatia 4.3), só com o argumento de linha de comando <c>-lr-teste setor1|setor2|setor3|final|soldador|inimigos|chefao1|chefao2|chefao3|guarda|melhorias|fusoes|arte|cenario|cenario-chefao1|cenario2|cenario-chefao2|maquete</c>: o jogo abre
    /// o menu, começa sozinho uma partida nova no setor pedido (ou direto no corredor do final) e dá vida de sobra
    /// para atravessar. Não existe no menu e não muda nenhum número de combate. Tudo vai para uma pasta própria
    /// (<c>teste/</c> dentro da pasta do jogo): o progresso e a medição reais nunca são lidos, gravados nem alterados.
    /// </summary>
    public static class TestStart
    {
        public const string Argument = "-lr-teste";
        public const string FolderName = "teste";
        /// <summary>Vida máxima do jogador no atalho (só ferramenta de teste).</summary>
        public const int Health = 400;
        /// <summary>Argumento que tira a vida de sobra (a vida do jogo, 100): para sentir a dificuldade real de um chefão.</summary>
        public const string NormalHealthArgument = "-lr-vida-normal";
        /// <summary>Junta as ferramentas da prova de arte (F1, F3, vitrine) a qualquer atalho: <c>-lr-teste chefao3 -lr-arte</c>. O visual novo já vale sem ele.</summary>
        public const string ArtArgument = "-lr-arte";
        /// <summary>Ferramentas da prova de arte pedidas junto de outro atalho.</summary>
        public static bool Art { get; private set; }
        /// <summary>Volta às formas cinza e à lâmina, só para comparar (custo de quadro, fumaças antigas). O jogador nunca usa.</summary>
        public const string OldLookArgument = "-lr-visual-antigo";
        public static bool OldLook { get; set; }

        /// <summary>Atalho sem vida extra (vida normal do jogo).</summary>
        public static bool NormalHealth { get; private set; }
        /// <summary>Vida que o jogador tem no atalho.</summary>
        public static int PlayerHealth => NormalHealth ? 100 : Health;

        /// <summary>Atalho <c>melhorias</c> (4.3c): na cápsula, abre esta quantidade de ofertas de melhoria seguidas, com pacto e dilema mais frequentes.</summary>
        public const int UpgradeBurstOffers = 10;
        public const float BurstPactChance = 0.5f, BurstDilemmaChance = 0.35f;
        public static bool UpgradeBurst => Active && (Mode == TestStartMode.Upgrades || Mode == TestStartMode.Fusions);
        /// <summary>Atalho <c>fusoes</c> (4.3d): como o <c>melhorias</c>, mas a tentativa já começa com as melhorias que liberam as 8 fusões (uma fusão nova a cada oferta) e sem pacto nem dilema.</summary>
        public static bool FusionTest => Active && Mode == TestStartMode.Fusions;

        /// <summary>O atalho está ligado nesta execução.</summary>
        public static bool Active { get; private set; }
        public static TestStartMode Mode { get; private set; }

        static bool pending;

        /// <summary>Lê o argumento e, se houver, aponta o jogo para a pasta própria antes de qualquer leitura de disco.</summary>
        public static bool Parse(string[] args, out TestStartMode mode)
        {
            mode = TestStartMode.Sector1;
            int at = Array.IndexOf(args, Argument);
            if (at < 0 || at + 1 >= args.Length) return false;
            switch (args[at + 1].ToLowerInvariant())
            {
                case "setor1": mode = TestStartMode.Sector1; return true;
                case "setor2": mode = TestStartMode.Sector2; return true;
                case "setor3": mode = TestStartMode.Sector3; return true;
                case "final": mode = TestStartMode.Final; return true;
                case "soldador": mode = TestStartMode.Welder; return true;
                case "inimigos": mode = TestStartMode.NewEnemies; return true;
                case "chefao1": mode = TestStartMode.Boss1; return true;
                case "chefao2": mode = TestStartMode.Boss2; return true;
                case "chefao3": mode = TestStartMode.Boss3; return true;
                case "guarda": mode = TestStartMode.Guard; return true;
                case "melhorias": mode = TestStartMode.Upgrades; return true;
                case "fusoes": mode = TestStartMode.Fusions; return true;
                case "arte": mode = TestStartMode.Art; return true;
                case "cenario": mode = TestStartMode.Scenery; return true;
                case "cenario-chefao1": mode = TestStartMode.SceneryBoss; return true;
                case "cenario2": mode = TestStartMode.Scenery2; return true;
                case "cenario-chefao2": mode = TestStartMode.SceneryBoss2; return true;
                case "maquete": mode = TestStartMode.FinalMock; return true;
                default: return false;
            }
        }

        /// <summary>Pasta própria do atalho dentro de <paramref name="gameFolder"/>.</summary>
        public static string FolderIn(string gameFolder) => Path.Combine(gameFolder, FolderName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Active = pending = NormalHealth = Art = OldLook = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            string[] args = Environment.GetCommandLineArgs();
            OldLook = Has(args, OldLookArgument);
            if (!Parse(args, out var mode)) return;
            Activate(mode, FolderIn(Application.persistentDataPath), Has(args, NormalHealthArgument), Has(args, ArtArgument));
        }

        /// <summary>O argumento está escrito inteiro (<c>-lr-arte-fotos</c> não conta como <c>-lr-arte</c>).</summary>
        public static bool Has(string[] args, string argument) => Array.IndexOf(args, argument) >= 0;

        /// <summary>Liga o atalho: pasta própria e partida pendente (a fumaça chama direto com uma pasta temporária).</summary>
        public static void Activate(TestStartMode mode, string folder, bool normalHealth = false, bool art = false)
        {
            Active = pending = true;
            NormalHealth = normalHealth;
            Art = art;
            Mode = mode;
            LastResort.Room.Persistence.FolderOverride = folder;
            Debug.Log("[TESTE] Atalho de teste: " + mode + " (pasta " + folder + ")");
        }

        /// <summary>O menu pergunta uma vez: há partida de teste para começar?</summary>
        public static bool TakePending()
        {
            bool was = pending;
            pending = false;
            return was;
        }

        /// <summary>O atalho começa direto no corredor do final (o de hoje ou o da maquete).</summary>
        public static bool StartsAtFinal => Mode == TestStartMode.Final || Mode == TestStartMode.FinalMock;

        /// <summary>O setor da partida de teste (1 a 3).</summary>
        public static int Sector => Mode switch { TestStartMode.Sector2 => 2, TestStartMode.Boss2 => 2, TestStartMode.Scenery2 => 2, TestStartMode.SceneryBoss2 => 2, TestStartMode.Sector3 => 3, TestStartMode.Boss3 => 3, TestStartMode.Final => 3, TestStartMode.FinalMock => 3, _ => 1 };
    }
}
