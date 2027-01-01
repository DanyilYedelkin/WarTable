using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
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

        // both sides together leave the same width for the text
        private const float Indent = 90;
        private const float AvatarSpace = 74;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RectTransform _bubble;
        [SerializeField] internal TMP_Text _author;
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal TMP_Text _text;
        [SerializeField] internal RallyCard _card;
        [SerializeField] internal Image _avatar;
        [SerializeField] internal TMP_Text _initial;
        [SerializeField] internal Button _authorButton;

        private readonly TextBuffer _buffer = new TextBuffer(2);

        public static float HeightOf(ChatRuler ruler, string text, float width) =>
            HeightWith(ruler.HeightOf(text, width - Indent - SidePadding * 2));

        public static float HeightOf(Rally rally) =>
            HeightWith(rally != null && rally.IsActive ? RallyCard.ActiveHeight : RallyCard.FinishedHeight);

        private static float HeightWith(float content) => TextTop + content + TextBottom + Gap * 2;

        private int _authorId;

        public event Action<int> AuthorClicked;

        private void Awake() => _authorButton.onClick.AddListener(() => AuthorClicked?.Invoke(_authorId));

        public void Appear() => UiTween.Scale(_bubble, 0.92f, 1, 0.25f, 0, Ease.Back);

        public void Set(in ChatEntry entry, string author)
        {
            _authorId = entry.Message.AuthorId;
            var isOurs = _authorId == AllianceRoster.PlayerId;
            _bubble.offsetMin = new Vector2(isOurs ? Indent : AvatarSpace, _bubble.offsetMin.y);
            _bubble.offsetMax = new Vector2(isOurs ? 0 : AvatarSpace - Indent, _bubble.offsetMax.y);

            _avatar.gameObject.SetActive(!isOurs);
            if (!isOurs)
            {
                _avatar.color = UiTheme.AvatarColor(_authorId);
                _initial.SetText(_buffer.Clear().Append(author[0]));
            }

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
