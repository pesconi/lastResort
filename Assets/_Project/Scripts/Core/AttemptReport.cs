using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LastResort.Core
{
    /// <summary>Uma sala dentro do relatório de medição.</summary>
    [Serializable]
    public sealed class RoomReport
    {
        /// <summary>Posição na sequência da tentativa (0 = cápsula).</summary>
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
    }

    /// <summary>
    /// Relatório de medição de uma tentativa (fatia 3.5): salas, tempo, dano sofrido e causa da morte.
    /// Fica só no disco do jogador, uma linha JSON por tentativa; nada é enviado para fora.
    /// </summary>
    [Serializable]
    public sealed class AttemptReport
    {
        public const string Death = "morte";
        public const string SectorComplete = "setor completo";
        public const string Abandoned = "abandonou";

        /// <summary>Data e hora de início (ISO 8601, horário local).</summary>
        public string startedAt;
        public int seed;
        /// <summary>Salas sorteadas para a tentativa, contando a cápsula e o chefão.</summary>
        public int sequenceLength;
        /// <summary>Sala mais funda alcançada (índice na sequência).</summary>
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
