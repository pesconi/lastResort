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
        }

        static UpgradeModifier Mul(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Multiply, v);
        static UpgradeModifier Add(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Add, v);

        static Entry E(string file, string name, string description, params UpgradeModifier[] modifiers) =>
            new Entry { file = file, name = name, description = description, modifiers = modifiers };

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
            E("FuriaDeVidro", "Fúria de vidro", "+45% de dano, mas −20 de vida máxima.",
                Mul(UpgradeStat.Damage, 1.45f), Add(UpgradeStat.MaxHealth, -20f)),
            E("Pesado", "Pesado", "+30% de dano, mas anda 10% mais devagar.",
                Mul(UpgradeStat.Damage, 1.3f), Mul(UpgradeStat.MoveSpeed, 0.9f)),
            E("Agil", "Ágil", "Anda 20% mais rápido, mas golpe com 10% menos dano.",
                Mul(UpgradeStat.MoveSpeed, 1.2f), Mul(UpgradeStat.Damage, 0.9f)),
            E("Impulso", "Impulso", "Esquiva 20% mais veloz.", Mul(UpgradeStat.DodgeSpeed, 1.2f)),
            E("GolpeLongo", "Golpe demorado", "O golpe fica ativo 40% mais tempo.", Mul(UpgradeStat.AttackActive, 1.4f)),
        };

        /// <summary>Copia os valores iniciais para um asset de melhoria.</summary>
        public static void Fill(UpgradeData target, in Entry entry)
        {
            target.displayName = entry.name;
            target.description = entry.description;
            target.modifiers = (UpgradeModifier[])entry.modifiers.Clone();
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
