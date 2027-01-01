using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class ResourcePill : MonoBehaviour, ITweenValue
    {
        [SerializeField] internal TMP_Text _value;
        [SerializeField] internal RectTransform _icon;

        private readonly TextBuffer _text = new TextBuffer(16);
        private int _shown = -1;
        private int _target = -1;

        // zero is the state before the first snapshot
        public bool WillGrow(int amount) => _target > 0 && amount > _target;

        /// <param name="delay">Time until the loot icons arrive.</param>
        public void Set(int amount, float delay = 0)
        {
            if (_target == amount) return;
            var isFirst = _target < 0;
            if (WillGrow(amount) && delay <= 0) Bump();
            _target = amount;
            if (isFirst)
            {
                SetTweenValue(amount);
                return;
            }
            UiTween.Value(this, _shown, amount, 0.7f, delay);
        }

        public void Bump() => UiTween.Scale(_icon, 1.35f, 1f, 0.4f);

        public void SetTweenValue(float value)
        {
            // float loses precision on large values, so finish on the exact one
            var amount = Mathf.Approximately(value, _target) ? _target : Mathf.RoundToInt(value);
            if (amount == _shown) return;
            _shown = amount;
            _text.Clear().AppendCompact(amount);
            _value.SetText(_text);
        }
    }
}
