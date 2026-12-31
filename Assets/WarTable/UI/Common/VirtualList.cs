using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Virtualized list with a fixed row height. Rows must not be selectable, because they get recycled.</summary>
    public sealed class VirtualList : MonoBehaviour
    {
        [SerializeField] internal ScrollRect _scroll;
        [SerializeField] internal VirtualRow _rowPrefab;
        [SerializeField] internal float _rowHeight;

        private readonly List<VirtualRow> _rows = new List<VirtualRow>();
        private VirtualWindow _window;
        private Action<VirtualRow, int> _bind;

        public bool IsAtEnd => _window.IsAtEnd;
        private float ViewHeight => _scroll.viewport.rect.height;

        public void Setup(int count, Action<VirtualRow, int> bind)
        {
            _bind = bind;
            _window = new VirtualWindow(_rowHeight);
            _scroll.onValueChanged.AddListener(_ => Refresh());
            SetCount(count);
        }

        /// <summary>Also rebinds all visible rows.</summary>
        public void SetCount(int count)
        {
            _window.Resize(count, ViewHeight);
            _scroll.content.sizeDelta = new Vector2(0, _window.ContentHeight);
            while (_rows.Count < _window.Capacity) _rows.Add(Instantiate(_rowPrefab, _scroll.content));
            foreach (var row in _rows)
            {
                row.Index = -1;
                row.gameObject.SetActive(false);
            }
            Refresh();
        }

        public void Tick()
        {
            if (Mathf.Approximately(ViewHeight, _window.ViewHeight)) return;
            var wasAtEnd = _window.IsAtEnd;
            SetCount(_window.Count);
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
                ((RectTransform)row.transform).anchoredPosition = new Vector2(0, -_window.TopOf(i));
                _bind(row, i);
            }
        }
    }
}
