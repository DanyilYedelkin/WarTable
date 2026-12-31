using System;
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
        private int _unread;
        private bool _netLabOpen;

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
            view._homeButton.onClick.AddListener(() => viewport.FocusOn(client.Nodes[client.HomeId].Position, MapPresenter.CloseZoom));
            view._zoomInButton.onClick.AddListener(() => viewport.FocusOn(viewport.Center, viewport.Zoom * 1.5f));
            view._zoomOutButton.onClick.AddListener(() => viewport.FocusOn(viewport.Center, viewport.Zoom / 1.5f));
            view._reportsButton.onClick.AddListener(OpenReports);
            foreach (var slot in view._slots) slot.Clicked += FollowMarch;

            client.PlayerChanged += Refresh;
            client.StatusChanged += ShowStatus;
            client.OrderFailed += error => view._toast.Show(Loc.Error(error), theme.Enemy);
            client.ReportReceived += OnReport;

            Refresh();
            ShowStatus(client.Status);
            ShowUnread();
        }

        public event Action ReportsRequested;

        public void Tick(double now, float deltaTime, bool isCovered)
        {
            foreach (var slot in _view._slots) slot.Tick(now);
            _view._toast.Tick(deltaTime, isCovered);
            _view._performance.Tick();
        }

        private void Refresh()
        {
            for (var i = 0; i < _view._resources.Length; i++) _view._resources[i].Set(_client.Resources[(ResourceType)i]);
            var used = 0;
            for (var i = 0; i < _client.Marches.Count && used < _view._slots.Length; i++)
                _view._slots[used++].SetMarch(_client.Marches[i], _client.Nodes[_client.Marches[i].TargetId]);
            for (var i = 0; i < _client.Rallies.Count && used < _view._slots.Length; i++)
            {
                var rally = _client.Rallies[i];
                if (rally.IsActive && rally.HasPlayer) _view._slots[used++].SetRally(rally, _client.Nodes[rally.TargetId]);
            }
            while (used < _view._slots.Length) _view._slots[used++].Clear();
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
            var key = !report.Victory ? "toast.defeat" : node.Owner == NodeOwner.Ally ? "toast.allyvictory" : "toast.victory";
            _view._toast.Show(Loc.Format(key, Loc.NodeTitle(node)), report.Victory ? _theme.Player : _theme.Enemy);
        }

        private void OpenReports()
        {
            if (_client.Reports.Count == 0)
            {
                _view._toast.Show(Loc.Get("toast.noreports"), _theme.Neutral);
                return;
            }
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
