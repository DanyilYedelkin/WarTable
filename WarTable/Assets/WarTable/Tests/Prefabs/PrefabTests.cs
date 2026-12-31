using NUnit.Framework;
using UnityEditor;
using WarTable.EditorTools;

namespace WarTable.Tests
{
    public sealed class PrefabTests
    {
        private const string Folder = "Assets/WarTable/Generated/Prefabs";

        [Test]
        public void GeneratedPrefabs_HaveNoIssues()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) Assert.Ignore("Run War Table / Build Project first.");
            Assert.That(UiValidator.ValidateFolder(Folder), Is.Empty);
        }
    }
}
