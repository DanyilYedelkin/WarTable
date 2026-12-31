using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WarTable.UI;

namespace WarTable.EditorTools
{
    /// <summary>
    /// "War Table / Build Project" creates sprites, theme, prefabs and the scene from code. Running it again
    /// updates the same assets and keeps their GUIDs, but manual edits inside the Generated folder are lost.
    /// </summary>
    public static class ProjectBuilder
    {
        private const string Generated = "Assets/WarTable/Generated";
        private const string ScenePath = "Assets/WarTable/Scenes/WarTable.unity";
        private const string TmpEssentials = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

        [MenuItem("War Table/Build Project", priority = 0)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Leave Play Mode before building the project.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (Resources.Load<TMP_Settings>("TMP Settings") != null)
            {
                BuildAll();
                return;
            }

            // TextMeshPro has no default font until its essentials are imported. The import is asynchronous.
            var package = Path.GetFullPath(TmpEssentials);
            if (!File.Exists(package))
            {
                Debug.LogError("Run Window / TextMeshPro / Import TMP Essential Resources, then build the project again.");
                return;
            }
            AssetDatabase.importPackageCompleted += ContinueAfterImport;
            AssetDatabase.ImportPackage(package, false);
        }

        private static void ContinueAfterImport(string packageName)
        {
            AssetDatabase.importPackageCompleted -= ContinueAfterImport;
            EditorApplication.delayCall += BuildAll;
        }

        private static void BuildAll()
        {
            try
            {
                // The scene goes first. Opening one unloads clean assets that nothing in the project references, and
                // local variables do not count: prefabs and textures loaded before this line would be dead after it.
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                Progress("Sprites", 0.1f);
                var art = new ArtBuilder(Generated);
                art.BuildSprites();
                Progress("Terrain", 0.4f);
                var terrain = art.BuildTerrain();
                var grid = art.BuildGrid();

                Progress("Prefabs", 0.7f);
                var theme = LoadOrCreate<UiTheme>(Generated + "/UiTheme.asset");
                AssignIcons(theme, art);
                var texts = LoadOrCreate<LocTable>(Generated + "/Loc_en.asset");
                texts.Entries = LocTexts.English;
                EditorUtility.SetDirty(texts);

                var prefabs = new PrefabBuilder(new UiKit(art, theme), Generated + "/Prefabs", terrain, grid);
                BuildScene(scene, prefabs, theme, texts);
                ConfigurePlayer();
                AssetDatabase.SaveAssets();
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            Debug.Log("War Table is ready. Press Play.");
        }

        private static void BuildScene(Scene scene, PrefabBuilder prefabs, UiTheme theme, LocTable texts)
        {
            // Prefabs are assembled in the open scene; each one leaves it as soon as it is saved.
            var map = prefabs.Map();
            var hud = prefabs.Hud();
            var target = prefabs.Target();
            var dispatch = prefabs.Dispatch();
            var report = prefabs.Report();
            var ring = prefabs.FocusRing();

            var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = theme.Track;
            camera.cullingMask = 0; // the whole game is an overlay canvas
            camera.gameObject.tag = "MainCamera";

            var events = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            events.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            events.AddComponent<StandaloneInputModule>();
#endif

            var root = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler));
            root.layer = LayerMask.NameToLayer("UI");
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // A square reference with Expand means "the short side is 1080 units" in any orientation.
            scaler.referenceResolution = new Vector2(UiKit.ShortSide, UiKit.ShortSide);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var app = new GameObject("App").AddComponent<AppRoot>();
            app._theme = theme;
            app._locTable = texts;
            app._mapView = Place(map, root.transform);
            app._hudView = Place(hud, root.transform);
            app._targetSheet = Place(target, root.transform);
            app._dispatchScreen = Place(dispatch, root.transform);
            app._reportScreen = Place(report, root.transform);

            var overlay = new GameObject("Overlay", typeof(RectTransform), typeof(Canvas));
            overlay.transform.SetParent(root.transform, false);
            overlay.GetComponent<RectTransform>().Fill();
            var overlayCanvas = overlay.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = 50;
            Place(ring, overlay.transform);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            AssetDatabase.Refresh();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        private static T Place<T>(T prefab, Transform parent) where T : Component
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            if (instance.TryGetComponent<Canvas>(out var canvas))
            {
                // While a prefab is saved, its canvas is a root one: Unity then drives its RectTransform and ignores
                // overrideSorting. Both make sense only here, under the real root canvas.
                var rect = (RectTransform)instance.transform;
                rect.Fill();
                rect.localScale = Vector3.one;
                canvas.overrideSorting = true;
            }
            return instance.GetComponent<T>();
        }

        private static void AssignIcons(UiTheme theme, ArtBuilder art)
        {
            theme.NodeIcons = Icons(art, "farm", "wood", "stone", "gold", "camp", "stronghold");
            theme.TroopIcons = Icons(art, "infantry", "archer", "cavalry", "siege");
            theme.ResourceIcons = Icons(art, "farm", "wood", "stone", "gold");
            EditorUtility.SetDirty(theme);
        }

        private static Sprite[] Icons(ArtBuilder art, params string[] names)
        {
            var icons = new Sprite[names.Length];
            for (var i = 0; i < names.Length; i++) icons[i] = art.Icon(names[i]);
            return icons;
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "War Table";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.wartable.demo");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void Progress(string stage, float value) => EditorUtility.DisplayProgressBar("War Table", stage, value);
    }
}
