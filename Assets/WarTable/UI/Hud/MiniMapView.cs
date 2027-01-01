using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MiniMapView : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private const float MinFrameSize = 26f;

        [SerializeField] internal RawImage _map;
        [SerializeField] internal RectTransform _frame;
        [SerializeField] internal RectTransform _home;
        [SerializeField] internal RectTransform _attack;

        private float _worldSize;

        /// <summary>A tap. The map flies there.</summary>
        public event Action<Float2> Picked;
        /// <summary>The finger moves over the mini-map. The map follows at once.</summary>
        public event Action<Float2> Dragged;

        private float Scale => _map.rectTransform.rect.width / _worldSize;

        public void Bind(Material material, float worldSize, Float2 home)
        {
            _map.material = material;
            _worldSize = worldSize;
            _home.anchoredPosition = home.ToVector2() * Scale;
            SetAttack(null);
        }

        public void SetAttack(MapNode target)
        {
            _attack.gameObject.SetActive(target != null);
            if (target != null) _attack.anchoredPosition = target.Position.ToVector2() * Scale;
        }

        public void ShowView(MapViewport viewport)
        {
            var scale = Scale;
            var size = viewport.ViewSize.ToVector2() * (scale / viewport.Zoom);
            var world = _worldSize * scale;
            _frame.sizeDelta = new Vector2(Mathf.Clamp(size.x, MinFrameSize, world), Mathf.Clamp(size.y, MinFrameSize, world));
            _frame.anchoredPosition = viewport.Center.ToVector2() * scale;
        }

        public void OnPointerDown(PointerEventData eventData) => Picked?.Invoke(ToWorld(eventData.position));
        public void OnDrag(PointerEventData eventData) => Dragged?.Invoke(ToWorld(eventData.position));

        private Float2 ToWorld(Vector2 screen)
        {
            var map = _map.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(map, screen, null, out var local);
            return ((local - map.rect.min) / Scale).ToFloat2();
        }
    }
}
