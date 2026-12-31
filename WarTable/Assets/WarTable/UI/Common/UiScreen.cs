using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WarTable.UI
{
    /// <summary>
    /// Base of every panel that opens and closes. Hidden screens keep their hierarchy and only switch off the
    /// canvas: reopening costs no layout and no instantiation.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup))]
    public abstract class UiScreen : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RectTransform _body;
        [SerializeField] internal Selectable _firstSelected;
        [SerializeField] internal Button _closeButton;
        [Tooltip("Covers the map and closes the screen when tapped. Makes the screen modal.")]
        [SerializeField, Optional] internal Button _scrim;

        private Canvas _canvas;
        private GraphicRaycaster _raycaster;
        private CanvasGroup _group;
        private Action _onHidden;

        public event Action<UiScreen> CloseRequested;

        public bool IsOpen { get; private set; }
        /// <summary>A modal screen blocks everything under it.</summary>
        public bool IsModal => _scrim != null;
        internal GameObject LastSelected { get; private set; }

        protected virtual void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _raycaster = GetComponent<GraphicRaycaster>();
            _group = GetComponent<CanvasGroup>();
            _onHidden = () => _canvas.enabled = false;
            _closeButton.onClick.AddListener(RequestClose);
            if (_scrim != null) _scrim.onClick.AddListener(RequestClose);

            _canvas.enabled = false;
            _raycaster.enabled = false;
            _group.alpha = 0;
            _group.interactable = false;
        }

        public void RequestClose() => CloseRequested?.Invoke(this);

        internal void Show()
        {
            if (IsOpen) return;
            IsOpen = true;
            LastSelected = null;
            _canvas.enabled = true;
            _raycaster.enabled = true;
            _group.interactable = true;
            UiTween.Alpha(_group, _group.alpha, 1, _theme.ShowDuration);
            if (_theme.ReducedMotion) _body.anchoredPosition = Vector2.zero;
            else UiTween.Position(_body, new Vector2(0, -_theme.SlideDistance), Vector2.zero, _theme.ShowDuration);
        }

        internal void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            _raycaster.enabled = false; // no taps on a panel that is already leaving
            _group.interactable = false;
            UiTween.Alpha(_group, _group.alpha, 0, _theme.HideDuration, 0, _onHidden);
            if (!_theme.ReducedMotion)
                UiTween.Position(_body, _body.anchoredPosition, new Vector2(0, -_theme.SlideDistance * 0.5f), _theme.HideDuration);
        }

        internal void SetCovered(bool covered) => _group.interactable = IsOpen && !covered;

        internal void RememberSelection(GameObject selected) => LastSelected = selected;

        internal GameObject FocusTarget()
        {
            if (LastSelected != null && LastSelected.activeInHierarchy) return LastSelected;
            return _firstSelected != null && _firstSelected.IsInteractable() ? _firstSelected.gameObject : _closeButton.gameObject;
        }

        protected static void Focus(Selectable target)
        {
            if (GameInput.IsNavigating && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target.gameObject);
        }
    }
}
