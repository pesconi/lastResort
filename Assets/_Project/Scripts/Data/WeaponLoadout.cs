using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.Data
{
    /// <summary>
    /// A arma na mão com tudo o que pesa sobre ela: para cada golpe da sequência, os números de partida (asset), com o corpo e com as
    /// melhorias da tentativa. É a única porta entre os dados e o golpe do jogador. Sem <see cref="WeaponData"/> a arma é a lâmina: um golpe,
    /// com os números do próprio asset do jogador, sem cópia nenhuma. O asset nunca é alterado; as cópias são deste objeto (<see cref="Dispose"/>).
    /// </summary>
    public sealed class WeaponLoadout : IDisposable
    {
        const float BladeEchoMargin = 0.6f;

        readonly PlayerTuning asset;
        WeaponData weapon;
        PlayerTuning[] bases;    // o asset com o golpe no lugar do ataque
        PlayerTuning[] bodies;   // + melhorias do corpo e vida de teste; nulo sem elas
        PlayerTuning[] current;  // + melhorias da tentativa; nulo antes da primeira conta
        IReadOnlyList<UpgradeModifier> body;
        int healthOverride;

        public WeaponLoadout(PlayerTuning asset, WeaponData weapon = null)
        {
            this.asset = asset;
            Take(weapon);
        }

        /// <summary>Quantos golpes a sequência tem.</summary>
        public int Count => bases.Length;
        public string Name => weapon != null ? weapon.displayName : Current(0).weaponName;
        /// <summary>A arma em uso; nulo = a lâmina dos ajustes do jogador.</summary>
        public WeaponData Weapon => weapon;
        public WeaponIcon Icon => weapon != null ? weapon.icon : WeaponIcon.Blade;
        /// <summary>O disco do golpe acompanha o alcance real de cada golpe (o da lâmina tem tamanho fixo na cena).</summary>
        public bool VisualFollowsStrike => weapon != null;
        public float EchoMargin => weapon != null ? weapon.echoMargin : BladeEchoMargin;
        public float SequenceGrace => weapon != null ? weapon.sequenceGrace : 0f;

        /// <summary>Tempo em que um aperto antecipado ainda conta.</summary>
        public float AttackBuffer(int strike) => weapon != null ? weapon.inputBuffer : Current(strike).inputBuffer;
        public string Clip(int strike) => weapon != null ? weapon.strikes[strike].clip : null;
        public bool LungeOnImpact(int strike) => weapon != null && weapon.strikes[strike].lungeOnImpact;
        /// <summary>Ponto da recuperação em que o golpe já emenda no seguinte; 1 no último (recuperação inteira).</summary>
        public float LinkAt(int strike) => weapon != null && strike + 1 < Count ? weapon.strikes[strike].linkAt : 1f;

        /// <summary>Ponto em que se passa a outra arma quando esta quebrou no golpe: o mesmo da emenda, também no último da sequência.</summary>
        public float BreakLinkAt(int strike) => weapon != null ? weapon.strikes[strike].linkAt : 1f;

        /// <summary>Números em uso no golpe: base, corpo e melhorias da tentativa.</summary>
        public PlayerTuning Current(int strike) => current != null ? current[strike] : Base(strike);
        /// <summary>Números de partida com o corpo, sem as melhorias da tentativa.</summary>
        public PlayerTuning Base(int strike) => bodies != null ? bodies[strike] : bases[strike];
        /// <summary>Números de partida sem o corpo.</summary>
        public PlayerTuning BaseWithoutBody(int strike) => bases[strike];

        /// <summary>Troca a arma e refaz as contas com o mesmo corpo. As melhorias da tentativa precisam ser aplicadas de novo.</summary>
        public void Take(WeaponData next)
        {
            Dispose();
            weapon = next != null && next.strikes.Length > 0 ? next : null;
            if (weapon == null) bases = new[] { asset };
            else
            {
                bases = new PlayerTuning[weapon.strikes.Length];
                for (int i = 0; i < bases.Length; i++)
                {
                    bases[i] = Object.Instantiate(asset);
                    bases[i].name = weapon.name + " " + (i + 1);
                    bases[i].weaponName = weapon.displayName;
                    bases[i].attack = weapon.strikes[i].attack;
                }
            }
            SetBody(body, healthOverride);
        }

        public void SetBody(IReadOnlyList<UpgradeModifier> modifiers, int health)
        {
            body = modifiers;
            healthOverride = health;
            Release(ref bodies);
            var first = UpgradeMath.ApplyBodyWithHealth(bases[0], body, healthOverride);
            if (first == null) return;
            bodies = new PlayerTuning[bases.Length];
            bodies[0] = first;
            for (int i = 1; i < bases.Length; i++) bodies[i] = UpgradeMath.ApplyBodyWithHealth(bases[i], body, healthOverride);
        }

        /// <summary>As melhorias valem sobre cada golpe da sequência, do mesmo jeito que sobre o golpe único da lâmina.</summary>
        public void SetUpgrades(IReadOnlyList<UpgradeData> upgrades)
        {
            Release(ref current);
            var made = new PlayerTuning[bases.Length];
            for (int i = 0; i < made.Length; i++) made[i] = UpgradeMath.Apply(Base(i), upgrades);
            current = made;
        }

        public void Dispose()
        {
            Release(ref current);
            Release(ref bodies);
            if (weapon != null) Release(ref bases);
        }

        static void Release(ref PlayerTuning[] copies)
        {
            if (copies == null) return;
            foreach (var copy in copies)
                if (Application.isPlaying) Object.Destroy(copy);
                else Object.DestroyImmediate(copy);
            copies = null;
        }
    }
}
