using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Emporium.Core.Runtime;
using Emporium.Core.Data;

namespace Emporium.Editor
{
    /// <summary>
    /// Запускает одну недельную тикку кампании в редакторе (headless).
    /// Открывает RaceScene, находит CoreBridge, вызывает RunWeek и проверяет,
    /// что неделя продвинулась.
    /// </summary>
    public static class RunWeekTest
    {
        [MenuItem("Tools/Emporium/Run Campaign Week")]
        public static void RunWeekInEditor()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Emporium/Runtime/Scenes/Race/RaceScene.unity");
            var bridge = Object.FindObjectOfType<CoreBridge>();
            if (bridge == null)
            {
                var go = new GameObject("CoreBridge");
                bridge = go.AddComponent<CoreBridge>();
            }

            var before = bridge.currentState?.week ?? 0;
            bridge.RunWeek();
            var after = bridge.currentState?.week ?? 0;

            Debug.Log($"[RunWeekTest] Week: {before} -> {after}. Funds: {bridge.LastFunds}. Rep: {bridge.LastReputation}. Logs: {bridge.LastLogs.Count}");
            if (after <= before)
                Debug.LogError("[RunWeekTest] Week did not advance!");
            else
                Debug.Log("[RunWeekTest] Campaign week advanced successfully.");
        }
    }
}
