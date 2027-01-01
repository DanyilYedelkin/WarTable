using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class HudPresenter
    {
        private readonly HudView _view;
        private readonly GameClient _client;
        private readonly UiTheme _theme;
        private readonly MapViewport _viewport;
        private readonly HashSet<long> _announcedReturns = new HashSet<long>();
        private int _unread;
        private bool _netLabOpen;
        private bool _isCovered;

        public HudPresenter(HudView view, GameClient client, MapViewport viewport, NetworkConditions network, UiTheme theme)
        {
            _view = view;
            _client = client;
            _theme = theme;
            _viewport = viewport;

            view._netLab.Bind(network);
            view._netLab.gameObject.SetActive(false);
            BindDemoSwitches();
            view._netLabButton.onClick.AddListener(ToggleNetLab);
            view._reportsButton.onClick.AddListener(OpenReports);
            foreach (var slot in view._slots)
            {
                slot.Clicked += FollowMarch;
                slot.RecallClicked += key => RecallRequested?.Invoke(key);
            }
            view._alert.Clicked += id => AttackPicked?.Invoke(client.Nodes[id]);

            client.PlayerChanged += Refresh;
            client.StatusChanged += ShowStatus;
            client.OrderFailed += error => view._toast.Show(Loc.Error(error), theme.Enemy);
            client.ReportReceived += OnReport;

            Refresh();
            ShowStatus(client.Status);
            ShowUnread();
        }

        public event Action ReportsRequested;
        public event Action<long> RecallRequested;
        public event Action<MapNode> AttackPicked;

        public void Tick(double now, float deltaTime, bool isCovered)
        {
            _isCovered = isCovered;
            foreach (var slot in _view._slots) slot.Tick(now);
            _view._alert.Tick(now);
            _view._toast.Tick(deltaTime, isCovered);
            _view._performance.Tick();
        }

        private void Refresh()
        {
            for (var i = 0; i < _view._resources.Length; i++) ShowResource(i, _client.Resources[(ResourceType)i]);
            _view._commander.Set(_client.Nodes[_client.HomeId].Level, _client.TotalArmy.Power);
            var used = 0;
            for (var i = 0; i < _client.Marches.Count && used < _view._slots.Length; i++)
                _view._slots[used++].SetMarch(_client.Marches[i], _client.Nodes[_client.Marches[i].TargetId], _client.IsRecalling(_client.Marches[i].Key));
            for (var i = 0; i < _client.Rallies.Count && used < _view._slots.Length; i++)
            {
                var rally = _client.Rallies[i];
                if (rally.IsActive && rally.HasPlayer) _view._slots[used++].SetRally(rally, _client.Nodes[rally.TargetId]);
            }
            while (used < _view._slots.Length) _view._slots[used++].Clear();
            AnnounceReturns();
            ShowAttack();
        }

        private void AnnounceReturns()
        {
            for (var i = 0; i < _client.Marches.Count; i++)
            {
                var march = _client.Marches[i];
                if (march.TurnBack != TurnBackReason.Shielded && march.TurnBack != TurnBackReason.AlreadyTaken) continue;
                if (!_announcedReturns.Add(march.Key)) continue;
                var key = march.TurnBack == TurnBackReason.Shielded ? "toast.shielded" : "toast.taken";
                _view._toast.Show(Loc.Format(key, Loc.NodeTitle(_client.Nodes[march.TargetId])), _theme.Warning);
            }
        }

        private void ShowAttack()
        {
            var attack = AttackRules.FindFirst(_client.Traffic, _client.Nodes);
            var isHelped = false;
            for (var i = 0; i < _client.Marches.Count && attack != null; i++)
                isHelped |= _client.Marches[i].TargetId == attack.TargetId && _client.Marches[i].Phase != MarchPhase.Returning;
            _view._alert.Set(attack, attack != null ? _client.Nodes[attack.TargetId] : null, isHelped);
        }

        private void ShowResource(int index, int amount)
        {
            var pill = _view._resources[index];
            var canFly = pill.WillGrow(amount) && !_isCovered && !UiTween.IsMotionReduced;
            pill.Set(amount, canFly ? LootIconView.Duration : 0);
            if (!canFly) return;
            var home = _viewport.WorldToView(_client.Nodes[_client.HomeId].Position);
            _view._loot.Fly(_theme.ResourceIcons[index], _theme.ResourceColors[index], home.ToVector2(), pill);
        }

        private void ShowStatus(ConnectionStatus status)
        {
            var online = status == ConnectionStatus.Online;
            UiTween.Alpha(_view._statusChip, _view._statusChip.alpha, online ? 0 : 1, 0.2f);
            if (!online) _view._statusText.text = Loc.Get(status == ConnectionStatus.Offline ? "net.offline" : "net.syncing");
        }

        private void OnReport(BattleReport report)
        {
            _unread++;
            ShowUnread();
            var node = _client.Nodes[report.NodeId];
            _view._toast.Show(Loc.Format(ReportKey(report, node), Loc.NodeTitle(node)), report.Victory ? _theme.Player : _theme.Enemy);
        }

        private static string ReportKey(BattleReport report, MapNode node)
        {
            if (report.Kind == BattleKind.Defence) return report.Victory ? "toast.held" : "toast.lost";
            if (!report.Victory) return "toast.defeat";
            if (node.IsRivalBase) return "toast.raid";
            return node.Owner == NodeOwner.Ally ? "toast.allyvictory" : "toast.victory";
        }

        private void OpenReports()
        {
            _unread = 0;
            ShowUnread();
            ReportsRequested?.Invoke();
        }

        private void ShowUnread() => _view._reportsBadge.Set(_unread);

        private void FollowMarch(MarchSlotView slot)
        {
            var position = slot.March != null
                ? slot.March.PositionAt(Time.unscaledTimeAsDouble)
                : _client.Nodes[slot.TargetId].Position;
            _viewport.FocusOn(position, MapPresenter.CloseZoom);
        }

        private void BindDemoSwitches()
        {
            _view._performance.gameObject.SetActive(DemoSettings.ShowsPerformance);
            _view._netLab._performance.SetIsOnWithoutNotify(DemoSettings.ShowsPerformance);
            _view._netLab._performance.onValueChanged.AddListener(value =>
            {
                DemoSettings.ShowsPerformance = value;
                _view._performance.gameObject.SetActive(value);
            });

            _view._netLab._largeMap.SetIsOnWithoutNotify(DemoSettings.HasLargeMap);
            _view._netLab._largeMap.onValueChanged.AddListener(value =>
            {
                DemoSettings.HasLargeMap = value;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        private void ToggleNetLab()
        {
            _netLabOpen = !_netLabOpen;
            _view._netLab.gameObject.SetActive(_netLabOpen);
        }
    }
}
