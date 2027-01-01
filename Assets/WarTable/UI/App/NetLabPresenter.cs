using System.Collections.Generic;
using UnityEngine.SceneManagement;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Tools for breaking the network and watching what happens.</summary>
    public sealed class NetLabPresenter
    {
        private const double RefreshInterval = 0.25;

        private readonly HudView _hud;
        private readonly NetworkLog _log;
        private readonly List<NetworkEvent> _events;
        private double _refreshAt;
        private int _seenVersion = -1;

        public NetLabPresenter(HudView hud, NetworkConditions network, NetworkLog log)
        {
            _hud = hud;
            _log = log;
            _events = new List<NetworkEvent>(log.Capacity);

            Lab.Bind(network);
            BindSwitches();
            Lab._logButton.onClick.AddListener(OpenLog);
            LogPanel._closeButton.onClick.AddListener(Close);
            LogPanel._onlyProblems.onValueChanged.AddListener(_ =>
            {
                Refresh();
                LogPanel._list.ScrollToStart();
            });
            hud._netLabButton.onClick.AddListener(Toggle);
            LogPanel._list.Setup(0, (row, index) => ((NetworkLogRow)row).Set(_events[index]));
            Close();
        }

        private NetLabPanel Lab => _hud._netLab;
        private NetworkLogPanel LogPanel => _hud._networkLog;
        private bool IsLogOpen => LogPanel.gameObject.activeSelf;

        public void Tick(double now)
        {
            _hud._performance.Tick();
            if (!IsLogOpen) return;
            LogPanel._list.Tick();
            if (_seenVersion == _log.Version || now < _refreshAt) return;
            _refreshAt = now + RefreshInterval;
            Refresh();
        }

        internal void OpenLog()
        {
            Lab.gameObject.SetActive(false);
            LogPanel.gameObject.SetActive(true);
            Refresh();
            LogPanel._list.ScrollToStart();
        }

        private void Refresh()
        {
            _seenVersion = _log.Version;
            LogPanel.SetCounters(_log);

            var newestShown = _events.Count > 0 ? _events[0].Id : 0;
            _log.CopyTo(_events, LogPanel._onlyProblems.isOn);
            var list = LogPanel._list;
            var wasAtStart = list.IsAtStart;
            list.SetCount(_events.Count);
            if (wasAtStart) return;

            // new events appear above, so keep the rows that are being read in place
            var added = 0;
            while (added < _events.Count && _events[added].Id > newestShown) added++;
            list.ScrollBy(added * list._rowHeight);
        }

        private void Toggle()
        {
            var open = !Lab.gameObject.activeSelf && !IsLogOpen;
            Close();
            Lab.gameObject.SetActive(open);
        }

        internal void Close()
        {
            Lab.gameObject.SetActive(false);
            LogPanel.gameObject.SetActive(false);
        }

        private void BindSwitches()
        {
            _hud._performance.gameObject.SetActive(DemoSettings.ShowsPerformance);
            Lab._performance.SetIsOnWithoutNotify(DemoSettings.ShowsPerformance);
            Lab._performance.onValueChanged.AddListener(value =>
            {
                DemoSettings.ShowsPerformance = value;
                _hud._performance.gameObject.SetActive(value);
            });

            Lab._largeMap.SetIsOnWithoutNotify(DemoSettings.HasLargeMap);
            Lab._largeMap.onValueChanged.AddListener(value =>
            {
                DemoSettings.HasLargeMap = value;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }
    }
}
