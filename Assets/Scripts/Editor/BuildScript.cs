using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Creates the WebGL build in /Build/WebGL.
    /// Menu:  Slot Game > Build WebGL
    /// CLI:   Unity.exe -batchmode -quit -projectPath . -buildTarget WebGL
    ///                  -executeMethod SlotGame.EditorTools.BuildScript.BuildWebGL -logFile build.log
    /// </summary>
    public static class BuildScript
    {
        private const string OutputFolder = "Build/WebGL";

        [MenuItem("Slot Game/Build WebGL")]
        public static void BuildWebGL()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            // Compression off = the build runs from any plain web server with no extra headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool succeeded = report.summary.result == BuildResult.Succeeded;

            Debug.Log(succeeded
                ? $"WebGL build finished: {OutputFolder} ({report.summary.totalSize / (1024 * 1024)} MB)"
                : $"WebGL build FAILED: {report.summary.result}");

            // Some Unity versions ignore the setting above (for example when a build profile overrides it).
            // Warn loudly if compressed files were produced, so it is noticed before committing.
            if (succeeded && Directory.GetFiles(OutputFolder, "*.br", SearchOption.AllDirectories).Length > 0)
                Debug.LogWarning("The build contains .br (Brotli) files. Run 'python serve.py' from the repo root to test it, " +
                                 "or turn compression off in the Web build settings and rebuild.");

            // In CLI mode, tell the shell whether it worked (0 = success).
            if (Application.isBatchMode)
                EditorApplication.Exit(succeeded ? 0 : 1);
        }
    }
}