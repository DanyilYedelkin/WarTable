using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class AlliancePresenter
    {
        private const float StickSpeed = 2600f;

        private readonly GameClient _client;
        private readonly AllianceRoster _roster;
        private readonly ScreenStack _screens;
        private readonly AllianceScreen _screen;
        private readonly HudView _hud;

        private long _lastReadId = -1;

        public AlliancePresenter(GameClient client, AllianceRoster roster, ScreenStack screens, AllianceScreen screen, HudView hud)
        {
            _client = client;
            _roster = roster;
            _screens = screens;
            _screen = screen;
            _hud = hud;

            screens.Register(screen);
            hud._allianceButton.onClick.AddListener(Open);
            screen.TabClicked += ShowTab;
            screen.TopClicked += screen._ranking.ScrollToStart;
            screen.FindMeClicked += () => screen._ranking.CenterOn(roster.PlayerIndex);
            screen.RetryClicked += client.RetryFailedChat;
            screen.MessageEntered += Send;
            client.ChatChanged += OnChatChanged;
            client.ChatFailed += OnChatFailed;

            screen.SetOurRank(Loc.Format("alliance.rank", (roster.PlayerIndex + 1).ToString("N0"), roster.Count.ToString("N0")));
            screen._ranking.Setup(roster.Count, (row, index) => ((RankRow)row).Set(index + 1, roster[index]));
            screen._chat.Setup(client.Chat.Count, BindMessage);
            screen.SetFailedCount(0);
            screen.SetTab(AllianceTab.Ranking);
            ShowUnread();
        }

        private VirtualList VisibleList => _screen.Tab == AllianceTab.Ranking ? _screen._ranking : _screen._chat;
        private bool IsChatVisible => _screen.IsOpen && _screen.Tab == AllianceTab.Chat;

        public void Tick(float deltaTime)
        {
            if (!_screen.IsOpen) return;

            var list = VisibleList;
            list.Tick();
            var stick = GameInput.MapPan.y;
            if (Mathf.Abs(stick) > 0.15f) list.ScrollBy(-stick * StickSpeed * deltaTime);
            if (GameInput.PageStep != 0) list.ScrollByPages(GameInput.PageStep);
            _screen.Tick();
        }

        private void Open()
        {
            _screens.Open(_screen);
            ShowTab(_screen.Tab);
        }

        private void ShowTab(AllianceTab tab)
        {
            _screen.SetTab(tab);
            VisibleList.Tick(); // the screen could have been rotated on the other tab
            if (tab != AllianceTab.Chat) return;
            _screen._chat.ScrollToEnd();
            ShowUnread();
        }

        private void BindMessage(VirtualRow row, int index)
        {
            var entry = _client.Chat[index];
            ((ChatRow)row).Set(entry, _roster.ById(entry.Message.AuthorId).Name);
        }

        private void Send(string text)
        {
            if (!_client.SendChat(text)) return;
            _screen.ClearInput();
            _screen._chat.ScrollToEnd();
        }

        private void OnChatChanged()
        {
            // don't pull the player down if they scrolled up to read
            var follow = _screen._chat.IsAtEnd;
            _screen.SetFailedCount(_client.FailedChatCount);
            _screen._chat.SetCount(_client.Chat.Count);
            if (follow) _screen._chat.ScrollToEnd();
            ShowUnread();
        }

        private void OnChatFailed()
        {
            if (!IsChatVisible) _hud._toast.Show(Loc.Get("toast.chatfailed"), _screen._theme.Enemy);
        }

        private void ShowUnread()
        {
            var chat = _client.Chat;
            var unread = 0;
            for (var i = chat.Count - 1; i >= 0; i--)
            {
                var message = chat[i].Message;
                if (chat[i].State != ChatState.Delivered) continue;
                // history from before the first login is not unread
                if (IsChatVisible || _lastReadId < 0) _lastReadId = message.Id;
                if (message.Id <= _lastReadId) break;
                if (message.AuthorId != AllianceRoster.PlayerId) unread++;
            }

            _hud._allianceBadge.Set(unread);
        }
    }
}
