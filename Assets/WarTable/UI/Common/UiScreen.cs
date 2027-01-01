using System;
using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    /// <summary>Closing disables the canvas and keeps the hierarchy, so reopening is cheap.</summary>
    [RequireComponent(typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup))]
    public abstract class UiScreen : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RectTransform _body;
        [SerializeField] internal Selectable _firstSelected;
        [SerializeField, Optional] internal Button _closeButton;
        [Tooltip("Covers the map and closes the screen when tapped. Makes the screen modal.")]
        [SerializeField, Optional] internal Button _scrim;

        private Canvas _canvas;
        private GraphicRaycaster _raycaster;
        private CanvasGroup _group;
        private Action _onHidden;

        public event Action<UiScreen> CloseRequested;
        public event Action Closed;

        public bool IsOpen { get; private set; }
        public bool IsModal => _scrim != null;
        internal GameObject LastSelected { get; private set; }

        protected virtual void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _raycaster = GetComponent<GraphicRaycaster>();
            _group = GetComponent<CanvasGroup>();
            _onHidden = () => _canvas.enabled = false;
            if (_closeButton != null) _closeButton.onClick.AddListener(RequestClose);
            if (_scrim != null) _scrim.onClick.AddListener(RequestClose);

            _canvas.enabled = false;
            _raycaster.enabled = false;
            _group.alpha = 0;
            _group.interactable = false;
        }

        public void RequestClose() => CloseRequested?.Invoke(this);

        /// <summary>Return true to handle Back and stay open.</summary>
        internal virtual bool OnBack() => false;

        internal void Show()
        {
            if (IsOpen) return;
            IsOpen = true;
            LastSelected = null;
            _canvas.enabled = true;
            _raycaster.enabled = true;
            _group.interactable = true;
            UiTween.Alpha(_group, _group.alpha, 1, _theme.ShowDuration);
            Animate(true);
        }

        internal void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _raycaster.enabled = false;
            _group.interactable = false;
            UiTween.Alpha(_group, _group.alpha, 0, _theme.HideDuration, 0, _onHidden);
            Animate(false);
            Closed?.Invoke();
        }

        protected virtual void Animate(bool isShown)
        {
            if (isShown) UiTween.Position(_body, new Vector2(0, -_theme.SlideDistance), Vector2.zero, _theme.ShowDuration);
            else UiTween.Position(_body, _body.anchoredPosition, new Vector2(0, -_theme.SlideDistance * 0.5f), _theme.HideDuration);
        }

        internal void SetCovered(bool covered) => _group.interactable = IsOpen && !covered;

        internal void RememberSelection(GameObject selected) => LastSelected = selected;

        internal GameObject FocusTarget()
        {
            if (LastSelected != null && LastSelected.activeInHierarchy) return LastSelected;
            var canSelectFirst = _firstSelected.isActiveAndEnabled && _firstSelected.IsInteractable();
            return canSelectFirst || _closeButton == null ? _firstSelected.gameObject : _closeButton.gameObject;
        }
    }
}
