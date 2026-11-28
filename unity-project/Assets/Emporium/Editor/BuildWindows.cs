using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Emporium.Editor
{
    /// <summary>
    /// Сборка standalone-игры под Windows.
    /// Запуск: Unity -batchmode -quit -projectPath <path> -executeMethod Emporium.Editor.BuildWindows.BuildStandaloneWindows
    ///
    /// Перед сборкой гарантирует, что MenuController есть в MenuScene,
    /// чтобы кнопки меню работали в собранной игре.
    /// </summary>
    public static class BuildWindows
    {
        private const string BuildPath = "Build/EmporiumWindows";

        [MenuItem("Tools/Emporium/Build Windows Standalone")]
        public static void BuildStandaloneWindows()
        {
            EnsureMenuControllerInScene();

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

        private static void EnsureMenuControllerInScene()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Emporium/Runtime/Scenes/Menu/MenuScene.unity", OpenSceneMode.Single);

            var controller = Object.FindObjectOfType<Emporium.UI.MenuController>();
            if (controller == null)
            {
                var go = new GameObject("MenuController");
                go.AddComponent<Emporium.UI.MenuController>();
                UnityEngine.Debug.Log("[BuildWindows] MenuController added to MenuScene.");
            }
            else
            {
                UnityEngine.Debug.Log("[BuildWindows] MenuController already present in MenuScene.");
            }

            EditorSceneManager.SaveScene(scene);
        }
    }
}
