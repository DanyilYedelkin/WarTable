using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>One troop type in the report: our side grows to the left of the icon, theirs to the right.</summary>
    public sealed class LossRow : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal Image _icon;
        [SerializeField] internal BarView _ourSent;
        [SerializeField] internal BarView _ourLeft;
        [SerializeField] internal BarView _theirSent;
        [SerializeField] internal BarView _theirLeft;
        [SerializeField] internal TMP_Text _ourText;
        [SerializeField] internal TMP_Text _theirText;

        private readonly TextBuffer _text = new TextBuffer(24);

        public void Set(TroopType type, int ours, int ourLosses, int theirs, int theirLosses, int scale, float delay)
        {
            _icon.sprite = _theme.TroopIcons[(int)type];
            Side(_ourSent, _ourLeft, _ourText, ours, ourLosses, scale, delay);
            Side(_theirSent, _theirLeft, _theirText, theirs, theirLosses, scale, delay);
        }

        private void Side(BarView sent, BarView left, TMP_Text label, int count, int losses, int scale, float delay)
        {
            // Bars start at full strength and the losses burn off.
            var full = count / (float)scale;
            sent.Set(full);
            if (_theme.ReducedMotion) left.Set((count - losses) / (float)scale);
            else UiTween.Value(left, full, (count - losses) / (float)scale, 0.7f, delay);

            _text.Clear().AppendInt(count - losses);
            if (losses > 0) _text.Append("  -").AppendInt(losses);
            label.SetCharArray(_text.Chars, 0, _text.Length);
        }
    }
}
