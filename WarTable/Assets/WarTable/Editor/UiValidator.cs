using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WarTable.UI;

namespace WarTable.EditorTools
{
    /// <summary>
    /// Catches the usual UI mistakes in prefabs before a reviewer or a player does.
    /// Runs from the menu and as an edit-mode test, so CI fails on a broken prefab.
    /// </summary>
    public static class UiValidator
    {
        /// <summary>In canvas units, where 1080 is the short side of the screen.</summary>
        private const float MinTouchSize = 96f;

        public readonly struct Issue
        {
            public readonly GameObject Prefab;
            public readonly string Path;
            public readonly string Message;

            public Issue(GameObject prefab, string path, string message)
            {
                Prefab = prefab;
                Path = path;
                Message = message;
            }

            public override string ToString() => $"{Prefab.name}/{Path}: {Message}";
        }

        public static List<Issue> ValidateFolder(string folder)
        {
            var issues = new List<Issue>();
            var keys = CollectKeys();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { folder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                Validate(prefab, keys, issues);
            }
            return issues;
        }

        private static void Validate(GameObject prefab, HashSet<string> keys, List<Issue> issues)
        {
            foreach (var transform in prefab.GetComponentsInChildren<Transform>(true))
            {
                void Report(string message) => issues.Add(new Issue(prefab, PathOf(transform, prefab.transform), message));

                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) > 0) Report("Missing script");
                CheckRaycast(transform, Report);
                CheckText(transform, keys, Report);
                CheckTouchSize(transform, Report);
                foreach (var component in transform.GetComponents<MonoBehaviour>())
                {
                    if (component != null && component.GetType().Assembly == typeof(UiScreen).Assembly) CheckReferences(component, Report);
                }
            }
        }

        private static void CheckRaycast(Transform transform, System.Action<string> report)
        {
            if (!transform.TryGetComponent<Graphic>(out var graphic) || !graphic.raycastTarget || graphic is RaycastArea) return;
            if (graphic.GetComponentInParent<IEventSystemHandler>(true) == null)
                report("Raycast Target is on, but nothing here handles input");
        }

        private static void CheckText(Transform transform, HashSet<string> keys, System.Action<string> report)
        {
            if (!transform.TryGetComponent<TMP_Text>(out var text)) return;
            if (transform.TryGetComponent<LocalizedText>(out var localized))
            {
                if (!keys.Contains(localized._key)) report($"Unknown localization key \"{localized._key}\"");
            }
            else if (!string.IsNullOrEmpty(text.text))
            {
                report($"Hard-coded text \"{text.text}\"");
            }
        }

        private static void CheckTouchSize(Transform transform, System.Action<string> report)
        {
            if (!transform.TryGetComponent<Selectable>(out _)) return;
            var rect = (RectTransform)transform;
            // A stretched axis depends on the parent and says nothing in a prefab.
            if (Mathf.Approximately(rect.anchorMin.x, rect.anchorMax.x) && rect.sizeDelta.x < MinTouchSize)
                report($"Touch target is {rect.sizeDelta.x:0} wide, the minimum is {MinTouchSize:0}");
            if (Mathf.Approximately(rect.anchorMin.y, rect.anchorMax.y) && rect.sizeDelta.y < MinTouchSize)
                report($"Touch target is {rect.sizeDelta.y:0} high, the minimum is {MinTouchSize:0}");
        }

        private static void CheckReferences(MonoBehaviour component, System.Action<string> report)
        {
            var property = new SerializedObject(component).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue != null) continue;
                var fieldName = property.propertyPath.Split('.')[0];
                if (!IsOptional(component.GetType(), fieldName)) report($"{component.GetType().Name}.{property.propertyPath} is empty");
            }
        }

        private static bool IsOptional(System.Type type, string fieldName)
        {
            for (; type != null; type = type.BaseType)
            {
                var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field.IsDefined(typeof(OptionalAttribute), true);
            }
            return false;
        }

        private static HashSet<string> CollectKeys()
        {
            var tables = AssetDatabase.FindAssets("t:LocTable")
                .Select(guid => AssetDatabase.LoadAssetAtPath<LocTable>(AssetDatabase.GUIDToAssetPath(guid)));
            return new HashSet<string>(tables.SelectMany(table => table.Entries).Select(entry => entry.Key));
        }

        private static string PathOf(Transform transform, Transform root)
        {
            var path = string.Empty;
            for (; transform != root; transform = transform.parent) path = transform.name + (path.Length > 0 ? "/" + path : string.Empty);
            return path;
        }
    }

    public sealed class UiValidatorWindow : EditorWindow
    {
        private const string Folder = "Assets/WarTable";

        private List<UiValidator.Issue> _issues = new List<UiValidator.Issue>();
        private Vector2 _scroll;

        [MenuItem("War Table/Validate UI")]
        private static void Open()
        {
            var window = GetWindow<UiValidatorWindow>("UI Validator");
            window.Run();
        }

        private void Run() => _issues = UiValidator.ValidateFolder(Folder);

        private void OnGUI()
        {
            if (GUILayout.Button("Check again", GUILayout.Height(28))) Run();
            EditorGUILayout.HelpBox(_issues.Count == 0 ? "No issues found." : $"Issues found: {_issues.Count}",
                _issues.Count == 0 ? MessageType.Info : MessageType.Warning);

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (var issue in _issues)
            {
                if (GUILayout.Button(issue.ToString(), EditorStyles.linkLabel)) AssetDatabase.OpenAsset(issue.Prefab);
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
