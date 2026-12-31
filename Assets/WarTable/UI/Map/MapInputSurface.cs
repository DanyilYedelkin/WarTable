using System;
using UnityEngine;
using UnityEngine.EventSystems;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MapInputSurface : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler
    {
        private const float WheelStep = 1.15f;
        private const float MinFlingSpeed = 250f;
        private const float MaxFlingSpeed = 6000f;

        private struct Pointer
        {
            public int Id;
            public Vector2 Position;
        }

        private readonly Pointer[] _pointers = new Pointer[2];
        private int _pointerCount;
        private bool _pinched;
        private Vector2 _velocity;
        private float _lastDragTime;
        private MapViewport _viewport;

        public event Action<Vector2> Tapped;

        public void Bind(MapViewport viewport) => _viewport = viewport;

        public void OnPointerDown(PointerEventData eventData)
        {
            _viewport.Stop();
            _velocity = Vector2.zero;
            if (_pointerCount == 0) _pinched = false;
            if (_pointerCount == _pointers.Length || IndexOf(eventData.pointerId) >= 0) return;
            _pointers[_pointerCount++] = new Pointer { Id = eventData.pointerId, Position = ToView(eventData.position) };
            if (_pointerCount == 2) _pinched = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            var index = IndexOf(eventData.pointerId);
            if (index < 0) return;
            _pointers[index] = _pointers[--_pointerCount];
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            // otherwise the map jumps by the drag threshold
            var index = IndexOf(eventData.pointerId);
            if (index >= 0) _pointers[index].Position = ToView(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            var index = IndexOf(eventData.pointerId);
            if (index < 0) return;

            var position = ToView(eventData.position);
            var previous = _pointers[index].Position;

            if (_pointerCount == 1)
            {
                _viewport.Pan((position - previous).ToFloat2());
                TrackVelocity(position - previous);
            }
            else
            {
                var other = _pointers[1 - index].Position;
                _viewport.Pan(((position - previous) * 0.5f).ToFloat2()); // the midpoint moves by half
                var before = Vector2.Distance(previous, other);
                var after = Vector2.Distance(position, other);
                if (before > 1f && after > 1f) _viewport.ZoomAt(after / before, ((position + other) * 0.5f).ToFloat2());
            }
            _pointers[index].Position = position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            // no fling if the finger stopped before release
            var fresh = Time.unscaledTime - _lastDragTime < 0.06f;
            if (_pinched || !fresh || _velocity.magnitude < MinFlingSpeed) return;
            _viewport.Fling(Vector2.ClampMagnitude(_velocity, MaxFlingSpeed).ToFloat2());
        }

        public void OnScroll(PointerEventData eventData)
        {
            // wheel step differs between input backends
            var steps = Mathf.Clamp(eventData.scrollDelta.y, -1f, 1f);
            _viewport.ZoomAt(Mathf.Pow(WheelStep, steps), ToView(eventData.position).ToFloat2());
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging || _pinched) return;
            Tapped?.Invoke(ToView(eventData.position));
        }

        private void OnDisable() => _pointerCount = 0;

        private void TrackVelocity(Vector2 delta)
        {
            var elapsed = Mathf.Max(Time.unscaledTime - _lastDragTime, Time.unscaledDeltaTime, 0.001f);
            _velocity = Vector2.Lerp(_velocity, delta / elapsed, 0.4f);
            _lastDragTime = Time.unscaledTime;
        }

        private int IndexOf(int pointerId)
        {
            for (var i = 0; i < _pointerCount; i++)
            {
                if (_pointers[i].Id == pointerId) return i;
            }
            return -1;
        }

        private Vector2 ToView(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screen, null, out var local);
            return local;
        }
    }
}
