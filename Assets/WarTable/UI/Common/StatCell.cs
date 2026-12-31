using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Icon with a number: troops in a garrison, resources in the loot.</summary>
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
            _value.SetCharArray(_text.Chars, 0, _text.Length);
            _group.alpha = value > 0 ? 1f : 0.35f;
        }
    }
}
