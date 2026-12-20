using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Regras de desbloqueio das fusões e o texto delas (fatia 4.3d). Lógica pura: uma fusão libera quando as duas melhorias que
    /// ela pede (<see cref="UpgradeData.requires"/>) foram pegas, em qualquer nível; nunca se repete na tentativa.
    /// </summary>
    public static class FusionInfo
    {
        static readonly CultureInfo Pt = CultureInfo.GetCultureInfo("pt-BR");

        public static bool IsOwned(UpgradeData fusion, IReadOnlyList<UpgradePick> taken)
        {
            if (taken != null) foreach (var p in taken) if (p.data == fusion) return true;
            return false;
        }

        /// <summary>As duas melhorias que a fusão pede foram pegas (a fusão em si pode já ter sido pega ou não).</summary>
        public static bool RequirementsMet(UpgradeData fusion, IReadOnlyList<UpgradePick> taken)
        {
            if (fusion == null || !fusion.isFusion || fusion.requires == null || fusion.requires.Length == 0) return false;
            foreach (var need in fusion.requires)
            {
                if (need == null) return false;
                bool has = false;
                if (taken != null) foreach (var p in taken) if (p.data == need) { has = true; break; }
                if (!has) return false;
            }
            return true;
        }

        /// <summary>As fusões liberadas e ainda não pegas, na ordem do catálogo.</summary>
        public static List<UpgradeData> Pending(IReadOnlyList<UpgradeData> fusions, IReadOnlyList<UpgradePick> taken)
        {
            var list = new List<UpgradeData>();
            if (fusions == null) return list;
            foreach (var f in fusions)
                if (f != null && !list.Contains(f) && RequirementsMet(f, taken) && !IsOwned(f, taken)) list.Add(f);
            return list;
        }

        /// <summary>Esta fusão está valendo na tentativa (foi pega).</summary>
        public static bool Has(IReadOnlyList<UpgradeData> upgrades, FusionEffect effect)
        {
            if (upgrades == null) return false;
            foreach (var u in upgrades) if (u != null && u.isFusion && u.fusionEffect == effect) return true;
            return false;
        }

        /// <summary>"Passo leve + Reflexo": as duas melhorias que liberam a fusão.</summary>
        public static string Requirement(UpgradeData fusion)
        {
            if (fusion == null || fusion.requires == null) return "";
            var names = new List<string>();
            foreach (var r in fusion.requires) if (r != null) names.Add(r.displayName);
            return string.Join(" + ", names);
        }

        /// <summary>As etiquetas das duas melhorias pedidas, escritas ("GOLPE + ESQUIVA").</summary>
        public static string TagLine(UpgradeData fusion)
        {
            var tags = new List<UpgradeTag>();
            if (fusion != null && fusion.requires != null)
                foreach (var r in fusion.requires) if (r != null && r.tags != null) tags.AddRange(r.tags);
            return UpgradeTags.Join(tags);
        }

        static string Pct(float fraction) => Mathf.RoundToInt(fraction * 100f).ToString(Pt) + "%";
        static string Sec(float seconds) => seconds.ToString("0.0#", Pt) + " s";
        static string Meters(float meters) => meters.ToString("0.0#", Pt) + " m";

        /// <summary>O que a fusão faz, em uma frase com os números do asset.</summary>
        public static string Effect(FusionEffect effect, FusionTuning t)
        {
            t = t != null ? t : FusionTuning.Default;
            switch (effect)
            {
                case FusionEffect.Corrida: return "Depois de esquivar, o próximo golpe causa +" + Pct(t.corridaBonus) + " de dano (por " + Sec(t.corridaWindow) + ").";
                case FusionEffect.Ariete: return "Inimigo empurrado contra a parede leva " + t.arieteDamage + " de dano.";
                case FusionEffect.Armadura: return "Depois de levar um golpe, recupera " + t.armaduraHeal + " de vida.";
                case FusionEffect.LaminaFantasma: return "A esquiva corta quem ela atravessa: " + t.fantasmaDamage + " de dano.";
                case FusionEffect.Eco: return "O golpe corta de novo ao fim, com " + Pct(t.ecoFraction) + " do dano.";
                case FusionEffect.Ceifa: return "Acertar " + t.ceifaMinHits + " ou mais inimigos num golpe recarrega a esquiva na hora.";
                case FusionEffect.Combo: return "Golpe que acerta recupera em " + Pct(t.comboRecoveryKept) + " do tempo.";
                case FusionEffect.Revide: return "Ao levar um golpe, uma onda de " + Meters(t.revideRadius) + " causa " + t.revideDamage + " de dano e empurra quem está em volta.";
            }
            return "";
        }
    }
}
