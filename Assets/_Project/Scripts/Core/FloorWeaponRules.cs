namespace LastResort.Core
{
    public enum FloorWeaponAct { None, Take, Refuse }

    /// <summary>
    /// O que acontece quando o jogador passa por uma arma no chão. Nada interrompe golpe, esquiva nem tranco; com uma arma simples na mão as
    /// outras ficam no chão, esperando; a arma travada recusa uma vez só, e duas recusas nunca saem coladas.
    /// </summary>
    public static class FloorWeaponRules
    {
        /// <param name="free">O jogador só anda ou está parado, sem outro gesto em curso.</param>
        /// <param name="handsBusy">Já está com uma arma do chão na mão.</param>
        /// <param name="sinceRefusal">Segundos desde a última recusa de qualquer arma.</param>
        public static FloorWeaponAct Decide(bool free, bool handsBusy, bool locked, bool refused, float distance, bool ahead,
            float takeRadius, float refuseRadius, float sinceRefusal, float refuseInterval)
        {
            if (!free || handsBusy) return FloorWeaponAct.None;
            if (!locked) return distance <= takeRadius ? FloorWeaponAct.Take : FloorWeaponAct.None;
            if (refused || sinceRefusal < refuseInterval || distance > refuseRadius) return FloorWeaponAct.None;
            // A mão só se estende para a frente; quase em cima dela, o lado não importa.
            return ahead || distance <= refuseRadius * 0.5f ? FloorWeaponAct.Refuse : FloorWeaponAct.None;
        }
    }
}
