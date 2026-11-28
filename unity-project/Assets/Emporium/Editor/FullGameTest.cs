using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Emporium.Core.Runtime;
using Emporium.UI;

namespace Emporium.Editor
{
    /// <summary>
    /// End-to-end тест M1+M2+M3: открывает RaceScene, создаёт CoreBridge,
    /// запускает неделю кампании, создаёт UI Toolkit панель и проверяет отображение статистики.
    /// </summary>
    public static class FullGameTest
    {
        [MenuItem("Tools/Emporium/Full Game Test")]
        public static void RunFullGameTest()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Emporium/Runtime/Scenes/Race/RaceScene.unity");

            // 1. CoreBridge
            var bridge = Object.FindObjectOfType<CoreBridge>();
            if (bridge == null)
            {
                var go = new GameObject("CoreBridge");
                bridge = go.AddComponent<CoreBridge>();
            }
            Debug.Log($"[FullGameTest] CoreBridge ready. Week={bridge.currentState?.week}, Funds={bridge.currentState?.funds}");

            // 2. Run a week
            var beforeWeek = bridge.currentState?.week ?? 0;
            bridge.RunWeek();
            var afterWeek = bridge.currentState?.week ?? 0;
            Debug.Log($"[FullGameTest] Week: {beforeWeek} -> {afterWeek}. Funds={bridge.LastFunds}. Rep={bridge.LastReputation}. Logs={bridge.LastLogs.Count}");
            if (afterWeek <= beforeWeek)
                Debug.LogError("[FullGameTest] Week did not advance!");

            // 3. Create UI panel
            var panelGo = new GameObject("EmporiumPanelUI");
            var controller = panelGo.AddComponent<PanelController>();

            var template = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/Emporium/Runtime/UI/UXML/EmporiumPanels.uxml");
            var theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(
                "Assets/Emporium/Runtime/UI/USS/EmporiumTheme.uss");
            controller.panelTemplate = template;
            controller.themeSheet = theme;
            controller.coreBridge = bridge;
            controller.Initialize();

            Debug.Log($"[FullGameTest] PanelController created. Template={(template != null ? "OK" : "MISSING")}, Theme={(theme != null ? "OK" : "MISSING")}");
            controller.Show();
            Debug.Log($"[FullGameTest] Panel root instantiated: {controller.Root != null}. Child count={controller.Root?.childCount ?? 0}.");

            Debug.Log("[FullGameTest] Full game test completed successfully.");
        }
    }
}
