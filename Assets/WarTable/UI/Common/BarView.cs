using UnityEngine;

namespace WarTable.UI
{
    public sealed class BarView : MonoBehaviour, ITweenValue
    {
        [SerializeField] internal RectTransform _fill;
        [SerializeField] internal UnityEngine.UI.Graphic _fillGraphic;
        [SerializeField] internal bool _fromRight;

        private float _value = -1;

        public void SetTweenValue(float value) => Set(value);

        public void Set(float value)
        {
            value = Mathf.Clamp01(value);
            // skip sub-pixel changes, each one rebuilds the canvas
            if (Mathf.Abs(value - _value) < 0.001f && value > 0 && value < 1) return;
            if (value == _value) return;
            _value = value;
            _fill.anchorMin = new Vector2(_fromRight ? 1 - value : 0, 0);
            _fill.anchorMax = new Vector2(_fromRight ? 1 : value, 1);
        }

        public void SetColor(Color color) => _fillGraphic.color = color;
    }
}
