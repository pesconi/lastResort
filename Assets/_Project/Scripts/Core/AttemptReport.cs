using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Uma carta da oferta de melhorias (fatia 4.3c).</summary>
    [Serializable]
    public sealed class OfferCardReport
    {
        public string name;
        /// <summary>Nível que a melhoria teria ao ser pega (1 a 3).</summary>
        public int level;
        /// <summary>"comum", "rara" ou "fraca".</summary>
        public string quality;
        public bool pact;
        /// <summary>Fusão (4.3d); linhas antigas ficam falsas.</summary>
        public bool fusion;
        public bool chosen;
    }

    /// <summary>Uma sala dentro do relatório de medição.</summary>
    [Serializable]
    public sealed class RoomReport
    {
        /// <summary>Setor da sala (fatia 4.1). Linhas antigas não têm o campo: use <see cref="Sector"/>.</summary>
        public int sector;
        /// <summary>Posição na sequência do setor (0 = entrada; no setor 1, a cápsula).</summary>
        public int index;
        public string room;
        public float seconds;
        public int damageTaken;
        public int hitsTaken;
        public bool cleared;
        /// <summary>Ondas planejadas para a sala (0 = sem ondas, como a cápsula e o chefão).</summary>
        public int waves;
        /// <summary>Melhoria escolhida ao limpar a sala (vazio se não houve escolha).</summary>
        public string upgrade;
        /// <summary>Nível e qualidade da carta escolhida (0 e vazio em linhas antigas, de antes da 4.3c).</summary>
        public int upgradeLevel;
        public string upgradeQuality;
        /// <summary>A escolha da sala foi um dilema (as 3 cartas eram pactos).</summary>
        public bool dilemma;
        /// <summary>O que foi oferecido ao limpar a sala, com a carta escolhida marcada (vazio em linhas antigas).</summary>
        public List<OfferCardReport> offers = new List<OfferCardReport>();

        /// <summary>Setor da sala; linha antiga, sem o campo, é do setor 1.</summary>
        public int Sector => Math.Max(1, sector);
    }

    /// <summary>
    /// Relatório de medição de uma tentativa (fatia 3.5): salas, tempo, dano sofrido e causa da morte.
    /// Fica só no disco do jogador, uma linha JSON por tentativa; nada é enviado para fora.
    /// </summary>
    [Serializable]
    public sealed class AttemptReport
    {
        public const string Death = "morte";
        /// <summary>Desfecho das versões em que vencer o setor 1 encerrava a partida (só em linhas antigas).</summary>
        public const string SectorComplete = "setor completo";
        /// <summary>Venceu o último setor.</summary>
        public const string CycleComplete = "ciclo completo";
        public const string Abandoned = "abandonou";

        /// <summary>Data e hora de início (ISO 8601, horário local).</summary>
        public string startedAt;
        public int seed;
        /// <summary>Setor mais fundo alcançado (0 em linhas antigas, que são do setor 1).</summary>
        public int deepestSector;
        /// <summary>Salas sorteadas nos setores alcançados, contando entradas e chefões.</summary>
        public int sequenceLength;
        /// <summary>Sala mais funda alcançada, dentro do setor mais fundo (índice na sequência dele).</summary>
        public int deepestRoom;
        public int roomsCleared;
        /// <summary>Tempo de relógio, telas de memória e de melhoria incluídas.</summary>
        public float realSeconds;
        /// <summary>Tempo de jogo (pausas de tela fora).</summary>
        public float playSeconds;
        public int damageTaken;
        public int hitsTaken;
        public string outcome;
        /// <summary>Quem deu o golpe final (vazio se não morreu).</summary>
        public string deathCause;
        /// <summary>Moeda do corpo ganha nesta tentativa (0 em linhas antigas).</summary>
        public int currencyEarned;
        /// <summary>Melhorias do corpo que a tentativa levava ao começar, ex.: "casco:2;reflexo:1" (vazio em linhas antigas).</summary>
        public string bodyLevels;
        /// <summary>Saldo da moeda ao fim da tentativa (0 em linhas antigas).</summary>
        public int currencyBalance;
        public List<RoomReport> rooms = new List<RoomReport>();

        public string ToJsonLine() => JsonUtility.ToJson(this, false);

        /// <summary>Acrescenta uma linha ao arquivo (cria a pasta). Devolve false sem lançar se o disco recusou.</summary>
        public bool AppendTo(string path)
        {
            try
            {
                string folder = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.AppendAllText(path, ToJsonLine() + "\n");
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
