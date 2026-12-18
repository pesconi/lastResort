using System.Collections.Generic;

namespace LastResort.Data
{
    /// <summary>
    /// As 10 melhorias do corpo como valores iniciais (proposta da 4.1b; o dono pode trocar qualquer uma). O editor cria um asset
    /// de cada uma em Dados/Corpo só se ainda não existir; depois disso o ajuste fino é nos assets, não aqui.
    /// Textos no tom da bíblia: o corpo novo sai corrigido com o que o anterior aprendeu (sem fato novo).
    /// </summary>
    public static class BodyUpgradeDefaults
    {
        public struct Entry
        {
            public string file, id, name, description;
            public int[] costs;
            public UpgradeModifier[] modifiers;
        }

        static UpgradeModifier Mul(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Multiply, v);
        static UpgradeModifier Add(UpgradeStat s, float v) => new UpgradeModifier(s, UpgradeOperation.Add, v);

        static Entry E(string file, string id, string name, string description, int[] costs, params UpgradeModifier[] modifiers) =>
            new Entry { file = file, id = id, name = name, description = description, costs = costs, modifiers = modifiers };

        public static readonly Entry[] Entries =
        {
            E("CascoDeSerie", "casco", "Casco de série", "O corpo novo sai com a carcaça reforçada onde o anterior cedeu: +10 de vida máxima por nível.",
                new[] { 20, 40, 70 }, Add(UpgradeStat.MaxHealth, 10f)),
            E("ArticulacaoCalibrada", "articulacao", "Articulação calibrada", "As juntas voltam ao lugar mais rápido depois de um golpe: atordoamento 15% menor por nível.",
                new[] { 20, 40, 70 }, Mul(UpgradeStat.StaggerTime, 0.85f)),
            E("LaminaCalibrada", "lamina", "Lâmina calibrada", "O golpe sai ajustado com o que o anterior errou: +2 de dano por nível.",
                new[] { 30, 60, 100 }, Add(UpgradeStat.Damage, 2f)),
            E("ReflexoCorrigido", "reflexo", "Reflexo corrigido", "A esquiva recarrega 8% mais rápido por nível.",
                new[] { 25, 50, 80 }, Mul(UpgradeStat.DodgeCooldown, 0.92f)),
            E("PassoAjustado", "passo", "Passo ajustado", "Anda 4% mais rápido por nível.",
                new[] { 25, 50, 80 }, Mul(UpgradeStat.MoveSpeed, 1.04f)),
            E("PeleCurada", "pele", "Pele curada", "Fica intocável 0,08 s a mais depois de levar um golpe, por nível.",
                new[] { 30, 55, 90 }, Add(UpgradeStat.InvulnerableAfterHit, 0.08f)),
            E("ApoioDeGolpe", "apoio", "Apoio de golpe", "Recupera do golpe 6% mais cedo por nível.",
                new[] { 25, 50, 80 }, Mul(UpgradeStat.AttackRecovery, 0.94f)),
            E("OmbroReforcado", "ombro", "Ombro reforçado", "O golpe empurra 8% mais longe por nível.",
                new[] { 20, 40, 70 }, Mul(UpgradeStat.Knockback, 1.08f)),
            E("BracoDeSerie", "braco", "Braço de série", "O golpe alcança 0,1 m mais longe por nível.",
                new[] { 25, 45, 75 }, Add(UpgradeStat.Reach, 0.1f)),
            E("SensorDeEsquiva", "sensor", "Sensor de esquiva", "Fica intocável 0,015 s a mais na esquiva, por nível.",
                new[] { 35, 65, 100 }, Add(UpgradeStat.DodgeInvulnerable, 0.015f)),
        };

        public static void Fill(BodyUpgradeData target, in Entry entry)
        {
            target.id = entry.id;
            target.displayName = entry.name;
            target.description = entry.description;
            target.costs = (int[])entry.costs.Clone();
            target.modifiersPerLevel = (UpgradeModifier[])entry.modifiers.Clone();
        }

        /// <summary>Instâncias soltas (sem asset) de todas as melhorias, num catálogo, para testes.</summary>
        public static BodyCatalog BuildCatalog()
        {
            var catalog = UnityEngine.ScriptableObject.CreateInstance<BodyCatalog>();
            var list = new List<BodyUpgradeData>();
            foreach (var entry in Entries)
            {
                var data = UnityEngine.ScriptableObject.CreateInstance<BodyUpgradeData>();
                Fill(data, entry);
                list.Add(data);
            }
            catalog.upgrades = list.ToArray();
            return catalog;
        }
    }
}
