using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Resource counter that counts up to a new value instead of jumping.</summary>
    public sealed class ResourcePill : MonoBehaviour, ITweenValue
    {
        [SerializeField] internal TMP_Text _value;
        [SerializeField] internal RectTransform _icon;

        private readonly TextBuffer _text = new TextBuffer(16);
        private int _shown = -1;
        private int _target = -1;

        public void Set(int amount)
        {
            if (_target == amount) return;
            var isFirst = _target < 0;
            var grows = amount > _target;
            _target = amount;
            if (isFirst)
            {
                SetTweenValue(amount);
                return;
            }
            UiTween.Value(this, _shown, amount, 0.7f);
            if (grows) UiTween.Scale(_icon, 1.35f, 1f, 0.4f);
        }

        public void SetTweenValue(float value)
        {
            // A float cannot hold large integers exactly, so the final step takes the real number.
            var amount = Mathf.Approximately(value, _target) ? _target : Mathf.RoundToInt(value);
            if (amount == _shown) return;
            _shown = amount;
            _text.Clear().AppendCompact(amount);
            _value.SetCharArray(_text.Chars, 0, _text.Length);
        }
    }
}
