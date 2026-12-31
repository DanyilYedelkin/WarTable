using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class ChatRow : VirtualRow
    {
        internal const float Gap = 5;
        internal const float SidePadding = 24;
        internal const float TextTop = 46;
        internal const float TextBottom = 14;
        internal const float MinHeight = TextTop + 34 + TextBottom + Gap * 2;

        private const float Indent = 90;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RectTransform _bubble;
        [SerializeField] internal TMP_Text _author;
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal TMP_Text _text;
        [SerializeField] internal RallyCard _card;

        public static float HeightOf(ChatRuler ruler, string text, float width) =>
            HeightWith(ruler.HeightOf(text, width - Indent - SidePadding * 2));

        public static float HeightOf(Rally rally) =>
            HeightWith(rally != null && rally.IsActive ? RallyCard.ActiveHeight : RallyCard.FinishedHeight);

        private static float HeightWith(float content) => TextTop + content + TextBottom + Gap * 2;

        public void Set(in ChatEntry entry, string author)
        {
            var isOurs = entry.Message.AuthorId == AllianceRoster.PlayerId;
            _bubble.offsetMin = new Vector2(isOurs ? Indent : 0, _bubble.offsetMin.y);
            _bubble.offsetMax = new Vector2(isOurs ? 0 : -Indent, _bubble.offsetMax.y);

            _author.text = isOurs ? Loc.Get("alliance.you") : author;
            _author.color = isOurs ? _theme.Player : _theme.Accent;
            _card.gameObject.SetActive(entry.Message.RallyId != 0);
            _text.text = entry.Message.Text;
            _text.color = entry.State == ChatState.Delivered ? _theme.Text : _theme.TextMuted;
            _status.text = entry.State == ChatState.Delivered ? string.Empty
                : Loc.Get(entry.State == ChatState.Pending ? "chat.sending" : "chat.failed");
            _status.color = entry.State == ChatState.Failed ? _theme.Enemy : _theme.TextMuted;
        }
    }
}
