using System;

namespace LastResort.Core
{
    /// <summary>
    /// Quem entra nas ondas de um setor além da sala original (4.4): é dado do setor, não código por inimigo.
    /// Um setor sem <see cref="active"/> mantém o sorteio antigo, byte a byte.
    /// </summary>
    [Serializable]
    public struct WaveMix
    {
        public bool active;
        /// <summary>Os perseguidores da sala viram vagas livres para Escudeiro, Corredor (bando) e Atirador.</summary>
        public bool replaceChasers;
        /// <summary>Os aríetes da sala viram Escudeiros (mesma vaga).</summary>
        public bool replaceRams;
        public int shieldMaxPerWave;
        public float shieldChance;
        /// <summary>Bandos de Corredor por onda; cada bando conta como <see cref="SwarmSlots"/> vagas.</summary>
        public int swarmMaxPerWave;
        public float swarmChance;
        public int swarmSizeMin;
        public int swarmSizeMax;
        /// <summary>Civil armado: primeira sala (índice) em que pode entrar, chance da sala e máximo por onda.</summary>
        public int civilianMinRoom;
        public float civilianRoomChance;
        public int civilianMaxPerWave;
        /// <summary>Os atiradores da sala viram perseguidores (setor 3: a decisão do dono não lista o Atirador).</summary>
        public bool replaceShooters;
        /// <summary>Guarda pesado (4.7): máximo por onda e chance de a onda ter um; ocupa a vaga de um perseguidor.</summary>
        public int guardMaxPerWave;
        public float guardChance;

        public const int SwarmSlots = 2;

        /// <summary>Só o atalho de teste (<c>-lr-teste inimigos</c>): bando de 5 e um Escudeiro por onda.</summary>
        public static WaveMix TestRoom => new WaveMix
        {
            active = true, replaceChasers = true, replaceRams = true,
            shieldMaxPerWave = 1, shieldChance = 1f, swarmMaxPerWave = 1, swarmChance = 1f, swarmSizeMin = 5, swarmSizeMax = 5,
            civilianMinRoom = 0, civilianRoomChance = 1f, civilianMaxPerWave = 1,
        };

        /// <summary>O setor troca papéis em toda sala (o planejador monta a onda 1 inteira).</summary>
        public bool AlwaysTakesOver => active && (replaceChasers || replaceRams || replaceShooters || guardMaxPerWave > 0);
    }
}
