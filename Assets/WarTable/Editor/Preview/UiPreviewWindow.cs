using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace WarTable.EditorTools
{
    /// <summary>All screens of the game on the chosen device and in the chosen state, next to the findings of the validator.</summary>
    public sealed class UiPreviewWindow : EditorWindow
    {
        private const string PrefabFolder = "Assets/WarTable";
        private const float CardHeight = 420;
        private const float CardScale = 0.5f;
        private const float IssuesWidth = 340;

        [SerializeField] private int _device;
        [SerializeField] private int _state = 1;

        private readonly List<RenderTexture> _pictures = new List<RenderTexture>();
        private PreviewStage _stage;
        private RenderTexture _enlarged;
        private int _enlargedScreen = -1;

        private HelpBox _message;
        private ScrollView _gallery;
        private Image _large;
        private Label _issuesTitle;
        private ListView _issues;

        [MenuItem("War Table/UI Preview", priority = 1)]
        private static void Open() => GetWindow<UiPreviewWindow>("UI Preview").minSize = new Vector2(760, 480);

        private void CreateGUI()
        {
            var toolbar = new VisualElement { style = { flexDirection = FlexDirection.Row, paddingTop = 4, paddingBottom = 4 } };
            toolbar.Add(Choice("Device", PreviewDevice.All.Select(device => device.Name), _device, index => _device = index, newStage: false));
            toolbar.Add(Choice("State", PreviewState.All.Select(state => state.Name), _state, index => _state = index, newStage: true));
            toolbar.Add(new Button(() => Refresh(newStage: true)) { text = "Refresh" });
            rootVisualElement.Add(toolbar);

            _message = new HelpBox(string.Empty, HelpBoxMessageType.Info);
            rootVisualElement.Add(_message);

            var content = new VisualElement { style = { flexDirection = FlexDirection.Row, flexGrow = 1 } };
            _gallery = new ScrollView { style = { flexGrow = 1, flexBasis = 0 } };
            _gallery.contentContainer.style.flexDirection = FlexDirection.Row;
            _gallery.contentContainer.style.flexWrap = Wrap.Wrap;
            content.Add(_gallery);
            _large = new Image { scaleMode = ScaleMode.ScaleToFit, tooltip = "Click to see all screens", style = { flexGrow = 1, flexBasis = 0 } };
            _large.RegisterCallback<ClickEvent>(_ => Enlarge(-1));
            content.Add(_large);
            content.Add(CreateIssues());
            rootVisualElement.Add(content);

            rootVisualElement.schedule.Execute(() => Refresh(newStage: true));
        }

        private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            CloseStage();
        }

        private VisualElement Choice(string label, IEnumerable<string> names, int selected, Action<int> changed, bool newStage)
        {
            var field = new DropdownField(label, names.ToList(), selected);
            field.labelElement.style.minWidth = 50;
            field.style.width = 290;
            field.RegisterValueChangedCallback(_ =>
            {
                changed(field.index);
                Refresh(newStage);
            });
            return field;
        }

        private VisualElement CreateIssues()
        {
            var panel = new VisualElement { style = { width = IssuesWidth, paddingLeft = 8, paddingRight = 8 } };
            _issuesTitle = new Label { style = { unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } };
            panel.Add(_issuesTitle);
            _issues = new ListView
            {
                virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                makeItem = () => new Label { style = { whiteSpace = WhiteSpace.Normal, paddingTop = 4, paddingBottom = 4 } },
                bindItem = (element, index) => ((Label)element).text = _issues.itemsSource[index].ToString(),
                style = { flexGrow = 1 }
            };
            _issues.selectionChanged += SelectObject;
            panel.Add(_issues);
            return panel;
        }

        private static void SelectObject(IEnumerable<object> selection)
        {
            if (!(selection.FirstOrDefault() is UiValidator.Issue issue)) return;
            Selection.activeObject = issue.Object;
            EditorGUIUtility.PingObject(issue.Prefab);
        }

        private void Refresh(bool newStage)
        {
            if (newStage) CloseStage();
            var isPlaying = EditorApplication.isPlayingOrWillChangePlaymode;
            if (!isPlaying) _stage ??= PreviewStage.Open(PreviewState.All[_state]);
            _message.text = isPlaying ? "Leave Play Mode to see the preview." : "Run War Table > Build Project first.";
            _message.style.display = _stage == null ? DisplayStyle.Flex : DisplayStyle.None;
            if (_stage == null) return;

            TakePictures();
            Enlarge(_enlargedScreen);
            ShowIssues();
        }

        private void TakePictures()
        {
            ReleasePictures();
            var device = PreviewDevice.All[_device];
            for (var i = 0; i < PreviewScreen.All.Length; i++)
            {
                var index = i;
                var picture = _stage.Capture(device, PreviewScreen.All[i], CardScale);
                _pictures.Add(picture);

                var card = new VisualElement { style = { marginLeft = 6, marginRight = 6, marginBottom = 10 } };
                var height = device.Size.x > device.Size.y ? CardHeight / 2 : CardHeight;
                card.Add(new Label(PreviewScreen.All[i].Name) { style = { marginBottom = 2 } });
                card.Add(new Image { image = picture, style = { height = height, width = height * device.Size.x / device.Size.y } });
                card.tooltip = "Click to enlarge";
                card.RegisterCallback<ClickEvent>(_ => Enlarge(index));
                _gallery.Add(card);
            }
        }

        /// <param name="screen">-1 returns to the gallery.</param>
        private void Enlarge(int screen)
        {
            Release(ref _enlarged);
            _enlargedScreen = screen;
            if (screen >= 0) _enlarged = _stage.Capture(PreviewDevice.All[_device], PreviewScreen.All[screen]);
            _large.image = _enlarged;
            _large.style.display = screen >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _gallery.style.display = screen >= 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void ShowIssues()
        {
            var issues = UiValidator.ValidateFolder(PrefabFolder);
            _issuesTitle.text = issues.Count == 0 ? "No issues in the prefabs" : $"Issues in the prefabs: {issues.Count}";
            _issues.itemsSource = issues;
            _issues.RefreshItems();
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            // the game uses the same static state as the preview
            if (change == PlayModeStateChange.ExitingEditMode) CloseStage();
            else if (change == PlayModeStateChange.EnteredEditMode) Refresh(newStage: true);
        }

        private void CloseStage()
        {
            ReleasePictures();
            _stage?.Dispose();
            _stage = null;
        }

        private void ReleasePictures()
        {
            _gallery?.Clear();
            for (var i = 0; i < _pictures.Count; i++)
            {
                var picture = _pictures[i];
                Release(ref picture);
            }
            _pictures.Clear();
            Release(ref _enlarged);
        }

        private static void Release(ref RenderTexture picture)
        {
            if (picture != null) DestroyImmediate(picture);
            picture = null;
        }
    }
}
