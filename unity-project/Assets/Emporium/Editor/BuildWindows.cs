using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Emporium.Editor
{
    /// <summary>
    /// Сборка standalone-игры под Windows.
    /// Запуск: Unity -batchmode -quit -projectPath <path> -executeMethod Emporium.Editor.BuildWindows.BuildStandaloneWindows
    /// </summary>
    public static class BuildWindows
    {
        private const string BuildPath = "Build/EmporiumWindows";

        [MenuItem("Tools/Emporium/Build Windows Standalone")]
        public static void BuildStandaloneWindows()
        {
            var scenes = new[]
            {
                "Assets/Emporium/Runtime/Scenes/Menu/MenuScene.unity",
                "Assets/Emporium/Runtime/Scenes/Race/RaceScene.unity",
                "Assets/Emporium/Runtime/Scenes/City/CityScene.unity",
            };

            var options = BuildOptions.None;
            var report = BuildPipeline.BuildPlayer(scenes, BuildPath, BuildTarget.StandaloneWindows64, options);

            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                UnityEngine.Debug.Log($"[BuildWindows] Build succeeded: {BuildPath}.exe ({summary.totalSize} bytes, {summary.totalErrors} errors)");
            }
            else
            {
                UnityEngine.Debug.LogError($"[BuildWindows] Build FAILED: {summary.totalErrors} errors, {summary.totalWarnings} warnings");
                EditorApplication.Exit(1);
            }
        }
    }
}
