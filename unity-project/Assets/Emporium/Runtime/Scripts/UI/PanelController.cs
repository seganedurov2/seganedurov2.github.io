using System;
using UnityEngine;
using UnityEngine.UIElements;
using Emporium.Core.Runtime;

namespace Emporium.UI
{
    /// <summary>
    /// M3 (Release 1.0.5): UI Toolkit панель управления — Ростер / Финансы / Здания.
    /// Инстанцирует EmporiumPanels.uxml + EmporiumTheme.uss, переключает панели по нажатию на кнопки навигации.
    /// Может привязываться к CoreBridge для отображения актуальных казне/репутации/недели.
    /// Root VisualElement доступен через <see cref="Root"/> для встраивания в UIDocument сцены.
    /// </summary>
    [AddComponentMenu("Emporium/Panel Controller")]
    public class PanelController : MonoBehaviour
    {
        [Header("UI Assets")]
        public VisualTreeAsset panelTemplate;
        public StyleSheet themeSheet;

        [Header("Core Bridge (optional)")]
        public CoreBridge coreBridge;

        private VisualElement _root;
        private VisualElement _panelRoster;
        private VisualElement _panelFinances;
        private VisualElement _panelBuildings;
        private Label _fundsLabel;
        private Label _repLabel;
        private Label _weekLabel;

        /// <summary>Корневой элемент панели — можно добавить в UIDocument сцены.</summary>
        public VisualElement Root => _root;

        /// <summary>Явная инициализация после назначения шаблона и темы.</summary>
        public void Initialize()
        {
            if (panelTemplate == null)
            {
                Debug.LogWarning("[PanelController] panelTemplate not assigned — UI will not be built.");
                return;
            }

            BuildUI();
        }

        private void Awake()
        {
            BuildUI();
        }

        private void BuildUI()
        {
            _root = panelTemplate.Instantiate();
            _root.name = "EmporiumPanelRoot";

            // Тема
            if (themeSheet != null)
            {
                _root.styleSheets.Add(themeSheet);
            }

            // Навигация
            var btnRoster = _root.Q<Button>("BtnRoster");
            var btnFinances = _root.Q<Button>("BtnFinances");
            var btnBuildings = _root.Q<Button>("BtnBuildings");
            var btnClose = _root.Q<Button>("CloseBtn");

            _panelRoster = _root.Q<VisualElement>("PanelRoster");
            _panelFinances = _root.Q<VisualElement>("PanelFinances");
            _panelBuildings = _root.Q<VisualElement>("PanelBuildings");

            _fundsLabel = _root.Q<Label>("FundsValue");
            _repLabel = _root.Q<Label>("RepValue");
            _weekLabel = _root.Q<Label>("WeekValue");

            btnRoster.clicked += () => ShowPanel(_panelRoster);
            btnFinances.clicked += () => ShowPanel(_panelFinances);
            btnBuildings.clicked += () => ShowPanel(_panelBuildings);
            btnClose.clicked += Hide;

            ShowPanel(_panelRoster);
            RefreshStats();
        }

        private void ShowPanel(VisualElement panel)
        {
            _panelRoster.style.display = panel == _panelRoster ? DisplayStyle.Flex : DisplayStyle.None;
            _panelFinances.style.display = panel == _panelFinances ? DisplayStyle.Flex : DisplayStyle.None;
            _panelBuildings.style.display = panel == _panelBuildings ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Hide()
        {
            if (_root != null)
                _root.style.display = DisplayStyle.None;
        }

        public void Show()
        {
            if (_root != null)
            {
                _root.style.display = DisplayStyle.Flex;
                RefreshStats();
            }
        }

        private void RefreshStats()
        {
            if (coreBridge != null)
            {
                if (_fundsLabel != null) _fundsLabel.text = coreBridge.LastFunds.ToString();
                if (_repLabel != null) _repLabel.text = coreBridge.LastReputation.ToString();
                if (_weekLabel != null) _weekLabel.text = coreBridge.LastWeek.ToString();
            }
        }

        private void Update()
        {
            if (coreBridge != null && _root != null && _root.style.display == DisplayStyle.Flex)
            {
                RefreshStats();
            }
        }

        [ContextMenu("Open Panel")]
        public void OpenPanelContext() => Show();
    }
}
