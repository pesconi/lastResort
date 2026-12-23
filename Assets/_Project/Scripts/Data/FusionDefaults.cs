using System.Collections.Generic;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Etiquetas das melhorias e as 8 fusões como valores iniciais (fatia 4.3d). O editor grava isto nos assets só uma vez
    /// (<c>Etapa4_3d.CreateAssets</c>); depois o ajuste fino é nos assets, não aqui. Nenhum número de melhoria existente muda.
    /// </summary>
    public static class FusionDefaults
    {
        public struct FusionEntry
        {
            public string file, name;
            public FusionEffect effect;
            public string requiresA, requiresB;
        }

        /// <summary>As oito fusões: o efeito e as duas melhorias (nome do asset) que as liberam.</summary>
        public static readonly FusionEntry[] Fusions =
        {
            new FusionEntry { file = "FusaoCorrida", name = "Corrida", effect = FusionEffect.Corrida, requiresA = "PassoLeve", requiresB = "Reflexo" },
            new FusionEntry { file = "FusaoParede", name = "Contra a parede", effect = FusionEffect.Ariete, requiresA = "Impacto", requiresB = "Investida" },
            new FusionEntry { file = "FusaoArmadura", name = "Cicatriz", effect = FusionEffect.Armadura, requiresA = "CascoReforcado", requiresB = "Calo" },
            new FusionEntry { file = "FusaoLaminaFantasma", name = "Rastro fantasma", effect = FusionEffect.LaminaFantasma, requiresA = "PeleFantasma", requiresB = "DeslizeLongo" },
            new FusionEntry { file = "FusaoEco", name = "Eco", effect = FusionEffect.Eco, requiresA = "LaminaAfiada", requiresB = "GolpeLongo" },
            new FusionEntry { file = "FusaoCeifa", name = "Varredura", effect = FusionEffect.Ceifa, requiresA = "Alcance", requiresB = "ArcoLargo" },
            new FusionEntry { file = "FusaoCombo", name = "Combo", effect = FusionEffect.Combo, requiresA = "PreparoCurto", requiresB = "GolpeRapido" },
            new FusionEntry { file = "FusaoRevide", name = "Revide", effect = FusionEffect.Revide, requiresA = "GolpeLargo", requiresB = "Equilibrio" },
        };

        static UpgradeTag[] T(params UpgradeTag[] tags) => tags;
        const UpgradeTag S = UpgradeTag.Strike, M = UpgradeTag.Movement, D = UpgradeTag.Dodge, B = UpgradeTag.Body;

        /// <summary>Etiquetas de cada melhoria existente (nome do asset).</summary>
        public static readonly Dictionary<string, UpgradeTag[]> Tags = new Dictionary<string, UpgradeTag[]>
        {
            ["LaminaAfiada"] = T(S), ["PassoLeve"] = T(M), ["CascoReforcado"] = T(B), ["GolpeRapido"] = T(S), ["PreparoCurto"] = T(S),
            ["Reflexo"] = T(D), ["DeslizeLongo"] = T(D), ["PeleFantasma"] = T(D), ["Alcance"] = T(S), ["ArcoLargo"] = T(S),
            ["Impacto"] = T(S), ["Investida"] = T(M), ["Calo"] = T(B), ["Equilibrio"] = T(B), ["GolpeLargo"] = T(S),
            ["Impulso"] = T(D), ["GolpeLongo"] = T(S),
            ["FuriaDeVidro"] = T(S, B), ["Pesado"] = T(S, M), ["Agil"] = T(M), ["SangueQuente"] = T(S, B), ["SemFolego"] = T(D),
            ["ArmaduraDeChumbo"] = T(B, M), ["MaoPesada"] = T(S), ["PeleFina"] = T(S, B), ["GolpeAmplo"] = T(S), ["Frenesi"] = T(M, D),
        };

        /// <summary>Instâncias soltas (sem asset) das fusões ligadas às melhorias de <paramref name="upgrades"/> pelo nome, para testes.</summary>
        public static List<UpgradeData> Build(IReadOnlyList<UpgradeData> upgrades, FusionTuning tuning = null)
        {
            var list = new List<UpgradeData>();
            foreach (var entry in Fusions)
            {
                var f = ScriptableObject.CreateInstance<UpgradeData>();
                f.name = entry.file;
                Fill(f, entry, Find(upgrades, entry.requiresA), Find(upgrades, entry.requiresB), tuning);
                list.Add(f);
            }
            return list;
        }

        /// <summary>Etiqueta as melhorias soltas pelo nome (testes).</summary>
        public static void ApplyTags(IReadOnlyList<UpgradeData> upgrades)
        {
            foreach (var u in upgrades)
                if (u != null && Tags.TryGetValue(u.name, out var tags)) u.tags = (UpgradeTag[])tags.Clone();
        }

        static UpgradeData Find(IReadOnlyList<UpgradeData> upgrades, string file)
        {
            foreach (var u in upgrades) if (u != null && u.name == file) return u;
            return null;
        }

        public static void Fill(UpgradeData target, in FusionEntry entry, UpgradeData a, UpgradeData b, FusionTuning tuning)
        {
            target.displayName = entry.name;
            target.isFusion = true;
            target.isPact = false;
            target.modifiers = new UpgradeModifier[0];
            target.extraLevels = new UpgradeLevelStep[0];
            target.fusionEffect = entry.effect;
            target.requires = new[] { a, b };
            target.fusionTuning = tuning;
            target.description = FusionInfo.Effect(entry.effect, tuning);
        }
    }
}
