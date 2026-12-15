using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace LastResort.EditorTools
{
    /// <summary>Etapa 0: cria a cena vazia com câmera isométrica fixa e confere que ela roda sem erros.</summary>
    public static class Etapa0
    {
        internal const string ScenePath = "Assets/Scenes/Vazia.unity";
        // Isométrica clássica: 30 graus de inclinação, 45 de giro, projeção ortográfica.
        const float Pitch = 30f, Yaw = 45f, OrthoSize = 8f, Distance = 30f;

        [MenuItem("LastResort/Criar cena vazia")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateIsometricCamera();
            CreateSun();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        /// <summary>Câmera isométrica fixa do jogo (usada também pela cena de combate).</summary>
        internal static Camera CreateIsometricCamera()
        {
            var camGo = new GameObject("Camera Isometrica");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = OrthoSize;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            camGo.transform.position = -camGo.transform.forward * Distance;
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        internal static Light CreateSun()
        {
            var lightGo = new GameObject("Luz Direcional");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            return light;
        }

        /// <summary>Roda em batch: abre a cena, entra em Play por alguns quadros e sai com código 1 se houver erro.</summary>
        public static void SmokeTest()
        {
            SmokeRunner.Run(ScenePath, "Etapa0", 30, null, errors =>
            {
                var cam = Camera.main;
                if (cam == null) errors.Add("Sem câmera principal");
                else if (!cam.orthographic) errors.Add("Câmera não é ortográfica");
                if (GraphicsSettings.currentRenderPipeline == null) errors.Add("URP não está ativo");
                else Debug.Log("[Etapa0] Pipeline: " + GraphicsSettings.currentRenderPipeline.name);
            });
        }
    }
}
