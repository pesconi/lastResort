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
        public readonly int shields;
        /// <summary>Bandos de Corredor (cada um com vários corpos, mas só <see cref="WaveMix.SwarmSlots"/> vagas).</summary>
        public readonly int swarms;
        public readonly int civilians;
        /// <summary>Guarda pesado (4.7).</summary>
        public readonly int guards;
        public RoomWave(int chasers, int shooters, int rams, int welders = 0, int shields = 0, int swarms = 0, int civilians = 0, int guards = 0)
        {
            this.guards = guards;
            this.chasers = chasers; this.shooters = shooters; this.rams = rams; this.welders = welders;
            this.shields = shields; this.swarms = swarms; this.civilians = civilians;
        }
        /// <summary>Vagas da onda: o bando conta como 2, o Civil ocupa a vaga de outro e entra aqui.</summary>
        public int Total => chasers + shooters + rams + welders + shields + swarms * WaveMix.SwarmSlots + civilians + guards;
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
            bool welderAllowed = false, WaveMix mix = default)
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
            // Setor com mistura: o total de cada onda é o mesmo; só mudam os papéis.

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
            if (mix.active) ApplyMix(waves, seed, roomIndex, mix, rules.maxPerWave);
            if (welderAllowed) AddWelders(waves, seed, roomIndex, rules);
            return waves;
        }

        /// <summary>
        /// Mistura do setor (4.4): troca papéis sem mudar o total de vagas da onda. Sorteio próprio, para o das ondas
        /// não se mexer. Os perseguidores viram Escudeiro, bando de Corredor (2 vagas) ou Atirador; os aríetes viram
        /// Escudeiro; o Civil ocupa a vaga de um perseguidor ou de um atirador (sempre sobra 1 atirador ou perseguidor).
        /// </summary>
        static bool CivilianRoomRoll(Random rng, int roomIndex, WaveMix mix) =>
            mix.civilianMaxPerWave > 0 && roomIndex >= mix.civilianMinRoom && rng.NextDouble() < mix.civilianRoomChance;

        /// <summary>
        /// Esta sala tem as ondas montadas só pelo planejador (a sala original não gera os inimigos)? Verdadeiro nos
        /// setores que trocam papéis e, nos outros, só na sala que sorteou Civil: as demais ficam como eram.
        /// </summary>
        public static bool TakesOver(WaveMix mix, int seed, int roomIndex) =>
            mix.active && (mix.AlwaysTakesOver
                || CivilianRoomRoll(new Random(unchecked(seed * 4001 + roomIndex * 7727 + 29)), roomIndex, mix));

        public static void ApplyMix(List<RoomWave> waves, int seed, int roomIndex, WaveMix mix, int maxPerWave = 6)
        {
            var rng = new Random(unchecked(seed * 4001 + roomIndex * 7727 + 29));
            bool civilRoom = CivilianRoomRoll(rng, roomIndex, mix);
            for (int k = 0; k < waves.Count; k++)
            {
                var w = waves[k];
                int c = w.chasers, s = w.shooters, r = w.rams, sh = 0, sw = 0, cv = 0, gd = 0;
                if (mix.replaceShooters) { c += s; s = 0; }
                if (mix.guardMaxPerWave > 0 && rng.NextDouble() < mix.guardChance)
                {
                    // Ocupa a vaga de um perseguidor, deixando ao menos um (o Perseguidor segue no setor).
                    while (gd < mix.guardMaxPerWave && c > 1) { c--; gd++; }
                }
                if (mix.replaceRams) { sh += r; r = 0; }
                if (mix.replaceChasers)
                {
                    int free = c; c = 0;
                    if (civilRoom) { cv = Math.Min(mix.civilianMaxPerWave, free); free -= cv; }
                    while (free > 0)
                    {
                        if (free >= WaveMix.SwarmSlots && sw < mix.swarmMaxPerWave && rng.NextDouble() < mix.swarmChance)
                        { sw++; free -= WaveMix.SwarmSlots; }
                        else if (sh < mix.shieldMaxPerWave && rng.NextDouble() < mix.shieldChance) { sh++; free--; }
                        else { s++; free--; }
                    }
                }
                if (civilRoom)
                {
                    while (cv < mix.civilianMaxPerWave && !mix.replaceChasers)
                    {
                        if (c > (mix.guardMaxPerWave > 0 ? 1 : 0)) c--; // setor com Guarda: sempre sobra um Perseguidor
                        else if (s > 1) s--;
                        else break;
                        cv++;
                    }
                }
                waves[k] = new RoomWave(c, s, r, 0, sh, sw, cv, gd);
            }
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
                waves[k] = new RoomWave(w.chasers - (fromChaser ? 1 : 0), w.shooters - (fromChaser ? 0 : 1), w.rams, 1,
                    w.shields, w.swarms, w.civilians, w.guards);
            }
        }
    }
}
