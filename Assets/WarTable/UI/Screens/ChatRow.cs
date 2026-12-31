using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class ChatRow : VirtualRow
    {
        private const float Indent = 90;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RectTransform _bubble;
        [SerializeField] internal TMP_Text _author;
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal TMP_Text _text;

        public void Set(in ChatEntry entry, string author)
        {
            var isOurs = entry.Message.AuthorId == AllianceRoster.PlayerId;
            _bubble.offsetMin = new Vector2(isOurs ? Indent : 0, _bubble.offsetMin.y);
            _bubble.offsetMax = new Vector2(isOurs ? 0 : -Indent, _bubble.offsetMax.y);

            _author.text = isOurs ? Loc.Get("alliance.you") : author;
            _author.color = isOurs ? _theme.Player : _theme.Accent;
            _text.text = entry.Message.Text;
            _text.color = entry.State == ChatState.Delivered ? _theme.Text : _theme.TextMuted;
            _status.text = entry.State == ChatState.Delivered ? string.Empty
                : Loc.Get(entry.State == ChatState.Pending ? "chat.sending" : "chat.failed");
            _status.color = entry.State == ChatState.Failed ? _theme.Enemy : _theme.TextMuted;
        }
    }
}
