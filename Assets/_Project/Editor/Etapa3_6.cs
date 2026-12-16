using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Fatia 3.6: build para Windows 64 bits, para o teste com outra pessoa. A saída fica FORA do repositório
    /// (nunca commitar binários). Uso em batch: <c>-executeMethod LastResort.EditorTools.Etapa3_6.Build</c>
    /// (sem <c>-quit</c>; o método sai com 0 ou 1). Opcional: <c>-buildOutput C:/pasta/LastResort.exe</c>.
    /// </summary>
    public static class Etapa3_6
    {
        public const string DefaultOutput = "C:/Projects/lastResort-builds/teste-3-6/LastResort.exe";

        [MenuItem("LastResort/Etapa 3.6 - Build Windows (teste)")]
        public static void Build()
        {
            var output = DefaultOutput;
            var args = Environment.GetCommandLineArgs();
            for (var i = 0; i < args.Length - 1; i++)
                if (args[i] == "-buildOutput") output = args[i + 1];

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0 || !scenes[0].EndsWith("Menu.unity"))
            {
                Debug.LogError("[Etapa3_6] A cena Menu precisa ser a primeira do build.");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[Etapa3_6] Build {summary.result}: {summary.outputPath}, {summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} erros, {summary.totalWarnings} avisos, {summary.totalTime.TotalSeconds:F0} s.");
            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
