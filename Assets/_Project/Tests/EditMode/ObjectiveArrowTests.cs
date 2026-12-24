using System.Linq;
using LastResort.Room;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastResort.Tests
{
    /// <summary>As setas do chão da cápsula, na cena de verdade: o bico de cada uma e a ordem em que acendem levam à porta de saída.</summary>
    public class ObjectiveArrowTests
    {
        [Test]
        public void ChevronsPointAndLightUpTowardsTheExit()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Setor1.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var arrow = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Single(t => t.name == "Seta Objetivo");
                var capsule = UnityEditor.AssetDatabase.LoadAssetAtPath<LastResort.Data.SectorCatalog>("Assets/_Project/Dados/Setores/CatalogoSetores.asset").First.rooms[0];
                var exits = roots.SelectMany(r => r.GetComponentsInChildren<RoomExit>(true)).Concat(capsule.GetComponentsInChildren<RoomExit>(true)).ToArray();
                Assert.AreEqual(1, exits.Length, "uma porta de saída");
                Vector3 door = Flat(exits[0].transform.position);

                Assert.Greater(arrow.childCount, 1);
                float last = float.MaxValue;
                foreach (Transform chevron in arrow) // a ordem dos filhos é a ordem em que acendem
                {
                    float distance = Vector3.Distance(Flat(chevron.position), door);
                    Assert.Less(distance, last, "a luz corre rumo à porta");
                    last = distance;

                    var wings = chevron.GetComponentsInChildren<MeshFilter>(true);
                    Assert.AreEqual(2, wings.Length);
                    // Cada asa é uma barra ao longo do próprio X; o bico é onde as duas se encontram.
                    Vector3[] Ends(MeshFilter wing) => new[] { -0.5f, 0.5f }.Select(x => Flat(wing.transform.TransformPoint(x, 0f, 0f))).ToArray();
                    var pairs = from a in Ends(wings[0]) from b in Ends(wings[1]) orderby Vector3.Distance(a, b) select (a, b);
                    var (tipA, tipB) = pairs.First();
                    var (tailA, tailB) = pairs.Last();
                    Vector3 tip = (tipA + tipB) * 0.5f, tail = (tailA + tailB) * 0.5f;
                    Assert.Less(Vector3.Angle(tip - tail, door - tail), 15f, "o bico aponta para a porta");
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
