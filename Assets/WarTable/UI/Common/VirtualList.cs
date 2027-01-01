using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Rows are recycled, so buttons inside them must have navigation turned off.</summary>
    public sealed class VirtualList : MonoBehaviour
    {
        [SerializeField] internal ScrollRect _scroll;
        [SerializeField] internal VirtualRow _rowPrefab;
        [Tooltip("The smallest height if rows differ.")]
        [SerializeField] internal float _rowHeight;

        private readonly List<VirtualRow> _rows = new List<VirtualRow>();
        private VirtualWindow _window;
        private Action<VirtualRow, int> _bind;
        private Action<VirtualRow> _created;
        private Func<int, float> _heightOf;
        private Vector2 _viewSize;

        public bool IsAtStart => _window.Offset <= 0;
        public bool IsAtEnd => _window.IsAtEnd;
        private Vector2 ViewSize => _scroll.viewport.rect.size;

        /// <param name="heightOf">Takes the index of an item and the width of the list. All rows are equal without it.</param>
        public void Setup(int count, Action<VirtualRow, int> bind, Func<int, float, float> heightOf = null, Action<VirtualRow> created = null)
        {
            _bind = bind;
            _created = created;
            if (heightOf != null) _heightOf = index => heightOf(index, _viewSize.x);
            _window = new VirtualWindow(_rowHeight);
            _scroll.onValueChanged.AddListener(_ => Refresh());
            SetCount(count);
        }

        /// <param name="isVisible">A hidden list only prepares the rows and must be rebound when it is shown.</param>
        public void SetCount(int count, bool isVisible = true)
        {
            _viewSize = ViewSize;
            _window.Resize(count, _viewSize.y, _heightOf);
            _scroll.content.sizeDelta = new Vector2(0, _window.ContentHeight);
            while (_rows.Count < _window.Capacity)
            {
                var row = Instantiate(_rowPrefab, _scroll.content);
                _created?.Invoke(row);
                _rows.Add(row);
            }
            foreach (var row in _rows)
            {
                row.Index = -1;
                row.gameObject.SetActive(false);
            }
            if (isVisible) Refresh();
        }

        public void Rebind() => SetCount(_window.Count);

        public void ForEachVisible(Action<VirtualRow> action)
        {
            foreach (var row in _rows)
            {
                if (row.Index >= 0) action(row);
            }
        }

        /// <summary>Null if the item is not on the screen.</summary>
        public VirtualRow Find(int index)
        {
            foreach (var row in _rows)
            {
                if (row.Index == index) return row;
            }
            return null;
        }

        public void Tick()
        {
            if (ViewSize == _viewSize) return;
            var wasAtEnd = _window.IsAtEnd;
            Rebind();
            ScrollTo(wasAtEnd ? _window.MaxOffset : _window.Offset);
        }

        public void ScrollBy(float distance) => ScrollTo(_window.Offset + distance);
        public void ScrollByPages(int pages) => ScrollBy(pages * (_window.ViewHeight - _rowHeight));
        public void ScrollToStart() => ScrollTo(0);
        public void ScrollToEnd() => ScrollTo(_window.MaxOffset);
        public void CenterOn(int index) => ScrollTo(_window.OffsetToCenter(index));

        private void ScrollTo(float offset)
        {
            _scroll.StopMovement();
            _scroll.content.anchoredPosition = new Vector2(0, _window.Clamp(offset));
            Refresh();
        }

        private void Refresh()
        {
            _window.ScrollTo(_scroll.content.anchoredPosition.y);
            for (var i = _window.First; i < _window.End; i++)
            {
                var row = _rows[i % _rows.Count];
                if (row.Index == i) continue;
                if (row.Index < 0) row.gameObject.SetActive(true);
                row.Index = i;
                var rect = (RectTransform)row.transform;
                rect.anchoredPosition = new Vector2(0, -_window.TopOf(i));
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, _window.HeightOf(i));
                _bind(row, i);
            }
        }
    }
}
