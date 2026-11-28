using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Emporium.Core.Runtime;
using Emporium.UI;

namespace Emporium.Editor
{
    /// <summary>
    /// Editor-скрипт для развёртывания UI Toolkit панели на сцене.
    /// Создаёт GameObject с PanelController и привязывает UXML/USS ассеты.
    /// </summary>
    public static class CreatePanelUI
    {
        [MenuItem("Tools/Emporium/UI/Create Panel UI")]
        public static void CreatePanelUIOnScene()
        {
            var go = new GameObject("EmporiumPanelUI");
            var controller = go.AddComponent<PanelController>();

            var template = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/Emporium/Runtime/UI/UXML/EmporiumPanels.uxml");
            var theme = AssetDatabase.LoadAssetAtPath<StyleSheet>(
                "Assets/Emporium/Runtime/UI/USS/EmporiumTheme.uss");

            controller.panelTemplate = template;
            controller.themeSheet = theme;

            // Привязка к CoreBridge если есть на сцене
            var bridge = Object.FindObjectOfType<CoreBridge>();
            if (bridge != null)
                controller.coreBridge = bridge;

            Debug.Log($"[CreatePanelUI] PanelController created on {go.name}. Template={(template != null ? "OK" : "MISSING")}, Theme={(theme != null ? "OK" : "MISSING")}");
        }

        [MenuItem("Tools/Emporium/UI/Open Panel")]
        public static void OpenPanel()
        {
            var controller = Object.FindObjectOfType<PanelController>();
            if (controller == null)
            {
                Debug.LogWarning("[CreatePanelUI] PanelController not found on scene.");
                return;
            }
            controller.Show();
        }
    }
}
