using System;
using UnityEngine;
using UnityEngine.UI;
using Emporium.Core.Data;
using Emporium.Core.Runtime;

namespace Emporium.Core.Runtime
{
    /// <summary>
    /// Панель сохранения/загрузки кампании для Race/Menu сцены.
    /// Кнопки Save / Load слота 1, QuickSave / QuickLoad.
    /// Требует CoreBridge на сцене для доступа к текущему CampaignState.
    /// </summary>
    [AddComponentMenu("Emporium/Save Load Panel")]
    public class SaveLoadPanel : MonoBehaviour
    {
        [Header("Core")]
        public CoreBridge coreBridge;

        [Header("Slots")]
        public int saveSlot = 1;

        [Header("UI")]
        public Button saveBtn;
        public Button loadBtn;
        public Button quickSaveBtn;
        public Button quickLoadBtn;
        public Text statusText;

        private void Awake()
        {
            if (coreBridge == null)
                coreBridge = FindObjectOfType<CoreBridge>();

            Wire(saveBtn, OnSave);
            Wire(loadBtn, OnLoad);
            Wire(quickSaveBtn, OnQuickSave);
            Wire(quickLoadBtn, OnQuickLoad);
        }

        private static void Wire(Button? btn, Action onClick)
        {
            if (btn != null)
                btn.onClick.AddListener(() => onClick());
        }

        private void SetStatus(string text)
        {
            if (statusText != null)
                statusText.text = text;
            UnityEngine.Debug.Log($"[SaveLoadPanel] {text}");
        }

        private void OnSave()
        {
            if (coreBridge == null || coreBridge.currentState == null)
            {
                SetStatus("Нет активного CampaignState для сохранения.");
                return;
            }

            try
            {
                FileStorage.Save(saveSlot, coreBridge.currentState);
                SetStatus($"Сохранено в слот {saveSlot}.");
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка сохранения: {ex.Message}");
            }
        }

        private void OnLoad()
        {
            if (!FileStorage.Exists(saveSlot))
            {
                SetStatus($"Слот {saveSlot} пуст.");
                return;
            }

            if (!FileStorage.TryLoad(saveSlot, out var state, out var error))
            {
                SetStatus($"Ошибка загрузки: {error}");
                return;
            }

            if (state == null)
            {
                SetStatus("Загружен пустой слот.");
                return;
            }

            coreBridge.currentState = state;
            SetStatus($"Загружен слот {saveSlot} (неделя {state.week}, казна {state.funds}).");
        }

        private void OnQuickSave()
        {
            if (coreBridge == null || coreBridge.currentState == null)
            {
                SetStatus("Нет активного CampaignState для сохранения.");
                return;
            }

            try
            {
                FileStorage.SaveQuick(coreBridge.currentState);
                SetStatus("Быстрое сохранение готово.");
            }
            catch (Exception ex)
            {
                SetStatus($"Ошибка быстрого сохранения: {ex.Message}");
            }
        }

        private void OnQuickLoad()
        {
            if (!FileStorage.TryLoadQuick(out var state, out var error))
            {
                SetStatus($"Ошибка быстрой загрузки: {error}");
                return;
            }

            if (state == null)
            {
                SetStatus("Быстрый слот пуст.");
                return;
            }

            coreBridge.currentState = state;
            SetStatus($"Быстрая загрузка (неделя {state.week}, казна {state.funds}).");
        }
    }
}
