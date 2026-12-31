using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>The core loop: pick a target, gather an army, send it, read the report.</summary>
    public sealed class BattlePresenter
    {
        private readonly GameClient _client;
        private readonly MapPresenter _map;
        private readonly MapViewport _viewport;
        private readonly ScreenStack _screens;
        private readonly TargetSheet _sheet;
        private readonly DispatchScreen _dispatch;
        private readonly ReportScreen _report;
        private readonly HudView _hud;

        private int _targetId = -1;
        private int _reportIndex;
        private Army _army;
        private bool _isSending;

        public BattlePresenter(GameClient client, MapPresenter map, MapViewport viewport, ScreenStack screens,
            TargetSheet sheet, DispatchScreen dispatch, ReportScreen report, HudView hud)
        {
            _client = client;
            _map = map;
            _viewport = viewport;
            _screens = screens;
            _sheet = sheet;
            _dispatch = dispatch;
            _report = report;
            _hud = hud;

            screens.Register(sheet);
            screens.Register(dispatch);
            screens.Register(report);

            map.NodePicked += OpenTarget;
            map.EmptyPicked += () => screens.Close(sheet);
            sheet.AttackClicked += OpenDispatch;

            dispatch.TroopsChanged += (type, count) => SetArmy(_army.With(type, count), fromSliders: true);
            dispatch.RecommendClicked += () => SetArmy(ArmyPlanner.Recommend(client.AvailableArmy, Target.Garrison));
            dispatch.AllClicked += () => SetArmy(client.AvailableArmy);
            dispatch.ClearClicked += () => SetArmy(default);
            dispatch.SendClicked += Send;

            report.OlderClicked += () => ShowReport(_reportIndex - 1);
            report.NewerClicked += () => ShowReport(_reportIndex + 1);
            report.ShowOnMapClicked += ShowReportOnMap;

            client.PlayerChanged += OnPlayerChanged;
            client.NodeChanged += OnNodeChanged;
        }

        private MapNode Target => _client.Nodes[_targetId];

        public void OpenLatestReport()
        {
            ShowReport(_client.Reports.Count - 1);
            _screens.Open(_report);
        }

        public void Tick()
        {
            // Closed by any route: Back, the cross, an empty spot on the map.
            if (_targetId >= 0 && !_sheet.IsOpen && !_dispatch.IsOpen) ClearTarget();
        }

        private void ClearTarget()
        {
            _targetId = -1;
            _map.Select(null);
        }

        private void OpenTarget(MapNode node)
        {
            _targetId = node.Id;
            _map.Select(node);
            RefreshSheet();
            _screens.Open(_sheet);
            _map.Reveal(node);
        }

        private void RefreshSheet()
        {
            var distance = Float2.Distance(Target.Position, _client.Nodes[_client.HomeId].Position);
            _sheet.SetNode(Target, distance, FindBlocker());
        }

        private string FindBlocker()
        {
            if (Target.Owner == NodeOwner.Player) return Loc.Get("target.yours");
            if (_client.Marches.Count >= _client.MarchSlots) return Loc.Error(DispatchError.NoFreeSlot);
            return _client.AvailableArmy.IsEmpty ? Loc.Get("target.notroops") : null;
        }

        private void OpenDispatch()
        {
            _dispatch.Setup(Target, _client.AvailableArmy);
            SetArmy(ArmyPlanner.Recommend(_client.AvailableArmy, Target.Garrison));
            _screens.Open(_dispatch);
        }

        private void SetArmy(Army army, bool fromSliders = false)
        {
            _army = army;
            if (!fromSliders) _dispatch.SetArmy(army);
            var travel = March.TravelSeconds(_client.Nodes[_client.HomeId].Position, Target.Position, army);
            _dispatch.SetSummary(army, Target.Garrison.Power, Combat.Predict(army, Target.Garrison), travel);
        }

        private void Send()
        {
            // Sending changes the available troops at once. Without this flag the closing screen would react to it.
            _isSending = true;
            var error = _client.Dispatch(_targetId, _army);
            _isSending = false;
            if (error != DispatchError.None)
            {
                _hud._toast.Show(Loc.Error(error), _dispatch._theme.Enemy);
                return;
            }
            ClearTarget();
            _screens.Close(_dispatch);
            _screens.Close(_sheet);
        }

        private void OnPlayerChanged()
        {
            if (_targetId < 0 || _isSending) return;
            if (_sheet.IsOpen) RefreshSheet();
            if (!_dispatch.IsOpen) return;

            // Troops may come home or be spent elsewhere while the player is still choosing.
            _dispatch.Setup(Target, _client.AvailableArmy);
            SetArmy(Army.Min(_army, _client.AvailableArmy));
        }

        private void OnNodeChanged(MapNode node)
        {
            if (node.Id != _targetId) return;
            if (_dispatch.IsOpen && node.Owner == NodeOwner.Player) _screens.Close(_dispatch);
            OnPlayerChanged();
        }

        private void ShowReport(int index)
        {
            _reportIndex = index;
            var report = _client.Reports[index];
            _report.SetReport(report, _client.Nodes[report.NodeId], index, _client.Reports.Count);
        }

        private void ShowReportOnMap()
        {
            var node = _client.Nodes[_client.Reports[_reportIndex].NodeId];
            _screens.CloseAll();
            OpenTarget(node);
            _viewport.FocusOn(node.Position, MapPresenter.CloseZoom);
        }
    }
}
