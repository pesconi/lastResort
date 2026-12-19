using System;
using System.Collections.Generic;

namespace LastResort.Core
{
    /// <summary>Quantos inimigos de cada tipo entram numa onda da sala.</summary>
    public readonly struct RoomWave
    {
        public readonly int chasers;
        public readonly int shooters;
        public readonly int rams;
        public readonly int welders;
        public RoomWave(int chasers, int shooters, int rams, int welders = 0)
        {
            this.chasers = chasers; this.shooters = shooters; this.rams = rams; this.welders = welders;
        }
        public int Total => chasers + shooters + rams + welders;
    }

    /// <summary>Números do planejador de ondas (vêm de <c>RoomWaveTuning</c>).</summary>
    [Serializable]
    public struct RoomWaveRules
    {
        public int minWaves;
        public int maxWaves;
        public int sparseMaxEnemies;
        public float[] waveScale;
        public float shooterBias;
        public int minWaveSize;
        public int maxPerWave;
        public int maxRamsPerWave;
        /// <summary>Soldador (3.7f): primeira sala (índice) em que pode entrar; 0 desliga.</summary>
        public int welderMinRoom;
        /// <summary>Chance de uma sala elegível ter Soldador (0 a 1).</summary>
        public float welderRoomChance;
        /// <summary>Só no atalho de teste: o Soldador entra em toda onda, a primeira também.</summary>
        public bool welderForced;

        public static RoomWaveRules Default => new RoomWaveRules
        {
            minWaves = 2, maxWaves = 3, sparseMaxEnemies = 3, waveScale = new[] { 0.8f, 1f },
            shooterBias = 0.15f, minWaveSize = 2, maxPerWave = 6, maxRamsPerWave = 1,
            welderMinRoom = 3, welderRoomChance = 0.5f,
        };
    }

    /// <summary>
    /// Fatia 3.7b: divide a sala de combate em 2 a 3 ondas com os pontos de inimigo que ela já tem. A onda 1 é a
    /// sala como é (mais 1 inimigo se ela for das mais vazias); as seguintes são sorteadas de forma determinista
    /// pela semente da tentativa e o número da sala, com mais atiradores que a sala original. Lógica pura para
    /// EditMode; quem cria os inimigos é <c>RoomWaves</c>.
    /// </summary>
    public static class RoomWavePlanner
    {
        /// <summary>Lista de ondas; vazia para sala sem inimigos de combate (cápsula, chefão).</summary>
        public static List<RoomWave> Plan(int chasers, int shooters, int rams, int seed, int roomIndex, RoomWaveRules rules,
            bool welderAllowed = false)
        {
            var waves = new List<RoomWave>();
            int baseTotal = chasers + shooters + rams;
            if (baseTotal <= 0) return waves;

            var rng = new Random(unchecked(seed * 7919 + roomIndex * 104729 + 13));
            int count = rules.minWaves + (rules.maxWaves > rules.minWaves ? rng.Next(0, rules.maxWaves - rules.minWaves + 1) : 0);
            count = Math.Max(count, 1);

            // Onda 1: a sala como existe; a sala mais vazia ganha +1 (atirador se faltar, senão perseguidor).
            int c = chasers, s = shooters;
            if (baseTotal <= rules.sparseMaxEnemies)
            {
                if (c >= s) s++; else c++;
            }
            waves.Add(new RoomWave(c, s, rams));

            float ramShare = (float)rams / baseTotal;
            int light = chasers + shooters;
            float shooterShare = light > 0 ? (float)shooters / light : 0.5f;
            for (int k = 1; k < count; k++)
            {
                float scale = rules.waveScale != null && rules.waveScale.Length > 0
                    ? rules.waveScale[Math.Min(k - 1, rules.waveScale.Length - 1)] : 1f;
                int total = (int)Math.Round(baseTotal * scale, MidpointRounding.AwayFromZero);
                total = Math.Min(Math.Max(total, rules.minWaveSize), Math.Max(rules.maxPerWave, rules.minWaveSize));
                int r = Math.Min(rules.maxRamsPerWave, (int)Math.Round(total * ramShare, MidpointRounding.AwayFromZero));
                int rest = total - r;
                int sh = (int)Math.Round(rest * Math.Min(1f, shooterShare + rules.shooterBias), MidpointRounding.AwayFromZero);
                waves.Add(new RoomWave(rest - sh, sh, r));
            }
            if (welderAllowed) AddWelders(waves, seed, roomIndex, rules);
            return waves;
        }

        /// <summary>
        /// Soldador: nas salas elegíveis, no máximo 1 por onda, a partir da segunda (a forçada de teste, em todas). Ocupa
        /// a vaga de um perseguidor ou atirador, então o total da onda não muda. Sorteio próprio: o das ondas não se mexe.
        /// </summary>
        static void AddWelders(List<RoomWave> waves, int seed, int roomIndex, RoomWaveRules rules)
        {
            if (!rules.welderForced)
            {
                if (rules.welderMinRoom <= 0 || roomIndex < rules.welderMinRoom) return;
                var rng = new Random(unchecked(seed * 6007 + roomIndex * 31337 + 71));
                if (rng.NextDouble() >= rules.welderRoomChance) return;
            }
            for (int k = rules.welderForced ? 0 : 1; k < waves.Count; k++)
            {
                var w = waves[k];
                if (w.chasers + w.shooters < 2) continue; // a onda não pode ficar só com ele
                bool fromChaser = w.chasers >= w.shooters;
                waves[k] = new RoomWave(w.chasers - (fromChaser ? 1 : 0), w.shooters - (fromChaser ? 0 : 1), w.rams, 1);
            }
        }
    }
}
