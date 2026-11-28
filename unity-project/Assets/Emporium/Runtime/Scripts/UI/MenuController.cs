using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Emporium.UI
{
    /// <summary>
    /// M4 (Release 1.0.4): menu navigation.
    /// Создаёт UI меню автоматически при старте (Awake), чтобы кнопки
    /// работали как в редакторе, так и в собранной игре без лишнего
    /// редакторного setup-а.
    ///
    /// Кнопки:
    ///   Start Race — загружает RaceScene
    ///   City Overview — загружает CityScene
    ///   Quit — выходит из игры
    /// </summary>
    [AddComponentMenu("Emporium/Menu Controller")]
    public class MenuController : MonoBehaviour
    {
        public string raceSceneName = "RaceScene";
        public string citySceneName = "CityScene";

        private Canvas _canvas;
        private GameObject _uiRoot;

        private void Awake()
        {
            // Не создаём дубли, если уже есть MenuController на сцене.
            var controllers = FindObjectsOfType<MenuController>();
            if (controllers.Length > 1)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            EnsureUI();
        }

        private void EnsureUI()
        {
            if (_uiRoot != null) return;

            // Canvas
            var canvasGO = new GameObject("Menu Canvas", typeof(Canvas));
            _canvas = canvasGO.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 0;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            // Event System
            var esGO = new GameObject("Event System");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();

            // UI Root
            _uiRoot = new GameObject("Menu UI Root", typeof(RectTransform));
            _uiRoot.transform.SetParent(canvasGO.transform, false);
            var rect = _uiRoot.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            // Title
            var title = CreateText(_uiRoot.transform, "Title", "EMPORIUM", 96, new Color(0.95f, 0.85f, 0.5f));
            Anchor(title.GetComponent<RectTransform>(), 0.5f, 1f, 0, -120, 800, 110);

            // Subtitle
            var subtitle = CreateText(_uiRoot.transform, "Subtitle", "Race  City  Betting", 32, Color.gray);
            Anchor(subtitle.GetComponent<RectTransform>(), 0.5f, 1f, 0, -200, 600, 40);

            // Buttons
            CreateButton(_uiRoot.transform, "StartRaceBtn", "Start Race", new Vector2(0, -50), StartRace);
            CreateButton(_uiRoot.transform, "CityBtn", "City Overview", new Vector2(0, -140), OpenCity);
            CreateButton(_uiRoot.transform, "QuitBtn", "Quit", new Vector2(0, -230), QuitGame);
        }

        private static void Anchor(RectTransform rt, float ax, float ay, float offX, float offY, float w, float h)
        {
            rt.anchorMin = new Vector2(ax, ay);
            rt.anchorMax = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(offX, offY);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static GameObject CreateText(Transform parent, string name, string text, int size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<Text>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (label.font == null)
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return go;
        }

        private static void CreateButton(Transform parent, string name, string label, Vector2 position, Action onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            Anchor(rt, 0.5f, 0.5f, position.x, position.y, 360, 64);

            var image = go.AddComponent<Image>();
            image.color = new Color(0.15f, 0.15f, 0.2f, 0.95f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = image;
            btn.onClick.AddListener(() => onClick());

            var textGO = new GameObject("Label", typeof(RectTransform));
            textGO.transform.SetParent(go.transform, false);
            var textRT = textGO.GetComponent<RectTransform>();
            Anchor(textRT, 0.5f, 0.5f, 0, 0, 340, 56);
            var text = textGO.AddComponent<Text>();
            text.text = label;
            text.fontSize = 36;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        public void StartRace()
        {
            SceneManager.LoadScene(raceSceneName);
        }

        public void OpenCity()
        {
            SceneManager.LoadScene(citySceneName);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
