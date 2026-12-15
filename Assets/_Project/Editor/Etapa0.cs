using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace LastResort.EditorTools
{
    /// <summary>Etapa 0: cria a cena vazia com câmera isométrica fixa e confere que ela roda sem erros.</summary>
    public static class Etapa0
    {
        const string ScenePath = "Assets/Scenes/Vazia.unity";
        // Isométrica clássica: 30 graus de inclinação, 45 de giro, projeção ortográfica.
        const float Pitch = 30f, Yaw = 45f, OrthoSize = 8f, Distance = 30f;

        [MenuItem("LastResort/Criar cena vazia")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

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

            var lightGo = new GameObject("Luz Direcional");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        /// <summary>Roda em batch: abre a cena, entra em Play por alguns quadros e sai com código 1 se houver erro.</summary>
        public static void SmokeTest()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var errors = new List<string>();
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (stack != null && stack.Contains("UnityEditor.Search.SearchInit")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.Add(type + ": " + msg);
            };
            // Só vale o que acontece dentro do Play: o Editor em batch lança uma exceção própria do índice
            // de busca (UnityEditor.Search.SearchInit) na partida, que não é do projeto e é ignorada.
            int frames = 0;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode) { frames = 0; errors.Clear(); }
            };
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;
                if (++frames < 30) return;
                var cam = Camera.main;
                if (cam == null) errors.Add("Sem câmera principal");
                else if (!cam.orthographic) errors.Add("Câmera não é ortográfica");
                if (GraphicsSettings.currentRenderPipeline == null) errors.Add("URP não está ativo");
                else Debug.Log("[Etapa0] Pipeline: " + GraphicsSettings.currentRenderPipeline.name);
                Debug.Log("[Etapa0] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[Etapa0] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            };
            EditorApplication.EnterPlaymode();
        }
    }
}
