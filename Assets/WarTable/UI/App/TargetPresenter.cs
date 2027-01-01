using WarTable.Core;

namespace WarTable.UI
{
    public readonly struct PlaceAction
    {
        /// <summary>Null if there is no such action.</summary>
        public readonly string Label;
        public readonly bool IsEnabled;

        public PlaceAction(string label, bool isEnabled)
        {
            Label = label;
            IsEnabled = isEnabled;
        }
    }

    /// <summary>The selected place on the map and what can be done with it.</summary>
    public sealed class TargetPresenter
    {
        private readonly GameClient _client;
        private readonly MapPresenter _map;
        private readonly ScreenStack _screens;
        private readonly TargetSheet _sheet;
        private readonly DispatchPresenter _dispatch;
        private readonly ToastView _toast;

        private int _targetId = -1;
        private double _now;

        public TargetPresenter(GameClient client, MapPresenter map, ScreenStack screens, TargetSheet sheet,
            DispatchPresenter dispatch, ToastView toast)
        {
            _client = client;
            _map = map;
            _screens = screens;
            _sheet = sheet;
            _dispatch = dispatch;
            _toast = toast;

            screens.Register(sheet);
            map.EmptyPicked += () => screens.Close(sheet);
            sheet.MainClicked += () => dispatch.Open(KindOf(Target), _targetId);
            sheet.SecondClicked += () => ActSecond(Target);
            sheet.Closed += OnClosed;
            dispatch.Sent += target => screens.Close(sheet);
            client.PlayerChanged += Refresh;
            client.NodeChanged += (before, after) => Refresh();
        }

        private MapNode Target => _client.Nodes[_targetId];

        public void Tick(double now)
        {
            _now = now;
            if (_targetId >= 0) _sheet.Tick(now);
        }

        public void Open(MapNode node)
        {
            _targetId = node.Id;
            _map.Select(node);
            Refresh();
            _screens.Open(_sheet);
            _map.Reveal(node, MapPresenter.SheetInset);
        }

        /// <summary>The sheet stays under the dispatch screen, so Back returns to it.</summary>
        public void OpenDispatch(MapNode node)
        {
            Open(node);
            _dispatch.Open(KindOf(node), node.Id);
        }

        public void ShowOnMap(MapNode node)
        {
            _screens.CloseAll();
            Open(node);
            _map.FocusBesideSheet(node);
        }

        public void ShowRally(Rally rally) => ShowOnMap(_client.Nodes[rally.TargetId]);

        public void ActOnRally(Rally rally)
        {
            if (rally.PlayerAction != RallyAction.Join)
            {
                _toast.ShowError(_client.LeaveRally(rally.Id), _sheet._theme);
                return;
            }

            if (!_sheet.IsOpen || _targetId != rally.TargetId) ShowRally(rally);
            var blocker = FindBlocker(Target);
            if (blocker != null) _toast.Show(blocker, _sheet._theme.Enemy);
            else _dispatch.Open(OrderKind.JoinRally, _targetId, rally.Id);
        }

        public void Recall(long marchKey) => _toast.ShowError(_client.Recall(marchKey), _sheet._theme);

        public static string MainKey(MapNode node) => node.IsAllyBase ? "target.reinforce" : node.IsRivalBase ? "target.raid" : "target.attack";

        private static OrderKind KindOf(MapNode node) => node.IsAllyBase ? OrderKind.Reinforce : OrderKind.Attack;

        private void OnClosed()
        {
            _targetId = -1;
            _map.Select(null);
        }

        private void Refresh()
        {
            if (_targetId < 0) return;
            var blocker = FindBlocker(Target);
            _sheet.SetNode(Target, DispatchRules.CountGuards(_client.Marches, _targetId));
            ShowStatus();
            _sheet.SetMain(blocker ?? Loc.Get(MainKey(Target)), blocker == null);
            var second = SecondAction(Target);
            _sheet.SetSecond(second.Label, second.IsEnabled);
            _sheet.Tick(_now);
        }

        private void ShowStatus()
        {
            var theme = _sheet._theme;
            var attack = AttackRules.Find(_client.Traffic, _client.Nodes, _targetId);
            if (attack != null)
            {
                _sheet.SetStatus(Loc.Format("target.underattack", attack.Army.Power.ToString("N0")), theme.Enemy, attack.EndAt);
            }
            else if (Target.IsShielded(_now))
            {
                _sheet.SetStatus(Loc.Get("target.shield"), theme.Shield, Target.ShieldedUntil);
            }
            else
            {
                var distance = Float2.Distance(Target.Position, _client.Nodes[_client.HomeId].Position);
                _sheet.SetStatus(Loc.NodeSide(Target, distance), theme.SideColor(Target));
            }
        }

        /// <summary>Recalling the guards of an ally, or a rally against a strong target.</summary>
        public PlaceAction SecondAction(MapNode target)
        {
            if (target.IsAllyBase)
            {
                var guard = FindGuard(target);
                if (guard == null) return default;
                return _client.IsRecalling(guard.Key)
                    ? new PlaceAction(Loc.Get("march.sending"), false)
                    : new PlaceAction(Loc.Get("target.recall"), true);
            }

            var canSend = FindBlocker(target) == null;
            var rally = RallyRules.FindActive(_client.Rallies, target.Id);
            if (rally == null)
                return RallyRules.NeedsAllies(target, _client.AvailableArmy) ? new PlaceAction(Loc.Get("rally.start"), canSend) : default;
            if (_client.IsSendingRallyOrder(rally.Id)) return new PlaceAction(Loc.Get("rally.pending"), false);
            var action = rally.PlayerAction;
            return action == RallyAction.None
                ? new PlaceAction(Loc.Get("rally.onway"), false)
                : new PlaceAction(Loc.RallyAction(action), action != RallyAction.Join || canSend);
        }

        public void ActSecond(MapNode target)
        {
            if (target.IsAllyBase)
            {
                Recall(FindGuard(target).Key);
                return;
            }
            var rally = RallyRules.FindActive(_client.Rallies, target.Id);
            if (rally != null) ActOnRally(rally);
            else _dispatch.Open(OrderKind.StartRally, target.Id);
        }

        private March FindGuard(MapNode target)
        {
            for (var i = 0; i < _client.Marches.Count; i++)
            {
                if (_client.Marches[i].IsGuarding(target.Id)) return _client.Marches[i];
            }
            return null;
        }

        /// <summary>Why an army can't be sent, or null.</summary>
        private string FindBlocker(MapNode target)
        {
            if (target.Owner == NodeOwner.Player) return Loc.Get("target.yours");
            if (target.IsFriendly && !target.IsAllyBase) return Loc.Get("target.allied");
            if (target.IsRivalBase && target.IsShielded(_now)) return Loc.Get("target.shielded");
            if (_client.UsedSlots >= _client.MarchSlots) return Loc.Error(OrderError.NoFreeSlot);
            return _client.AvailableArmy.IsEmpty ? Loc.Get("target.notroops") : null;
        }
    }
}
