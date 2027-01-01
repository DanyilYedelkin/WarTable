using System;
using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    public sealed class LootIconView : MonoBehaviour, ITweenValue
    {
        public const float Duration = 0.7f;

        [SerializeField] internal Image _icon;

        private Vector2 _from;
        private Vector2 _bend;
        private Vector2 _to;

        public void Fly(Sprite icon, Color color, Vector2 from, Vector2 bend, Vector2 to, float delay, Action landed)
        {
            _icon.sprite = icon;
            _icon.color = color;
            _from = from;
            _bend = bend;
            _to = to;
            UiTween.Value(this, 0, 1, Duration, delay, Ease.Linear, landed);
        }

        public void SetTweenValue(float value)
        {
            var t = value * value * (3 - 2 * value);
            var rect = (RectTransform)transform;
            rect.anchoredPosition = Vector2.Lerp(Vector2.Lerp(_from, _bend, t), Vector2.Lerp(_bend, _to, t), t);
            rect.localScale = Vector3.one * Mathf.Min(1, value * 6); // invisible until it starts
        }
    }
}
