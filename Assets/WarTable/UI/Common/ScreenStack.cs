using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WarTable.UI
{
    /// <summary>
    /// Owns the order of open screens, the Back button and gamepad focus. Focus is never lost:
    /// a closed screen gives it back to whatever had it before.
    /// </summary>
    public sealed class ScreenStack
    {
        private readonly List<UiScreen> _open = new List<UiScreen>();
        private readonly CanvasGroup _hud;
        private readonly Selectable _hudFocus;
        private GameObject _hudSelected;

        public ScreenStack(CanvasGroup hud, Selectable hudFocus)
        {
            _hud = hud;
            _hudFocus = hudFocus;
        }

        public bool IsEmpty => _open.Count == 0;
        private UiScreen Top => _open.Count > 0 ? _open[_open.Count - 1] : null;

        public void Register(UiScreen screen) => screen.CloseRequested += Close;

        public void Open(UiScreen screen)
        {
            if (screen.IsOpen) return;

            var selected = Selected;
            if (Top != null) Top.RememberSelection(selected);
            else _hudSelected = selected;

            _open.Add(screen);
            screen.Show();
            Refresh();
        }

        public void Close(UiScreen screen)
        {
            if (!_open.Remove(screen)) return;
            screen.Hide();
            Refresh();
        }

        public void CloseAll()
        {
            for (var i = _open.Count - 1; i >= 0; i--) _open[i].Hide();
            _open.Clear();
            Refresh();
        }

        public void Tick()
        {
            if (GameInput.BackPressed && Top != null) Close(Top);

            if (!GameInput.IsNavigating) return;
            var selected = Selected;
            if (selected == null || !selected.activeInHierarchy) Select(FocusTarget());
        }

        private void Refresh()
        {
            var covered = false;
            for (var i = _open.Count - 1; i >= 0; i--)
            {
                _open[i].SetCovered(covered);
                covered |= _open[i].IsModal;
            }
            _hud.interactable = !covered;
            Select(GameInput.IsNavigating ? FocusTarget() : null);
        }

        private GameObject FocusTarget()
        {
            if (Top != null) return Top.FocusTarget();
            return _hudSelected != null && _hudSelected.activeInHierarchy ? _hudSelected : _hudFocus.gameObject;
        }

        private static GameObject Selected => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        private static void Select(GameObject target)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target);
        }
    }
}
