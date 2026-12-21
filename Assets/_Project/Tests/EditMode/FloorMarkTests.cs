using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>As marcas de perigo no chão cobrem muita área: com brilho alto, o bloom as deixa brancas e apaga os pés em volta.</summary>
    public class FloorMarkTests
    {
        [Test]
        public void WarningColorsStayBelowTheWhiteout(
            [Values("Estilo/AvisoEstilo", "ComandoAviso", "Aviso", "AvisoFogo", "Fogo")] string material)
        {
            var color = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materiais/" + material + ".mat").GetColor("_BaseColor");
            Assert.LessOrEqual(color.maxColorComponent, 1.25f, material);
        }
    }
}
