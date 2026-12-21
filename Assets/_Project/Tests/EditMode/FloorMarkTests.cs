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

        /// <summary>A marca é cortada na beira do piso: o corte tem de ser do tamanho do piso da cena.</summary>
        [Test]
        public void StrikeMarkEndsAtTheFloorEdge()
        {
            var mark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materiais/Estilo/AvisoEstilo.mat");
            Assert.AreEqual("LastResort/MarcaChao", mark.shader.name);
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Scenes/Setor1.unity");
            try
            {
                Transform floor = null;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Chao") floor = t;
                Assert.IsNotNull(floor);
                Assert.AreEqual(mark.GetFloat("_Metade"), floor.lossyScale.x * 0.5f, 0.001f);
                Assert.AreEqual(mark.GetFloat("_Metade"), floor.lossyScale.z * 0.5f, 0.001f);
                Assert.AreEqual(0f, floor.position.x, 0.001f);
                Assert.AreEqual(0f, floor.position.z, 0.001f);
            }
            finally { UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
