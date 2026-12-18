using System.IO;
using LastResort.Room;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Entrega 3.7e (faixas dos pilares). Capturas em batch (sem -quit): a primeira sala e a Porão de carga do Setor1,
    /// gravadas em <c>val/capturas-3-7e</c> (fora do repositório). A conferência automática está em <c>SectorRoomsTests</c>.
    /// </summary>
    public static class Etapa3_7e
    {
        public static void Capturas()
        {
            const int width = 1920, height = 1080;
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "val", "capturas-3-7e");
            Directory.CreateDirectory(dir);
            RenderTexture rt = null;
            Camera cam = null;
            int step = 0;
            float start = -1f;
            SmokeRunner.Run("Assets/Scenes/Setor1.unity", "Capturas3_7e", int.MaxValue, (frame, errors) =>
            {
                if (start < 0f) start = Time.unscaledTime;
                float t = Time.unscaledTime - start;
                if (cam == null)
                {
                    cam = Object.FindAnyObjectByType<Camera>();
                    rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    cam.targetTexture = rt;
                }
                if (step == 0 && t > 2.5f)
                {
                    Shoot(cam, rt, dir, "01_primeira_sala.png");
                    foreach (var l in Object.FindObjectsByType<RoomLayout>()) Object.Destroy(l.gameObject);
                    Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Etapa4_1.RoomsDir + "/Setor1/Sala_01.prefab"));
                    step++;
                }
                else if (step == 1 && t > 3.5f)
                {
                    Shoot(cam, rt, dir, "02_porao_de_carga.png");
                    cam.targetTexture = null;
                    rt.Release();
                    EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
                }
            }, null);
        }

        static void Shoot(Camera cam, RenderTexture rt, string dir, string file)
        {
            Canvas.ForceUpdateCanvases();
            cam.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
