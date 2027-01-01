using System;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class ReportPresenter
    {
        private readonly GameClient _client;
        private readonly ScreenStack _screens;
        private readonly ReportScreen _screen;
        private int _index;

        public ReportPresenter(GameClient client, ScreenStack screens, ReportScreen screen)
        {
            _client = client;
            _screens = screens;
            _screen = screen;

            screens.Register(screen);
            screen.OlderClicked += () => Show(_index - 1);
            screen.NewerClicked += () => Show(_index + 1);
            screen.ShowOnMapClicked += () => PlacePicked?.Invoke(client.Nodes[client.Reports[_index].NodeId]);
        }

        public event Action<MapNode> PlacePicked;

        public void OpenLatest()
        {
            if (_client.Reports.Count > 0) Show(_client.Reports.Count - 1);
            else _screen.SetEmpty();
            _screens.Open(_screen);
        }

        private void Show(int index)
        {
            _index = index;
            var report = _client.Reports[index];
            _screen.SetReport(report, _client.Nodes[report.NodeId], index, _client.Reports.Count);
        }
    }
}
