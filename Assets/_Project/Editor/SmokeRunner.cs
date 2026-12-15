using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Teste de fumaça em batch: abre uma cena, entra em Play, roda alguns quadros, confere e sai do Editor
    /// com código 0 (sem erros) ou 1. Só vale o que acontece dentro do Play.
    /// </summary>
    public static class SmokeRunner
    {
        /// <param name="onFrame">Chamado a cada quadro de Play (1, 2, ...); pode registrar erros.</param>
        /// <param name="finalCheck">Chamado no último quadro; pode registrar erros.</param>
        /// <param name="minPlaySeconds">Tempo de jogo mínimo antes de encerrar (em batch os quadros são curtíssimos).</param>
        public static void Run(string scenePath, string tag, int frames, Action<int, List<string>> onFrame,
            Action<List<string>> finalCheck, float minPlaySeconds = 0f)
        {
            EditorSceneManager.OpenScene(scenePath);
            var errors = new List<string>();
            Application.logMessageReceived += (msg, stack, type) =>
            {
                // O Editor em batch lança na partida uma exceção do próprio índice de busca; não é do projeto.
                if (stack != null && stack.Contains("UnityEditor.Search.SearchInit")) return;
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.Add(type + ": " + msg);
            };
            int frame = 0;
            EditorApplication.playModeStateChanged += state =>
            {
                // Limpa ao sair do modo de edição: os Awake da cena rodam antes de EnteredPlayMode.
                if (state != PlayModeStateChange.ExitingEditMode) return;
                frame = 0;
                errors.Clear();
            };
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying) return;
                frame++;
                onFrame?.Invoke(frame, errors);
                if (frame < frames || Time.unscaledTime < minPlaySeconds) return;
                finalCheck?.Invoke(errors);
                Debug.Log("[" + tag + "] Erros: " + errors.Count);
                foreach (var e in errors) Debug.Log("[" + tag + "] " + e);
                EditorApplication.Exit(errors.Count == 0 ? 0 : 1);
            };
            EditorApplication.EnterPlaymode();
        }
    }
}
