using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class StatCell : MonoBehaviour, ITweenValue
    {
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _value;
        [SerializeField] internal CanvasGroup _group;

        private readonly TextBuffer _text = new TextBuffer();

        private long _amount;

        public void Set(Sprite icon, Color color, long amount)
        {
            _icon.sprite = icon;
            _icon.color = color;
            _amount = amount;
            SetTweenValue(amount);
            _group.alpha = amount > 0 ? 1f : 0.35f;
        }

        public void Reveal(float delay)
        {
            UiTween.Scale(transform, 0, 1, 0.3f, delay, Ease.Back);
            UiTween.Value(this, 0, _amount, 0.4f, delay);
        }

        public void SetTweenValue(float value)
        {
            _text.Clear().AppendCompact((long)value);
            _value.SetText(_text);
        }
    }
}
