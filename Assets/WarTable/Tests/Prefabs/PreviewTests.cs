using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WarTable.EditorTools;

namespace WarTable.Tests
{
    public sealed class PreviewTests
    {
        /// <summary>The test also fails if anything logs an error.</summary>
        [Test]
        public void EveryScreen_OpensOnEveryDevice([Values(0, 1, 2, 3)] int state)
        {
            using (var stage = PreviewStage.Open(PreviewState.All[state]))
            {
                if (stage == null) Assert.Ignore("Run War Table / Build Project first.");
                foreach (var device in PreviewDevice.All)
                {
                    foreach (var screen in PreviewScreen.All)
                    {
                        var picture = stage.Capture(device, screen, 0.1f);
                        Assert.That(CountColors(picture), Is.GreaterThan(20), $"{screen.Name}, {device.Name}");
                        Object.DestroyImmediate(picture);
                    }
                }
            }
            Assert.That(EditorSceneManager.GetActiveScene().isDirty, Is.False);
            var prefabs = AssetDatabase.FindAssets("t:Prefab t:Material t:ScriptableObject", new[] { "Assets/WarTable/Generated" })
                .Select(guid => AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
            Assert.That(prefabs.Where(EditorUtility.IsDirty), Is.Empty);
        }

        private static int CountColors(RenderTexture picture)
        {
            var pixels = new Texture2D(picture.width, picture.height, TextureFormat.RGB24, false);
            RenderTexture.active = picture;
            pixels.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
            RenderTexture.active = null;
            var count = pixels.GetPixels32().Distinct().Count();
            Object.DestroyImmediate(pixels);
            return count;
        }
    }
}
