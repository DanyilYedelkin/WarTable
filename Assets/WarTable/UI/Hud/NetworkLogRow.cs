using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class NetworkLogRow : VirtualRow
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RectTransform _arrow;
        [SerializeField] internal TMP_Text _time;
        [SerializeField] internal TMP_Text _subject;
        [SerializeField] internal TMP_Text _key;
        [SerializeField] internal TMP_Text _repeat;
        [SerializeField] internal TMP_Text _state;

        private readonly TextBuffer _text = new TextBuffer(16);

        public void Set(in NetworkEvent entry)
        {
            _arrow.localRotation = Quaternion.Euler(0, 0, ArrowAngle(entry));
            _time.SetText(_text.Clear().AppendDecimal(entry.Time));
            _subject.text = Loc.NetworkSubject(entry);
            _text.Clear();
            if (entry.Key > 0) _text.Append('#').AppendInt(entry.Key);
            _key.SetText(_text);
            _text.Clear();
            if (entry.Repeat > 1) _text.Append('x').AppendInt(entry.Repeat);
            _repeat.SetText(_text);
            _state.text = Loc.NetworkState(entry.State);
            _state.color = _theme.NetworkColor(entry.State);
        }

        /// <summary>Up to the server, down to the client, to the side for what the server does.</summary>
        private static float ArrowAngle(in NetworkEvent entry)
        {
            if (entry.State == NetworkState.Executed || entry.State == NetworkState.Repeated) return 0;
            var isAnswer = entry.State == NetworkState.Confirmed || entry.State == NetworkState.Rejected;
            return entry.Request != null && !isAnswer ? 90 : -90;
        }
    }
}
