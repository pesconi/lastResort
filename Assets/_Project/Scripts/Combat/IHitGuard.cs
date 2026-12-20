namespace LastResort.Combat
{
    /// <summary>Barra golpes antes de eles causarem dano (escudo).</summary>
    public interface IHitGuard
    {
        bool Blocks(in HitInfo hit);
    }
}
