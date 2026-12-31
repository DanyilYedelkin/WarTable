using System;
using System.Collections.Generic;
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

        private readonly Dictionary<long, RallyState> _seenRallies = new Dictionary<long, RallyState>();
        private readonly Action<VirtualRow> _tickCard;

        private long _lastReadId = -1;
        private double _now;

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
            client.PlayerChanged += OnPlayerChanged;
            screen.RallyClicked += OpenLatestRally;
            _tickCard = row => ((ChatRow)row)._card.Tick(_now);

            screen.SetOurRank(Loc.Format("alliance.rank", (roster.PlayerIndex + 1).ToString("N0"), roster.Count.ToString("N0")));
            screen._ranking.Setup(roster.Count, (row, index) => ((RankRow)row).Set(index + 1, roster[index]));
            screen._chat.Setup(client.Chat.Count, BindMessage, MeasureMessage, ListenToCard);
            screen.SetFailedCount(0);
            screen.SetRally(null);
            screen.SetTab(AllianceTab.Ranking);
            ShowUnread();
        }

        public event Action<Rally> RallyOpened;
        public event Action<Rally> RallyActionClicked;

        private VirtualList VisibleList => _screen.Tab == AllianceTab.Ranking ? _screen._ranking : _screen._chat;
        private bool IsChatVisible => _screen.IsOpen && _screen.Tab == AllianceTab.Chat;

        public void Tick(double now, float deltaTime)
        {
            _now = now;
            if (!_screen.IsOpen) return;
            if (IsChatVisible) _screen._chat.ForEachVisible(_tickCard);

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
            _screen._chat.Rebind(); // rows are not filled while the chat is hidden
            _screen._chat.ScrollToEnd();
            ShowUnread();
        }

        private void BindMessage(VirtualRow row, int index)
        {
            var entry = _client.Chat[index];
            var chatRow = (ChatRow)row;
            chatRow.Set(entry, _roster.ById(entry.Message.AuthorId).Name);
            if (entry.Message.RallyId == 0) return;

            var rally = _client.FindRally(entry.Message.RallyId);
            chatRow._card.Set(rally, rally != null ? _client.Nodes[rally.TargetId] : null, _client.IsSendingRallyOrder(entry.Message.RallyId));
            chatRow._card.Tick(_now);
        }

        private float MeasureMessage(int index, float width)
        {
            var message = _client.Chat[index].Message;
            return message.RallyId != 0
                ? ChatRow.HeightOf(_client.FindRally(message.RallyId))
                : ChatRow.HeightOf(_screen._ruler, message.Text, width);
        }

        private void ListenToCard(VirtualRow row)
        {
            var card = ((ChatRow)row)._card;
            card.Opened += rally => RallyOpened?.Invoke(rally);
            card.ActionClicked += rally => RallyActionClicked?.Invoke(rally);
        }

        private void OpenLatestRally()
        {
            var rally = LatestActiveRally();
            if (rally != null) RallyOpened?.Invoke(rally);
        }

        private Rally LatestActiveRally()
        {
            for (var i = _client.Rallies.Count - 1; i >= 0; i--)
            {
                if (_client.Rallies[i].IsActive) return _client.Rallies[i];
            }
            return null;
        }

        private void OnPlayerChanged()
        {
            for (var i = 0; i < _client.Rallies.Count; i++) NotifyAbout(_client.Rallies[i]);
            var latest = LatestActiveRally();
            _screen.SetRally(latest != null ? Loc.Format("rally.title", Loc.NodeTitle(_client.Nodes[latest.TargetId])) : null);
            if (IsChatVisible) _screen._chat.Rebind();
        }

        private void NotifyAbout(Rally rally)
        {
            // wait for the server before announcing anything
            if (_client.IsSendingRallyOrder(rally.Id)) return;
            var isKnown = _seenRallies.TryGetValue(rally.Id, out var seen);
            if (isKnown && seen == rally.State) return;
            _seenRallies[rally.Id] = rally.State;

            var target = Loc.NodeTitle(_client.Nodes[rally.TargetId]);
            if (!isKnown && rally.PlayerAction == RallyAction.Join && _client.Status == ConnectionStatus.Online)
                _hud._toast.Show(Loc.Format("toast.rally", _roster.ById(rally.LeaderId).Name, target), _screen._theme.Ally);
            else if (isKnown && rally.HasPlayer && rally.State == RallyState.Cancelled)
                _hud._toast.Show(Loc.Get("toast.rallycancelled"), _screen._theme.Warning);
            else if (isKnown && rally.HasPlayer && rally.State == RallyState.TargetTaken)
                _hud._toast.Show(Loc.Format("toast.rallytaken", target), _screen._theme.Warning);
        }

        private void Send(string text)
        {
            if (!_client.SendChat(text)) return;
            _screen.ClearInput();
            _screen._chat.ScrollToEnd();
        }

        private void OnChatChanged()
        {
            _screen.SetFailedCount(_client.FailedChatCount);
            ShowUnread();
            // don't pull the player down if they scrolled up to read
            var follow = IsChatVisible && _screen._chat.IsAtEnd;
            _screen._chat.SetCount(_client.Chat.Count, IsChatVisible);
            if (follow) _screen._chat.ScrollToEnd();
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
