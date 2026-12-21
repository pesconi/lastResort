namespace LastResort.Core
{
    /// <summary>Desgaste de uma arma simples: conta os golpes que acertaram e diz quando ela quebra. Zero golpes = não quebra nunca.</summary>
    public struct WeaponWear
    {
        public int Total { get; private set; }
        public int Left { get; private set; }
        public bool Breakable => Total > 0;
        public bool Broken => Breakable && Left <= 0;

        /// <summary>Arma nova; <paramref name="left"/> negativo = inteira, senão os golpes que ainda aguenta (vinda de outra sala).</summary>
        public static WeaponWear Of(int total, int left = -1)
        {
            if (total <= 0) return default;
            return new WeaponWear { Total = total, Left = left < 0 || left > total ? total : left };
        }

        /// <summary>Um golpe acertou (um ou mais alvos, tanto faz). Verdadeiro só no golpe que quebra.</summary>
        public bool Hit()
        {
            if (!Breakable || Left <= 0) return false;
            Left--;
            return Left == 0;
        }
    }
}
