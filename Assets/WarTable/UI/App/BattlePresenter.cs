using WarTable.Core;

namespace WarTable.UI
{
    public sealed class BattlePresenter
    {
        private enum DispatchMode
        {
            Attack,
            StartRally,
            JoinRally
        }

        private readonly GameClient _client;
        private readonly MapPresenter _map;
        private readonly ScreenStack _screens;
        private readonly TargetSheet _sheet;
        private readonly DispatchScreen _dispatch;
        private readonly ReportScreen _report;
        private readonly HudView _hud;

        private int _targetId = -1;
        private DispatchMode _mode;
        private long _rallyId;
        private int _reportIndex;
        private Army _army;
        private bool _isSending;

        public BattlePresenter(GameClient client, MapPresenter map, ScreenStack screens,
            TargetSheet sheet, DispatchScreen dispatch, ReportScreen report, HudView hud)
        {
            _client = client;
            _map = map;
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
            sheet.AttackClicked += () => OpenDispatch(DispatchMode.Attack);
            sheet.RallyClicked += OnRallyClicked;

            dispatch.TroopsChanged += (type, count) => SetArmy(_army.With(type, count), fromSliders: true);
            dispatch.RecommendClicked += Recommend;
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
        private Rally JoinedRally => _mode == DispatchMode.JoinRally ? _client.FindRally(_rallyId) : null;
        private Army Allies => JoinedRally != null ? JoinedRally.Army : default;

        public void OpenLatestReport()
        {
            ShowReport(_client.Reports.Count - 1);
            _screens.Open(_report);
        }

        public void Tick()
        {
            // the sheet can be closed from several places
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
            var blocker = FindBlocker();
            var distance = Float2.Distance(Target.Position, _client.Nodes[_client.HomeId].Position);
            _sheet.SetNode(Target, distance, blocker);

            var rally = RallyRules.FindActive(_client.Rallies, _targetId);
            if (rally == null)
            {
                _sheet.SetRally(RallyRules.NeedsAllies(Target, _client.AvailableArmy) ? Loc.Get("rally.start") : null, blocker == null);
                return;
            }

            var action = rally.PlayerAction;
            if (_client.IsSendingRallyOrder(rally.Id)) _sheet.SetRally(Loc.Get("rally.pending"), false);
            else if (action == RallyAction.None) _sheet.SetRally(Loc.Get("rally.onway"), false);
            else _sheet.SetRally(Loc.RallyAction(action), action != RallyAction.Join || blocker == null);
        }

        private string FindBlocker()
        {
            if (Target.IsFriendly) return Loc.Get(Target.Owner == NodeOwner.Player ? "target.yours" : "target.allied");
            if (_client.UsedSlots >= _client.MarchSlots) return Loc.Error(OrderError.NoFreeSlot);
            return _client.AvailableArmy.IsEmpty ? Loc.Get("target.notroops") : null;
        }

        private void OnRallyClicked()
        {
            var rally = RallyRules.FindActive(_client.Rallies, _targetId);
            if (rally != null) ActOnRally(rally);
            else OpenDispatch(DispatchMode.StartRally);
        }

        public void ShowRally(Rally rally) => ShowOnMap(_client.Nodes[rally.TargetId]);

        public void ActOnRally(Rally rally)
        {
            if (rally.PlayerAction != RallyAction.Join)
            {
                ShowError(_client.LeaveRally(rally.Id));
                return;
            }

            if (!_sheet.IsOpen || _targetId != rally.TargetId) ShowRally(rally);
            var blocker = FindBlocker();
            if (blocker != null)
            {
                _hud._toast.Show(blocker, _dispatch._theme.Enemy);
                return;
            }
            _rallyId = rally.Id;
            OpenDispatch(DispatchMode.JoinRally);
        }

        private void OpenDispatch(DispatchMode mode)
        {
            _mode = mode;
            var title = mode == DispatchMode.Attack ? "dispatch.title" : mode == DispatchMode.StartRally ? "rally.title" : "rally.jointitle";
            var send = mode == DispatchMode.Attack ? "dispatch.send" : mode == DispatchMode.StartRally ? "rally.start" : "rally.join";
            _dispatch.Setup(Loc.Format(title, Loc.NodeTitle(Target)), Loc.Get(send), mode == DispatchMode.StartRally);
            _dispatch.SetAvailable(_client.AvailableArmy);
            Recommend();
            _screens.Open(_dispatch);
        }

        private void Recommend() => SetArmy(ArmyPlanner.Recommend(_client.AvailableArmy, Target.Garrison, Allies));

        private void SetArmy(Army army, bool fromSliders = false)
        {
            _army = army;
            if (!fromSliders) _dispatch.SetArmy(army);

            var from = JoinedRally != null ? JoinedRally.From : _client.Nodes[_client.HomeId].Position;
            var total = army + Allies;
            var forecast = army.IsEmpty ? Forecast.None : Combat.Predict(total, Target.Garrison);
            _dispatch.SetSummary(army, Allies, Target.Garrison.Power, forecast, March.TravelSeconds(from, Target.Position, total));
        }

        private void Send()
        {
            // the order raises PlayerChanged while this screen is still open
            _isSending = true;
            var error = SendOrder();
            _isSending = false;
            if (ShowError(error)) return;
            ClearTarget();
            _screens.Close(_dispatch);
            _screens.Close(_sheet);
        }

        private OrderError SendOrder()
        {
            switch (_mode)
            {
                case DispatchMode.StartRally: return _client.StartRally(_targetId, _army, _dispatch.GatherSeconds);
                case DispatchMode.JoinRally: return _client.JoinRally(_rallyId, _army);
                default: return _client.Dispatch(_targetId, _army);
            }
        }

        private bool ShowError(OrderError error)
        {
            if (error == OrderError.None) return false;
            _hud._toast.Show(Loc.Error(error), _dispatch._theme.Enemy);
            return true;
        }

        private void OnPlayerChanged()
        {
            if (_targetId < 0 || _isSending) return;
            if (_sheet.IsOpen) RefreshSheet();
            if (!_dispatch.IsOpen) return;

            if (_mode == DispatchMode.JoinRally && (JoinedRally == null || JoinedRally.PlayerAction != RallyAction.Join))
            {
                ShowError(OrderError.TooLate);
                _screens.Close(_dispatch);
                return;
            }
            _dispatch.SetAvailable(_client.AvailableArmy);
            SetArmy(Army.Min(_army, _client.AvailableArmy));
        }

        private void OnNodeChanged(MapNode node)
        {
            if (node.Id != _targetId) return;
            if (_dispatch.IsOpen && node.IsFriendly) _screens.Close(_dispatch);
            OnPlayerChanged();
        }

        private void ShowReport(int index)
        {
            _reportIndex = index;
            var report = _client.Reports[index];
            _report.SetReport(report, _client.Nodes[report.NodeId], index, _client.Reports.Count);
        }

        private void ShowReportOnMap() => ShowOnMap(_client.Nodes[_client.Reports[_reportIndex].NodeId]);

        private void ShowOnMap(MapNode node)
        {
            _screens.CloseAll();
            OpenTarget(node);
            _map.FocusBesideSheet(node);
        }
    }
}
