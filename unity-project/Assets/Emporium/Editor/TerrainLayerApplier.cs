using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Emporium.Editor
{
    /// <summary>
    /// M1 (Release 1.0.4): wires procedural textures into TerrainSettings layers,
    /// runs TerrainGenerator in the Race/City scenes and persists the terrain data.
    /// </summary>
    public static class TerrainLayerApplier
    {
        private const string TextureRoot = "Assets/Emporium/Runtime/Art/Textures";

        [MenuItem("Tools/Emporium/Terrain/Apply Layers To Scenes")]
        public static void ApplyToScenes()
        {
            int errors = 0;
            errors += Apply("Assets/Emporium/Runtime/Scenes/Race/RaceScene.unity");
            errors += Apply("Assets/Emporium/Runtime/Scenes/City/CityScene.unity");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[TerrainLayers] Done, {errors} errors");
            if (errors > 0) EditorApplication.Exit(1);
        }

        private static int Apply(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            var settings = LoadOrCreateSettings();
            if (settings == null) return 1;

            WireTextures(settings);

            var generator = Object.FindObjectOfType<Emporium.Terrain.TerrainGenerator>();
            if (generator == null)
            {
                Debug.LogError($"[TerrainLayers] No TerrainGenerator in '{scene.name}'");
                return 1;
            }

            generator.settings = settings;

            // Persist terrain data as an asset so it survives scene reload.
            var terrain = generator.GetComponent<UnityEngine.Terrain>();
            generator.terrain = terrain;
            generator.terrainData = terrain.terrainData;
            if (terrain.terrainData == null)
            {
                Debug.LogError($"[TerrainLayers] Terrain has no data in '{scene.name}'");
                return 1;
            }
            var dataPath = $"Assets/Emporium/Runtime/Art/Terrain/{scene.name}Data.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
            if (existing != null)
            {
                terrain.terrainData = existing;
                generator.terrainData = existing;
            }
            else
            {
                AssetDatabase.CreateAsset(terrain.terrainData, dataPath);
            }

            generator.Generate();

            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[TerrainLayers] {scene.name}: layers={terrain.terrainData.terrainLayers.Length}, splatDepth={terrain.terrainData.alphamapLayers}, scene saved");
            return 0;
        }

        private static Emporium.Terrain.TerrainSettings LoadOrCreateSettings()
        {
            const string settingsPath = "Assets/Emporium/Runtime/Art/Terrain/DefaultTerrainSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<Emporium.Terrain.TerrainSettings>(settingsPath);
            if (settings != null) return settings;

            Debug.LogError("[TerrainLayers] DefaultTerrainSettings.asset not found — run Complete Setup first");
            return null;
        }

        private static void WireTextures(Emporium.Terrain.TerrainSettings settings)
        {
            var grass = settings.layers[0];
            grass.diffuseTexture = Tex("GrassAlbedo"); grass.normalTexture = Tex("GrassNormal");
            settings.layers[0] = grass;

            var dirt = settings.layers[1];
            dirt.diffuseTexture = Tex("DirtAlbedo");
            settings.layers[1] = dirt;

            var sand = settings.layers[2];
            sand.diffuseTexture = Tex("SandAlbedo");
            settings.layers[2] = sand;

            var track = settings.layers[3];
            track.diffuseTexture = Tex("TrackAlbedo"); track.normalTexture = Tex("TrackNormal");
            settings.layers[3] = track;

            var rock = settings.layers[4];
            rock.diffuseTexture = Tex("RockAlbedo");
            settings.layers[4] = rock;

            EditorUtility.SetDirty(settings);
        }

        private static Texture2D Tex(string name)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureRoot}/{name}.png");
            if (t == null) Debug.LogWarning($"[TerrainLayers] Texture missing: {name}");
            return t;
        }
    }
}
