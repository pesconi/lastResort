using System;
using LastResort.Core;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>Desenho da arma no lugar dela na HUD.</summary>
    public enum WeaponIcon { Blade, Fist, Pipe }

    /// <summary>Um golpe da sequência de uma arma: o clipe, os números e onde ele emenda no seguinte.</summary>
    [Serializable]
    public struct WeaponStrike
    {
        [Tooltip("Nome do clipe (e do estado do Animator) deste golpe. Vazio: o estado \"golpe\".")]
        public string clip;
        public MeleeAttackData attack;
        [Tooltip("Fração da recuperação a partir da qual um novo ataque já emenda no golpe seguinte.")]
        [Range(0f, 1f)] public float linkAt;
        [Tooltip("O avanço acontece só na janela de impacto (o pé só anda ali no clipe); desligado, no preparo e no impacto.")]
        public bool lungeOnImpact;
    }

    /// <summary>
    /// Arma do jogador: golpes em sequência, cada um com clipe e números. Sem arma escolhida vale a lâmina dos <see cref="PlayerTuning"/>
    /// (um golpe só), pela mesma porta: ver <see cref="WeaponLoadout"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Arma", fileName = "Arma")]
    public sealed class WeaponData : ScriptableObject
    {
        [Tooltip("Nome no lugar da arma na HUD.")]
        public string displayName = "Arma";
        public WeaponIcon icon;
        public WeaponStrike[] strikes = Array.Empty<WeaponStrike>();
        [Tooltip("Quanto antes da emenda um aperto já conta (s).")]
        [Min(0f)] public float inputBuffer = 0.3f;
        [Tooltip("Tempo depois do fim de um golpe em que um novo ataque ainda continua a sequência (s).")]
        [Min(0f)] public float sequenceGrace = 0.2f;
        [Tooltip("Quanto a onda do segundo corte do Eco passa da borda do golpe (m).")]
        [Min(0f)] public float echoMargin = 0.1f;

        [Header("Arma simples, pega do chão")]
        [Tooltip("Golpes que acertam até quebrar (um golpe em vários inimigos conta um). Zero: não quebra.")]
        [Min(0)] public int hitsToBreak;
        [Tooltip("Peça do modelo do protagonista que aparece com esta arma na mão (nome do Renderer).")]
        public string heldPiece;
        [Tooltip("Final do nome dos clipes de parado, correr, esquiva e dano com esta arma na mão.")]
        public string clipSuffix;
        [Tooltip("Clipe de pegar do chão.")]
        public string pickClip;
    }
}
