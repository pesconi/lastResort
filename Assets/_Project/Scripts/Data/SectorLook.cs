using System;
using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// A cara do setor: outra cor de luz, de névoa e de superfície sobre a mesma casca de sala (4.5). Tudo é multiplicação ou
    /// mistura sobre o que a cena já tem; setor sem <see cref="enabled"/> fica como a cena foi montada (setor 1).
    /// </summary>
    [Serializable]
    public sealed class SectorLook
    {
        public bool enabled;
        [Tooltip("Luz ambiente e cor de fundo/névoa.")]
        public Color ambient = new Color(0.07f, 0.09f, 0.12f);
        public Color fog = new Color(0.07f, 0.09f, 0.12f);
        [Tooltip("As luzes de poça e a direcional vão desta fração até a cor abaixo (0 = como a cena, 1 = a cor inteira).")]
        public Color lightColor = Color.white;
        [Range(0f, 1f)] public float lightMix = 0.6f;
        [Tooltip("Multiplica faixas de luz, feixes e névoa (materiais sem iluminação, em HDR).")]
        public Color glowTint = Color.white;
        [Tooltip("Multiplica o chão, as paredes e as peças da casca.")]
        public Color surfaceTint = Color.white;
        [Header("Filtro (volume \"Visual\")")]
        [Tooltip("Filtro de cor e tom das sombras do pós-processamento: o mesmo filtro da bíblia, puxado para outra cor.")]
        public Color colorFilter = new Color(0.88f, 0.96f, 1.05f);
        public Color shadowTone = new Color(0.32f, 0.5f, 0.58f);
        [Range(-100f, 100f)] public float saturation = -30f;
    }
}
