using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    public enum AllianceTab
    {
        Ranking,
        Chat
    }

    public sealed class AllianceScreen : UiScreen
    {
        [SerializeField] internal Button _rankingTab;
        [SerializeField] internal Button _chatTab;
        [SerializeField] internal GameObject _rankingMark;
        [SerializeField] internal GameObject _chatMark;
        [SerializeField] internal GameObject _rankingPanel;
        [SerializeField] internal GameObject _chatPanel;

        [Header("Ranking")]
        [SerializeField] internal VirtualList _ranking;
        [SerializeField] internal TMP_Text _ourRank;
        [SerializeField] internal Button _topButton;
        [SerializeField] internal Button _findMeButton;

        [Header("Chat")]
        [SerializeField] internal VirtualList _chat;
        [SerializeField] internal Button _retryButton;
        [SerializeField] internal TMP_Text _retryLabel;
        [SerializeField] internal TextField _input;
        [SerializeField] internal Button _sendButton;
        [SerializeField] internal ChatRuler _ruler;
        [SerializeField] internal Button _rallyButton;
        [SerializeField] internal TMP_Text _rallyLabel;
        [Tooltip("Space under the messages without the optional buttons, and the space each of them takes.")]
        [SerializeField] internal float _chatBottom;
        [SerializeField] internal float _optionalButtonHeight;

        private bool _wasTyping;

        public event Action<AllianceTab> TabClicked;
        public event Action TopClicked;
        public event Action FindMeClicked;
        public event Action RetryClicked;
        public event Action RallyClicked;
        public event Action<string> MessageEntered;

        public AllianceTab Tab { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            _rankingTab.onClick.AddListener(() => TabClicked?.Invoke(AllianceTab.Ranking));
            _chatTab.onClick.AddListener(() => TabClicked?.Invoke(AllianceTab.Chat));
            _topButton.onClick.AddListener(() => TopClicked?.Invoke());
            _findMeButton.onClick.AddListener(() => FindMeClicked?.Invoke());
            _retryButton.onClick.AddListener(() => RetryClicked?.Invoke());
            _rallyButton.onClick.AddListener(() => RallyClicked?.Invoke());
            _sendButton.onClick.AddListener(() => MessageEntered?.Invoke(_input.text));
            _input.onSubmit.AddListener(OnSubmit);
            // selecting with a gamepad must not open the on-screen keyboard
            _input.shouldActivateOnSelect = false;
        }

        public void SetTab(AllianceTab tab)
        {
            Tab = tab;
            _rankingPanel.SetActive(tab == AllianceTab.Ranking);
            _chatPanel.SetActive(tab == AllianceTab.Chat);
            _rankingMark.SetActive(tab == AllianceTab.Ranking);
            _chatMark.SetActive(tab == AllianceTab.Chat);
        }

        public void SetOurRank(string text) => _ourRank.text = text;

        public void SetFailedCount(int count)
        {
            _retryButton.gameObject.SetActive(count > 0);
            if (count > 0) _retryLabel.text = Loc.Format("chat.retry", count);
            StackOptionalButtons();
        }

        /// <param name="title">Null if there is no active rally.</param>
        public void SetRally(string title)
        {
            _rallyButton.gameObject.SetActive(title != null);
            if (title != null) _rallyLabel.text = title;
            StackOptionalButtons();
        }

        private void StackOptionalButtons()
        {
            var bottom = _chatBottom;
            bottom = PlaceOptional(_retryButton, bottom);
            bottom = PlaceOptional(_rallyButton, bottom);
            var frame = (RectTransform)_chat.transform;
            frame.offsetMin = new Vector2(frame.offsetMin.x, bottom);

            // automatic navigation jumps from Send straight to the close button
            var above = _retryButton.gameObject.activeSelf ? _retryButton : _rallyButton.gameObject.activeSelf ? _rallyButton : _chatTab;
            _input.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = above, selectOnRight = _sendButton };
            _sendButton.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = above, selectOnLeft = _input };
        }

        private float PlaceOptional(Button button, float bottom)
        {
            if (!button.gameObject.activeSelf) return bottom;
            var rect = (RectTransform)button.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, bottom);
            return bottom + _optionalButtonHeight;
        }

        public void ClearInput() => _input.text = string.Empty;

        /// <summary>Must run after ScreenStack.Tick, see OnBack.</summary>
        public void Tick() => _wasTyping = _input.isFocused;

        internal override bool OnBack()
        {
            // TMP also handles Esc and may already have dropped the focus this frame
            if (!_wasTyping) return false;
            _wasTyping = false;
            _input.DeactivateInputField();
            return true;
        }

        private void OnSubmit(string text)
        {
            MessageEntered?.Invoke(text);
            if (!TouchScreenKeyboard.isSupported) _input.ActivateInputField();
        }
    }
}
