using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MarkerView : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal Image _rim;
        [SerializeField] internal Image _stack;
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _label;

        private readonly TextBuffer _text = new TextBuffer(8);
        private MapNode _node;
        private int _count;

        internal int LastSeen { get; set; }

        public void Appear() => UiTween.Alpha(_group, 0, 1, 0.18f);

        public void Bind(MapNode node, int count, bool isHome)
        {
            if (ReferenceEquals(_node, node) && _count == count) return;
            _node = node;
            _count = count;

            var color = _theme.OwnerColor(node.Owner);
            _rim.color = color;
            _icon.color = color;
            _icon.sprite = _theme.NodeIcons[(int)node.Kind];
            _stack.enabled = count > 1;

            _text.Clear();
            if (count > 1) _text.Append('x');
            _text.AppendInt(count > 1 ? count : node.Level);
            _label.SetText(_text);
            transform.localScale = Vector3.one * (isHome ? 1.35f : 1f);
        }
    }
}
