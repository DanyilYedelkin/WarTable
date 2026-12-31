using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>One troop type on the dispatch screen: slider plus fine-tuning buttons.</summary>
    public sealed class TroopRow : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _name;
        [SerializeField] internal TMP_Text _count;
        [SerializeField] internal Slider _slider;
        [SerializeField] internal Button _minus;
        [SerializeField] internal Button _plus;

        private readonly TextBuffer _text = new TextBuffer(24);

        public event Action<TroopType, int> CountChanged;

        public TroopType Type { get; private set; }

        private void Awake()
        {
            _slider.wholeNumbers = true;
            _slider.onValueChanged.AddListener(value =>
            {
                ShowCount();
                CountChanged?.Invoke(Type, (int)value);
            });
            _minus.onClick.AddListener(() => _slider.value -= Step);
            _plus.onClick.AddListener(() => _slider.value += Step);
        }

        private float Step => Mathf.Max(1, Mathf.Floor(_slider.maxValue / 20));

        public void Setup(TroopType type, int available)
        {
            Type = type;
            _icon.sprite = _theme.TroopIcons[(int)type];
            _name.text = Loc.Troop(type);
            _slider.minValue = 0;
            _slider.maxValue = Mathf.Max(1, available); // a zero-length slider divides by zero
            _slider.interactable = available > 0;
            _minus.interactable = available > 0;
            _plus.interactable = available > 0;
            _group.alpha = available > 0 ? 1f : 0.45f;
        }

        public void SetCount(int count)
        {
            _slider.SetValueWithoutNotify(count);
            ShowCount();
        }

        private void ShowCount()
        {
            _text.Clear().AppendInt((int)_slider.value).Append(" / ").AppendInt(_slider.interactable ? (int)_slider.maxValue : 0);
            _count.SetCharArray(_text.Chars, 0, _text.Length);
        }
    }
}
