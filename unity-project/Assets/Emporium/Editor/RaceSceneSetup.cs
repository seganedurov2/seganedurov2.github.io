using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

namespace Emporium.Editor
{
    /// <summary>
    /// M3 (Release 1.0.4): creates the Race scene results UI canvas with
    /// winner/times display and Restart / Return to Menu buttons, wired to
    /// RaceManager and RaceResultsPanel.
    /// </summary>
    public static class RaceSceneSetup
    {
        [MenuItem("Tools/Emporium/Scenes/Setup Race UI")]
        public static void SetupRaceUI()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Emporium/Runtime/Scenes/Race/RaceScene.unity", OpenSceneMode.Single);

            var canvasGO = GameObject.Find("Race Canvas");
            if (canvasGO == null)
            {
                canvasGO = new GameObject("Race Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280, 720);
            }

            // Remove previous results panel
            var old = GameObject.Find("Race Results Panel");
            if (old != null) Object.DestroyImmediate(old);

            var panelGO = new GameObject("Race Results Panel", typeof(RectTransform));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var panelRT = panelGO.GetComponent<RectTransform>();
            panelRT.anchorMin = Vector2.zero; panelRT.anchorMax = Vector2.one;
            panelRT.offsetMin = Vector2.zero; panelRT.offsetMax = Vector2.zero;

            var panelImage = panelGO.AddComponent<Image>();
            panelImage.color = new Color(0.05f, 0.05f, 0.08f, 0.9f);

            // Title
            var titleGO = new GameObject("Title", typeof(RectTransform));
            titleGO.transform.SetParent(panelGO.transform, false);
            var titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f); titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0, -40); titleRT.sizeDelta = new Vector2(800, 60);
            var titleText = titleGO.AddComponent<Text>();
            titleText.text = "Race Finished";
            titleText.fontSize = 48;
            titleText.color = Color.white;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (titleText.font == null) titleText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Results
            var resultsGO = new GameObject("Results", typeof(RectTransform));
            resultsGO.transform.SetParent(panelGO.transform, false);
            var resultsRT = resultsGO.GetComponent<RectTransform>();
            resultsRT.anchorMin = new Vector2(0.5f, 0.5f); resultsRT.anchorMax = new Vector2(0.5f, 0.5f);
            resultsRT.anchoredPosition = Vector2.zero; resultsRT.sizeDelta = new Vector2(700, 200);
            var resultsText = resultsGO.AddComponent<Text>();
            resultsText.text = "";
            resultsText.fontSize = 24;
            resultsText.color = Color.white;
            resultsText.alignment = TextAnchor.MiddleCenter;
            resultsText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (resultsText.font == null) resultsText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            // Buttons
            var btnRestart = CreateButton(panelGO.transform, "RestartBtn", "Restart Race", new Vector2(0, -120), null);
            var btnMenu = CreateButton(panelGO.transform, "MenuBtn", "Return to Menu", new Vector2(0, -200), null);

            // RaceResultsPanel component
            var resultsPanel = panelGO.AddComponent<Emporium.Race.RaceResultsPanel>();
            resultsPanel.panelRoot = panelGO;
            resultsPanel.titleText = titleText;
            resultsPanel.resultsText = resultsText;
            resultsPanel.restartBtn = btnRestart;
            resultsPanel.menuBtn = btnMenu;

            var manager = Object.FindObjectOfType<Emporium.Race.RaceManager>();
            if (manager == null)
            {
                Debug.LogError("[RaceUI] RaceManager not found — run Populate Race Scene first");
                EditorApplication.Exit(1);
                return;
            }
            resultsPanel.raceManager = manager;

            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[RaceUI] Race results panel created, wired to RaceManager '{manager.name}'");
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, System.Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position; rt.sizeDelta = new Vector2(360, 64);

            var image = go.AddComponent<Image>();
            image.color = new Color(0.15f, 0.15f, 0.2f, 0.95f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = image;

            var textGO = new GameObject("Label", typeof(RectTransform));
            textGO.transform.SetParent(go.transform, false);
            var textRT = textGO.GetComponent<RectTransform>();
            textRT.anchorMin = new Vector2(0.5f, 0.5f); textRT.anchorMax = new Vector2(0.5f, 0.5f);
            textRT.anchoredPosition = Vector2.zero; textRT.sizeDelta = new Vector2(340, 56);
            var text = textGO.AddComponent<Text>();
            text.text = label;
            text.fontSize = 36;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return btn;
        }
    }
}
