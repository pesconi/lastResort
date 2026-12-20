using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// As 20 melhorias do setor 1 como valores iniciais. O editor cria um asset de cada uma em Dados/Melhorias só se
    /// ainda não existir; depois disso o ajuste fino é nos assets, não aqui.
    /// </summary>
    public static class UpgradeCatalogDefaults
    {
        public struct Entry
        {
            public string file, name, description;
            public UpgradeModifier[] modifiers;
            public bool pact;
        }

        /// <summary>
        /// Degraus dos níveis 2 e 3 das 17 melhorias comuns (4.3c): cada um soma por cima do anterior, com o mesmo número e a mesma
        /// operação do nível 1 e um valor menor (cerca de 70% e 50% do efeito do nível 1). Os pactos não têm nível.
        /// </summary>
        public static readonly (string file, float level2, float level3)[] LevelSteps =
        {
            ("LaminaAfiada", 1.15f, 1.12f), ("PassoLeve", 1.08f, 1.06f), ("CascoReforcado", 20f, 15f),
            ("GolpeRapido", 0.82f, 0.88f), ("PreparoCurto", 0.8f, 0.88f), ("Reflexo", 0.8f, 0.88f),
            ("DeslizeLongo", 1.15f, 1.1f), ("PeleFantasma", 0.06f, 0.04f), ("Alcance", 0.2f, 0.15f),
            ("ArcoLargo", 25f, 15f), ("Impacto", 1.3f, 1.2f), ("Investida", 0.35f, 0.25f),
            ("Calo", 0.2f, 0.15f), ("Equilibrio", 0.7f, 0.8f), ("GolpeLargo", 0.15f, 0.1f),
            ("Impulso", 1.12f, 1.08f), ("GolpeLongo", 1.2f, 1.12f),
        };

        /// <summary>Os degraus 2 e 3 de uma melhoria (vazio para pacto ou para quem não está na tabela).</summary>
        public static UpgradeLevelStep[] StepsFor(in Entry entry)
        {
            if (entry.pact || entry.modifiers.Length != 1) return new UpgradeLevelStep[0];
            foreach (var (file, l2, l3) in LevelSteps)
            {
                if (file != entry.file) continue;
                var m = entry.modifiers[0];
                return new[]
                {
                    new UpgradeLevelStep { modifiers = new[] { new UpgradeModifier(m.stat, m.operation, l2) } },
                    new UpgradeLevelStep { modifiers = new[] { new UpgradeModifier(m.stat, m.operation, l3) } },
                };
            }
            return new UpgradeLevelStep[0];
        }

        static UpgradeModifier Mul(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Multiply, v);
        static UpgradeModifier Add(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Add, v);

        static Entry E(string file, string name, string description, params UpgradeModifier[] modifiers) =>
            new Entry { file = file, name = name, description = description, modifiers = modifiers };

        static Entry Pact(string file, string name, string description, params UpgradeModifier[] modifiers) =>
            new Entry { file = file, name = name, description = description, modifiers = modifiers, pact = true };

        public static readonly Entry[] Entries =
        {
            E("LaminaAfiada", "Lâmina afiada", "Golpe com 20% mais dano.", Mul(UpgradeStat.Damage, 1.2f)),
            E("PassoLeve", "Passo leve", "Anda 12% mais rápido.", Mul(UpgradeStat.MoveSpeed, 1.12f)),
            E("CascoReforcado", "Casco reforçado", "+25 de vida máxima (e de vida agora).", Add(UpgradeStat.MaxHealth, 25f)),
            E("GolpeRapido", "Recolher rápido", "Recupera do golpe 25% mais cedo.", Mul(UpgradeStat.AttackRecovery, 0.75f)),
            E("PreparoCurto", "Preparo curto", "O golpe sai 30% mais rápido.", Mul(UpgradeStat.AttackWindup, 0.7f)),
            E("Reflexo", "Reflexo", "Esquiva recarrega 30% mais rápido.", Mul(UpgradeStat.DodgeCooldown, 0.7f)),
            E("DeslizeLongo", "Deslize longo", "Esquiva dura 25% mais (vai mais longe).", Mul(UpgradeStat.DodgeDuration, 1.25f)),
            E("PeleFantasma", "Pele de fantasma", "Fica intocável por mais tempo na esquiva.", Add(UpgradeStat.DodgeInvulnerable, 0.08f)),
            E("Alcance", "Braço comprido", "Golpe alcança 0,3 m mais longe.", Add(UpgradeStat.Reach, 0.3f)),
            E("ArcoLargo", "Arco largo", "Golpe cobre um arco 40° mais aberto.", Add(UpgradeStat.ArcDegrees, 40f)),
            E("Impacto", "Impacto", "Golpe empurra 50% mais longe.", Mul(UpgradeStat.Knockback, 1.5f)),
            E("Investida", "Investida", "Avança 0,5 m a mais ao golpear.", Add(UpgradeStat.Lunge, 0.5f)),
            E("Calo", "Calo", "Fica intocável 0,3 s a mais depois de levar um golpe.", Add(UpgradeStat.InvulnerableAfterHit, 0.3f)),
            E("Equilibrio", "Equilíbrio", "Fica atordoado metade do tempo ao levar golpe.", Mul(UpgradeStat.StaggerTime, 0.5f)),
            E("GolpeLargo", "Golpe largo", "Área do golpe 0,25 m mais larga.", Add(UpgradeStat.Radius, 0.25f)),
            Pact("FuriaDeVidro", "Fúria de vidro", "+45% de dano, mas −20 de vida máxima.",
                Mul(UpgradeStat.Damage, 1.45f), Add(UpgradeStat.MaxHealth, -20f)),
            Pact("Pesado", "Pesado", "+30% de dano, mas anda 10% mais devagar.",
                Mul(UpgradeStat.Damage, 1.3f), Mul(UpgradeStat.MoveSpeed, 0.9f)),
            Pact("Agil", "Ágil", "Anda 20% mais rápido, mas golpe com 10% menos dano.",
                Mul(UpgradeStat.MoveSpeed, 1.2f), Mul(UpgradeStat.Damage, 0.9f)),
            E("Impulso", "Impulso", "Esquiva 20% mais veloz.", Mul(UpgradeStat.DodgeSpeed, 1.2f)),
            E("GolpeLongo", "Golpe demorado", "O golpe fica ativo 40% mais tempo.", Mul(UpgradeStat.AttackActive, 1.4f)),

            // Pactos novos (4.3c): ganho grande, custo escrito na própria carta. Nenhum custo mata na hora.
            Pact("SangueQuente", "Sangue quente", "Golpe sai 35% mais rápido, mas −25 de vida máxima.",
                Mul(UpgradeStat.AttackWindup, 0.65f), Mul(UpgradeStat.AttackRecovery, 0.8f), Add(UpgradeStat.MaxHealth, -25f)),
            Pact("SemFolego", "Sem fôlego", "Esquiva recarrega pela metade do tempo, mas dura 20% menos.",
                Mul(UpgradeStat.DodgeCooldown, 0.5f), Mul(UpgradeStat.DodgeDuration, 0.8f)),
            Pact("ArmaduraDeChumbo", "Armadura de chumbo", "+40 de vida máxima, mas anda 15% mais devagar.",
                Add(UpgradeStat.MaxHealth, 40f), Mul(UpgradeStat.MoveSpeed, 0.85f)),
            Pact("MaoPesada", "Mão pesada", "+25% de dano e empurrão dobrado, mas o golpe demora 25% mais para sair.",
                Mul(UpgradeStat.Damage, 1.25f), Mul(UpgradeStat.Knockback, 2f), Mul(UpgradeStat.AttackWindup, 1.25f)),
            Pact("PeleFina", "Pele fina", "+35% de dano, mas fica intocável 0,25 s a menos depois de levar um golpe.",
                Mul(UpgradeStat.Damage, 1.35f), Add(UpgradeStat.InvulnerableAfterHit, -0.25f)),
            Pact("GolpeAmplo", "Golpe amplo", "Arco 80° mais aberto e 0,3 m a mais de área, mas recupera 30% mais devagar.",
                Add(UpgradeStat.ArcDegrees, 80f), Add(UpgradeStat.Radius, 0.3f), Mul(UpgradeStat.AttackRecovery, 1.3f)),
            Pact("Frenesi", "Frenesi", "Anda e esquiva 25% mais rápido, mas o atordoamento ao levar golpe dura o dobro.",
                Mul(UpgradeStat.MoveSpeed, 1.25f), Mul(UpgradeStat.DodgeSpeed, 1.25f), Mul(UpgradeStat.StaggerTime, 2f)),
        };

        /// <summary>Copia os valores iniciais para um asset de melhoria.</summary>
        public static void Fill(UpgradeData target, in Entry entry)
        {
            target.displayName = entry.name;
            target.description = entry.description;
            target.modifiers = (UpgradeModifier[])entry.modifiers.Clone();
            target.isPact = entry.pact;
            target.extraLevels = StepsFor(entry);
        }

        /// <summary>Instâncias soltas (sem asset) de todas as melhorias, para testes.</summary>
        public static List<UpgradeData> Build()
        {
            var list = new List<UpgradeData>();
            foreach (var entry in Entries)
            {
                var u = ScriptableObject.CreateInstance<UpgradeData>();
                u.name = entry.file;
                Fill(u, entry);
                list.Add(u);
            }
            return list;
        }
    }
}
