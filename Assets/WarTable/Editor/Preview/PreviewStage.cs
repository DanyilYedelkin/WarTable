using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WarTable.Core;
using WarTable.UI;

namespace WarTable.EditorTools
{
    /// <summary>
    /// Runs the real game in a hidden copy of the scene, without Play Mode, and takes pictures of it.
    /// Nothing is saved: the copy is thrown away, and the prefabs are only read.
    /// </summary>
    public sealed class PreviewStage : IDisposable
    {
        private const float Step = 0.1f;
        private const float SettleSeconds = 1.5f;

        private readonly Scene _scene;
        private readonly AppRoot _app;
        private readonly RectTransform _canvas;
        private readonly Camera _camera;
        private readonly GameSession _session;
        private double _now;

        /// <returns>Null if Build Project has to be run first.</returns>
        public static PreviewStage Open(PreviewState state)
        {
            if (!File.Exists(ProjectBuilder.ScenePath)) return null;
            var scene = EditorSceneManager.OpenPreviewScene(ProjectBuilder.ScenePath);
            var app = Find<AppRoot>(scene);
            if (app != null && app.IsWired) return new PreviewStage(scene, app, state);
            EditorSceneManager.ClosePreviewScene(scene);
            return null;
        }

        private PreviewStage(Scene scene, AppRoot app, PreviewState state)
        {
            _scene = scene;
            _app = app;
            _camera = Find<Camera>(scene);
            _canvas = (RectTransform)Find<Canvas>(scene).transform;
            PrepareCamera();
            UnpackPrefabs(_canvas);

            Loc.Load(_app._locTable);
            UiTween.IsMotionReduced = true;
            SetDevice(PreviewDevice.All[0]);
            WakeViews();
            var setup = state.CreateSetup();
            _session = new GameSession(_app, setup, _now);
            Advance(SettleSeconds);
            if (state.HasBattle) Fight();
            setup.Network.Offline = state.IsOffline;
            Advance(Step);
        }

        /// <param name="scale">Of the result, 1 is the real size of the device.</param>
        public RenderTexture Capture(PreviewDevice device, PreviewScreen screen, float scale = 1)
        {
            SetDevice(device);
            Reset();
            Advance(Step);
            screen.Open(_session, _app);
            Advance(SettleSeconds);
            Canvas.ForceUpdateCanvases();

            var picture = new RenderTexture(Mathf.RoundToInt(device.Size.x * scale), Mathf.RoundToInt(device.Size.y * scale), 24)
            {
                name = screen.Name,
                hideFlags = HideFlags.HideAndDontSave
            };
            _camera.targetTexture = picture;
            _camera.orthographicSize = _canvas.rect.height / 2;
            _camera.Render();
            _camera.targetTexture = null;
            return picture;
        }

        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
            UiTween.IsMotionReduced = false;
            UiTween.Tick(0); // drops the tweens of the destroyed objects
        }

        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().Select(root => root.GetComponent<T>()).FirstOrDefault(component => component != null);

        private void PrepareCamera()
        {
            // an overlay canvas can't be drawn into a texture
            _canvas.GetComponent<CanvasScaler>().enabled = false;
            _canvas.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            _canvas.pivot = Vector2.one / 2;
            _canvas.position = Vector3.zero;
            _canvas.localScale = Vector3.one;
            _camera.scene = _scene;
            _camera.cullingMask = ~0;
            _camera.orthographic = true;
            _camera.transform.position = Vector3.back * 100;
        }

        /// <summary>The views move their children while they run, which Unity allows only outside prefab instances.</summary>
        private static void UnpackPrefabs(Transform parent)
        {
            foreach (Transform child in parent)
            {
                if (PrefabUtility.IsAnyPrefabInstanceRoot(child.gameObject))
                    PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                else
                    UnpackPrefabs(child);
            }
        }

        private void SetDevice(PreviewDevice device)
        {
            _canvas.sizeDelta = (Vector2)device.Size * device.CanvasScale;
            ScreenShape.Set(device.Size, device.SafeArea);
        }

        private void Reset()
        {
            _session.Screens.CloseAll();
            _session.NetLab.Close();
            _session.Viewport.JumpTo(_session.Client.Nodes[_session.Client.HomeId].Position, MapPresenter.CloseZoom);
        }

        private void Fight()
        {
            var client = _session.Client;
            Attack();
            for (var i = 0; i < 600 && client.Reports.Count == 0; i++) Advance(Step);
            Attack();
            Advance(1);

            void Attack()
            {
                var camp = PreviewScreen.Nearest(_session, PreviewScreen.IsEnemyCamp);
                client.Dispatch(camp.Id, OrderPlan.Create(client, camp.Id, _now).Army);
            }
        }

        private void Advance(float seconds)
        {
            for (var time = 0f; time < seconds; time += Step)
            {
                _now += Step;
                _session.Tick(_now, Step);
            }
            WakeViews();
        }

        /// <summary>Calls Awake and OnEnable, which Unity skips outside Play Mode. New rows and markers appear all the time.</summary>
        private void WakeViews()
        {
            foreach (var view in _canvas.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!view.runInEditMode && view.GetType().Assembly == typeof(AppRoot).Assembly) view.runInEditMode = true;
            }
            // outside Play Mode they report a change every time they are redrawn
            foreach (var slider in _canvas.GetComponentsInChildren<Slider>(true)) slider.onValueChanged.RemoveAllListeners();
            foreach (var toggle in _canvas.GetComponentsInChildren<Toggle>(true)) toggle.onValueChanged.RemoveAllListeners();
        }
    }
}
