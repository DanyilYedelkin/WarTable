using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>The player: level of the base and power of the whole army.</summary>
    public sealed class CommanderView : MonoBehaviour, ITweenValue
    {
        [SerializeField] internal Button _button;
        [SerializeField] internal TMP_Text _level;
        [SerializeField] internal TMP_Text _power;

        private readonly TextBuffer _text = new TextBuffer(16);
        private long _shown = -1;

        public void Set(int level, long power)
        {
            _level.SetText(_text.Clear().AppendInt(level));
            if (power == _shown) return;
            // zero is the state before the first snapshot
            UiTween.Value(this, _shown > 0 ? _shown : power, power, 0.7f);
            _shown = power;
        }

        public void SetTweenValue(float value) => _power.SetText(_text.Clear().AppendInt((long)value));
    }
}
