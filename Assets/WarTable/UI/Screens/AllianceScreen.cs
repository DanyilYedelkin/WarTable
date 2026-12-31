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
        [Tooltip("Space under the messages: normally, and while the retry button is there.")]
        [SerializeField] internal float _chatBottom;
        [SerializeField] internal float _chatBottomWithRetry;

        private bool _wasTyping;

        public event Action<AllianceTab> TabClicked;
        public event Action TopClicked;
        public event Action FindMeClicked;
        public event Action RetryClicked;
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
            var frame = (RectTransform)_chat.transform;
            frame.offsetMin = new Vector2(frame.offsetMin.x, count > 0 ? _chatBottomWithRetry : _chatBottom);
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
