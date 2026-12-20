using System.Collections.Generic;
using LastResort.Core;
using LastResort.Data;
using UnityEngine;

namespace LastResort.Room
{
    /// <summary>
    /// A tentativa em andamento: o setor, a sequência sorteada de salas dele, em qual delas o jogador está e a vida que ele
    /// leva para a próxima. Vive entre recargas de cena (estático, como <see cref="RunStats"/>). Morrer
    /// começa uma tentativa nova, que volta à cápsula de impressão do primeiro setor.
    /// </summary>
    public static class RunState
    {
        /// <summary>Vida a levar para a próxima sala; negativo = vida cheia.</summary>
        public static int CarriedHealth { get; set; } = -1;
        /// <summary>Semente do setor atual (no primeiro, a da tentativa).</summary>
        public static int Seed { get; private set; }
        public static int[] Sequence { get; private set; }
        public static int Index { get; private set; }
        /// <summary>O setor em que a tentativa está (número e regras do sorteio).</summary>
        public static SectorPlan Plan { get; private set; }
        public static int Sector => Plan.Number;
        /// <summary>Quantas tentativas começaram desde que o jogo abriu.</summary>
        public static int Runs { get; private set; }

        static SectorPlan firstPlan;
        static int runSeed;
        static readonly UpgradeSelection upgrades = new UpgradeSelection();
        /// <summary>
        /// Melhorias escolhidas nesta tentativa, na ordem, uma entrada por carta (a repetida é o nível mais alto). Zeram quando
        /// uma tentativa nova começa. Passada a <c>ApplyUpgrades</c>, vale o nível e a qualidade de cada carta.
        /// </summary>
        public static UpgradeSelection Upgrades => upgrades;
        /// <summary>Quantas ofertas de melhoria a tentativa já abriu (a próxima é esta + 1).</summary>
        public static int OffersOpened { get; private set; }
        /// <summary>A última oferta da tentativa foi dilema (nunca dois seguidos).</summary>
        public static bool LastOfferWasDilemma { get; private set; }
        static readonly List<UpgradeData> offeredFusions = new List<UpgradeData>();
        /// <summary>As fusões que já apareceram numa oferta desta tentativa (a liberada é garantida só na primeira vez).</summary>
        public static IReadOnlyList<UpgradeData> OfferedFusions => offeredFusions;

        /// <summary>Guarda a carta escolhida; vale até o fim da tentativa.</summary>
        public static void AddPick(in UpgradePick pick) => upgrades.Add(pick);

        /// <summary>Guarda uma melhoria no próximo nível, qualidade comum (atalho para testes e ferramentas).</summary>
        public static void AddUpgrade(UpgradeData upgrade)
        {
            if (upgrade != null) upgrades.Add(new UpgradePick(upgrade, upgrades.LevelOf(upgrade) + 1));
        }

        /// <summary>Uma oferta foi aberta: conta para o dilema e para a semente do sorteio.</summary>
        public static void NoteOffer(bool dilemma, UpgradeData fusion = null)
        {
            OffersOpened++;
            LastOfferWasDilemma = dilemma;
            if (fusion != null && !offeredFusions.Contains(fusion)) offeredFusions.Add(fusion);
        }

        /// <summary>A tentativa venceu o último chefão e está no corredor do final (fatia 4.3).</summary>
        public static bool InFinal { get; private set; }

        /// <summary>Vai para o corredor do final, levando a vida que sobrou.</summary>
        public static void EnterFinal(int healthLeft)
        {
            InFinal = true;
            CarriedHealth = healthLeft;
        }

        public static bool HasRun => Sequence != null;
        public static int CurrentRoom => HasRun ? Sequence[Index] : SectorGenerator.Capsule;
        /// <summary>Setor e sala em que a tentativa está.</summary>
        public static CycleDepth Depth => new CycleDepth(Sector, Index);
        public static bool IsLastRoom => HasRun && Index >= Sequence.Length - 1;

        /// <summary>Volta ao estado de antes de qualquer tentativa (para testes).</summary>
        public static void ResetForTests() => ResetStatics();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Sequence = null;
            Index = 0;
            Seed = 0;
            Plan = firstPlan = default;
            runSeed = 0;
            Runs = 0;
            InFinal = false;
            CarriedHealth = -1;
            ClearUpgrades();
        }

        /// <summary>Larga a tentativa em curso (volta ao menu): a próxima cena do setor sorteia uma nova.</summary>
        public static void Abandon()
        {
            Sequence = null;
            InFinal = false;
            Index = 0;
            CarriedHealth = -1;
            ClearUpgrades();
        }

        static void ClearUpgrades()
        {
            upgrades.Clear();
            OffersOpened = 0;
            LastOfferWasDilemma = false;
            offeredFusions.Clear();
        }

        /// <summary>A sala atual é a do chefão.</summary>
        public static bool IsBossRoom => HasRun && Plan.HasBoss && CurrentRoom == Plan.BossRoom;

        /// <summary>Está na cápsula de impressão, onde toda tentativa começa.</summary>
        public static bool IsCapsule => HasRun && Index == 0 && Sector == firstPlan.Number;

        /// <summary>Tentativa nova a partir deste setor (o primeiro do ciclo), com vida cheia e sem melhorias.</summary>
        public static void NewRun(in SectorPlan first) => NewRun(first, Random.Range(0, int.MaxValue));

        /// <summary>Tentativa nova com uma semente escolhida (a mesma semente dá as mesmas sequências em todos os setores).</summary>
        public static void NewRun(in SectorPlan first, int seed)
        {
            firstPlan = first;
            InFinal = false;
            runSeed = seed;
            Draw(first, seed);
            CarriedHealth = -1;
            ClearUpgrades();
            Runs++;
        }

        /// <summary>A tentativa continua no setor seguinte: sorteia as salas dele e leva a vida e as melhorias.</summary>
        public static void EnterSector(in SectorPlan next, int healthLeft)
        {
            Draw(next, unchecked(runSeed * 31 + next.Number * 7919) & int.MaxValue);
            CarriedHealth = healthLeft;
        }

        static void Draw(in SectorPlan plan, int seed)
        {
            Plan = plan;
            Seed = seed;
            Sequence = SectorGenerator.Generate(seed, plan);
            Index = 0;
        }

        /// <summary>Reimpressão (morte ou fim do ciclo): tentativa nova, de volta à cápsula do primeiro setor.</summary>
        public static void Reprint() => NewRun(firstPlan);

        /// <summary>Passa para a sala seguinte do setor. Depois da última, começa outra tentativa.</summary>
        public static void Advance(int healthLeft)
        {
            if (!HasRun) return;
            if (IsLastRoom)
            {
                Reprint();
                return;
            }
            Index++;
            CarriedHealth = healthLeft;
        }
    }
}
