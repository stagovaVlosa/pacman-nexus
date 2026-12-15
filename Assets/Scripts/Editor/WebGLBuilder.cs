using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Nexus.EditorTools
{
    /// <summary>
    /// Builds the game for the browser (GitHub Pages).
    /// Menu: Nexus/Build WebGL, or batch mode:
    ///   Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod Nexus.EditorTools.WebGLBuilder.Build
    /// Output goes to Builds/WebGL (ignored by git).
    /// </summary>
    public static class WebGLBuilder
    {
        const string OutputDir = "Builds/WebGL";

        [MenuItem("Nexus/Build WebGL")]
        public static void Build()
        {
            // GitHub Pages cannot send Content-Encoding headers, so compressed
            // files must decompress themselves in the browser.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;

            var scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });

            Debug.Log($"[WebGLBuilder] {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errors");
            if (Application.isBatchMode)
                EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
    }
}
