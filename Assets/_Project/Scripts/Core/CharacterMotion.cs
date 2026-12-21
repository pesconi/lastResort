namespace LastResort.Core
{
    /// <summary>O que o corpo está fazendo, na ordem de quem manda na pose (morte primeiro).</summary>
    public enum CharacterAct { Idle, Move, Hesitate, Strike, Dodge, Hurt, Dead }

    /// <summary>Retrato do estado de um combatente num quadro, lido (nunca escrito) pela animação.</summary>
    public struct CharacterSnapshot
    {
        public bool dead, staggered, dodging, hesitating;
        public AttackPhase phase;
        public float phaseProgress, staggerProgress, dodgeProgress;
        /// <summary>Velocidade no chão, em m/s, já medida pelo deslocamento real.</summary>
        public float speed;
        /// <summary>Clipe do golpe em curso, quando a arma tem uma sequência; nulo = o golpe único do modelo.</summary>
        public string strikeClip;
        /// <summary>Final do nome dos clipes de corpo com a arma da mão (parado, correr, esquiva, dano); vazio = de mãos livres.</summary>
        public string carrySuffix;
    }

    /// <summary>
    /// Regras puras da ponte de animação (Arte A1): qual ação está em curso, em que ponto do clipe ela está e quão rápido a pose troca.
    /// O combate manda em todos os tempos; a animação só acompanha.
    /// </summary>
    public static class CharacterMotion
    {
        /// <summary>Abaixo disto (m/s) o corpo está parado.</summary>
        public const float MoveThreshold = 0.35f;

        public static CharacterAct Choose(in CharacterSnapshot s)
        {
            if (s.dead) return CharacterAct.Dead;
            if (s.staggered) return CharacterAct.Hurt;
            if (s.dodging) return CharacterAct.Dodge;
            if (s.phase != AttackPhase.Idle) return CharacterAct.Strike;
            if (s.speed > MoveThreshold) return CharacterAct.Move;
            return s.hesitating ? CharacterAct.Hesitate : CharacterAct.Idle;
        }

        /// <summary>Um gesto solto (pegar do chão, recusa) só cabe em quem está parado ou andando; o combate sempre o corta.</summary>
        public static bool AllowsGesture(CharacterAct act) => act == CharacterAct.Idle || act == CharacterAct.Move;

        /// <summary>Ponto do clipe (0 a 1) das ações cujo tempo vem do combate; as outras andam no próprio ritmo (0).</summary>
        public static float ClipTime(CharacterAct act, in CharacterSnapshot s) => act switch
        {
            CharacterAct.Strike => StrikeClipTime.Evaluate(s.phase, s.phaseProgress),
            CharacterAct.Hurt => Clamp01(s.staggerProgress),
            CharacterAct.Dodge => Clamp01(s.dodgeProgress),
            _ => 0f,
        };

        /// <summary>Mistura de entrada em segundos: curta no que responde a comando ou golpe, para a pose nunca parecer atrasada.</summary>
        public static float FadeSeconds(CharacterAct act) => act switch
        {
            CharacterAct.Strike => 0.05f,
            CharacterAct.Dodge => 0.03f,
            CharacterAct.Hurt => 0.04f,
            CharacterAct.Dead => 0.06f,
            _ => 0.12f,
        };

        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
