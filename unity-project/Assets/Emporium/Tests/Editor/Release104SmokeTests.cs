using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Emporium.Editor.Tests
{
    public class Release104SmokeTests
    {
        private static readonly string[] Scenes = { "MenuScene", "RaceScene", "CityScene" };

        [Test]
        public void AllScenes_LoadWithoutExceptions()
        {
            foreach (var sceneName in Scenes)
            {
                SceneManager.LoadScene(sceneName);
                var scene = SceneManager.GetActiveScene();
                Assert.IsTrue(scene.IsValid(), $"{sceneName} scene is valid");
                Debug.Log($"[Smoke] {sceneName}: loaded and valid");
            }
        }
    }
}
