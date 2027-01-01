using System.IO;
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
    /// <summary>Generates sprites, prefabs and the scene. Manual changes in the Generated folder are overwritten.</summary>
    public static class ProjectBuilder
    {
        private const string Generated = "Assets/WarTable/Generated";
        internal const string ScenePath = "Assets/WarTable/Scenes/WarTable.unity";

        [MenuItem("War Table/Build Project", priority = 0)]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Leave Play Mode before building the project.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            BuildAll();
        }

        private static void BuildAll()
        {
            try
            {
                // Create the scene first. NewScene unloads assets that are not referenced yet, including the ones held in local variables.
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

                var prefabs = new PrefabBuilder(new UiKit(art, theme), Generated + "/Prefabs", terrain, grid, art.BuildTableMaterial(), art.BuildRouteMaterial());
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
            var map = prefabs.Map();
            var hud = prefabs.Hud();
            var menu = prefabs.PlaceMenu();
            var order = prefabs.Order();
            var target = prefabs.Target();
            var dispatch = prefabs.Dispatch();
            var report = prefabs.Report();
            var alliance = prefabs.Alliance();
            var ring = prefabs.FocusRing();

            var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = theme.Track;
            // everything is on an overlay canvas, the camera only clears the screen
            camera.cullingMask = 0;
            camera.allowHDR = false;
            camera.allowMSAA = false;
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
            // square reference + Expand = the short side is always 1080
            scaler.referenceResolution = new Vector2(UiKit.ShortSide, UiKit.ShortSide);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var app = new GameObject("App").AddComponent<AppRoot>();
            app._theme = theme;
            app._locTable = texts;
            app._mapView = Place(map, root.transform);
            app._hudView = Place(hud, root.transform);
            app._placeMenu = Place(menu, root.transform);
            app._orderCard = Place(order, root.transform);
            app._targetSheet = Place(target, root.transform);
            app._dispatchScreen = Place(dispatch, root.transform);
            app._reportScreen = Place(report, root.transform);
            app._allianceScreen = Place(alliance, root.transform);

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
            var instance = PrefabBuilder.Nested(prefab, parent, prefab.name);
            if (instance.TryGetComponent<Canvas>(out var canvas))
            {
                // In a saved prefab the canvas is a root one, so Unity drives its RectTransform and drops overrideSorting.
                var rect = (RectTransform)instance.transform;
                rect.Fill();
                rect.localScale = Vector3.one;
                canvas.overrideSorting = true;
            }
            return instance;
        }

        private static void AssignIcons(UiTheme theme, ArtBuilder art)
        {
            theme.NodeIcons = Icons(art, "farm", "wood", "stone", "gold", "camp", "stronghold", "castle");
            theme.NodePlates = Icons(art, "disc", "disc", "disc", "disc", "hex", "shield", "octagon");
            theme.NodeRims = Icons(art, "ring", "ring", "ring", "ring", "hexline", "shieldline", "octagonline");
            theme.RivalPlate = theme.RivalMarchPlate = art.Icon("spikes");
            theme.RivalRim = art.Icon("spikesline");
            theme.MarchPlate = art.Icon("disc");
            theme.ClanEmblems = Icons(art, "sun", "wave", "flame", "fangs");
            theme.TroopIcons = Icons(art, "infantry", "archer", "cavalry", "siege");
            theme.ResourceIcons = Icons(art, "farm", "wood", "stone", "gold");
            theme.Tower = art.Icon("tower");
            theme.Fort = art.Icon("fort");
            theme.Figure = art.Icon("figure");
            theme.RallyIcon = art.Icon("alliance");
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
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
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
