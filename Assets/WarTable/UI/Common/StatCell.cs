using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class StatCell : MonoBehaviour
    {
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _value;
        [SerializeField] internal CanvasGroup _group;

        private readonly TextBuffer _text = new TextBuffer();

        public void Set(Sprite icon, long value)
        {
            _icon.sprite = icon;
            _text.Clear().AppendCompact(value);
            _value.SetText(_text);
            _group.alpha = value > 0 ? 1f : 0.35f;
        }
    }
}
