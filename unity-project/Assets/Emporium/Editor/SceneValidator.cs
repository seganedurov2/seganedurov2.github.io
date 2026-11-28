using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Linq;

namespace Emporium.Editor
{
    public static class SceneValidator
    {
        private static int _errors;

        [MenuItem("Tools/Emporium/Scenes/Validate All Scenes")]
        public static void ValidateAll()
        {
            _errors = 0;
            Check("Assets/Emporium/Runtime/Scenes/Race/RaceScene.unity", "Race", new[] { "Terrain", "Track", "Main Camera", "Sun" });
            Check("Assets/Emporium/Runtime/Scenes/City/CityScene.unity", "City", new[] { "Terrain", "City", "Main Camera", "Sun" });
            Check("Assets/Emporium/Runtime/Scenes/Menu/MenuScene.unity", "Menu", new[] { "Main Camera", "Menu Canvas", "Event System" });

            Debug.Log($"=== Scene Validation Complete: {_errors} errors ===");
            if (_errors > 0) EditorApplication.Exit(1);
        }

        private static void Check(string path, string label, string[] requiredObjects)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            Debug.Log($"[SCENE:{label}] opened '{scene.name}' rootObjects={scene.rootCount}");

            foreach (var name in requiredObjects)
            {
                bool ok = false;
                foreach (var go in scene.GetRootGameObjects())
                {
                    if (go.name == name || HasChildNamed(go, name)) { ok = true; break; }
                }
                if (!ok) { Debug.LogError($"[SCENE:{label}] Missing object '{name}'"); _errors++; }
                else Debug.Log($"[SCENE:{label}] '{name}': OK");
            }

            // Camera check
            var cam = Object.FindObjectOfType<Camera>();
            if (cam == null) { Debug.LogError($"[SCENE:{label}] No Camera in scene"); _errors++; }
            else Debug.Log($"[SCENE:{label}] Camera: pos={cam.transform.position} fov={cam.fieldOfView}");

            // Missing scripts
            int missing = 0;
            foreach (var go in scene.GetRootGameObjects())
                missing += go.GetComponentsInChildren<Component>(true).Count(c => c == null);
            if (missing > 0) { Debug.LogError($"[SCENE:{label}] {missing} missing components"); _errors++; }

            // Renderer check
            int renderers = scene.GetRootGameObjects().Sum(go => go.GetComponentsInChildren<Renderer>().Length);
            Debug.Log($"[SCENE:{label}] renderers={renderers}");

            // Terrain check
            var terrain = Object.FindObjectOfType<UnityEngine.Terrain>();
            if (terrain != null)
            {
                bool hasData = terrain.terrainData != null;
                Debug.Log($"[SCENE:{label}] Terrain: size={terrain.terrainData?.size} layers={terrain.terrainData?.terrainLayers?.Length ?? 0} data={(hasData ? "OK" : "NULL")}");
                if (!hasData) { _errors++; }
            }

            // M6: Race scene — horse count and race loop state
            if (label == "Race")
            {
                var horses = Object.FindObjectsOfType<Emporium.Race.HorseRunner>();
                Debug.Log($"[SCENE:Race] Horses: {horses.Length}");
                if (horses.Length < 4) { Debug.LogError($"[SCENE:Race] Too few horses: {horses.Length} (need >= 4)"); _errors++; }

                var manager = Object.FindObjectOfType<Emporium.Race.RaceManager>();
                if (manager == null) { Debug.LogError("[SCENE:Race] RaceManager missing"); _errors++; }
                else Debug.Log($"[SCENE:Race] RaceManager: state={manager.state} runners={manager.FinishOrder?.Count ?? 0}");
            }
        }

        private static bool HasChildNamed(GameObject go, string name)
        {
            foreach (Transform child in go.transform)
                if (child.name == name || HasChildNamed(child.gameObject, name)) return true;
            return false;
        }
    }
}
