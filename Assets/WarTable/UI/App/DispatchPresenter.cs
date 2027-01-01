using System;
using WarTable.Core;

namespace WarTable.UI
{
    public enum OrderKind
    {
        Attack,
        Reinforce,
        StartRally,
        JoinRally
    }

    /// <summary>Choosing the troops for an order and sending it.</summary>
    public sealed class DispatchPresenter
    {
        private readonly GameClient _client;
        private readonly ScreenStack _screens;
        private readonly DispatchScreen _screen;
        private readonly ToastView _toast;

        private int _targetId = -1;
        private OrderKind _kind;
        private long _rallyId;
        private Army _army;
        private bool _isSending;
        private double _now;

        public DispatchPresenter(GameClient client, ScreenStack screens, DispatchScreen screen, ToastView toast)
        {
            _client = client;
            _screens = screens;
            _screen = screen;
            _toast = toast;

            screens.Register(screen);
            screen.TroopsChanged += (type, count) => SetArmy(_army.With(type, count), fromSliders: true);
            screen.RecommendClicked += Recommend;
            screen.AllClicked += () => SetArmy(client.AvailableArmy);
            screen.ClearClicked += () => SetArmy(default);
            screen.SendClicked += Send;
            client.PlayerChanged += Refresh;
            client.NodeChanged += OnNodeChanged;
        }

        public event Action<MapNode> Sent;

        private MapNode Target => _client.Nodes[_targetId];
        private Rally JoinedRally => _kind == OrderKind.JoinRally ? _client.FindRally(_rallyId) : null;
        private March Attack => _kind == OrderKind.Reinforce ? AttackRules.Find(_client.Traffic, _client.Nodes, _targetId) : null;

        public void Tick(double now) => _now = now;

        public void Open(OrderKind kind, int targetId, long rallyId = 0)
        {
            _kind = kind;
            _targetId = targetId;
            _rallyId = rallyId;
            _screen.Setup(Loc.Format(TitleKey(Target, kind), Loc.NodeTitle(Target)), Loc.Get(SendKey(kind)), kind == OrderKind.StartRally);
            _screen.SetAvailable(_client.AvailableArmy);
            Recommend();
            _screens.Open(_screen);
        }

        private static string TitleKey(MapNode target, OrderKind kind)
        {
            switch (kind)
            {
                case OrderKind.Reinforce: return "dispatch.reinforce";
                case OrderKind.StartRally: return "rally.title";
                case OrderKind.JoinRally: return "rally.jointitle";
                default: return target.IsRivalBase ? "dispatch.raid" : "dispatch.title";
            }
        }

        private static string SendKey(OrderKind kind)
        {
            switch (kind)
            {
                case OrderKind.StartRally: return "rally.start";
                case OrderKind.JoinRally: return "rally.join";
                default: return "dispatch.send";
            }
        }

        private void Recommend()
        {
            if (_kind == OrderKind.Reinforce) SetArmy(ArmyPlanner.RecommendGuard(_client.AvailableArmy, Attack?.Army ?? default, Allies()));
            else SetArmy(ArmyPlanner.Recommend(_client.AvailableArmy, Target.Garrison, Allies()));
        }

        /// <summary>Troops that fight on the same side.</summary>
        private Army Allies()
        {
            if (_kind == OrderKind.Reinforce) return Target.Garrison + DispatchRules.CountGuards(_client.Marches, _targetId);
            return JoinedRally?.Army ?? default;
        }

        private void SetArmy(Army army, bool fromSliders = false)
        {
            _army = army;
            if (!fromSliders) _screen.SetArmy(army);

            var from = JoinedRally != null ? JoinedRally.From : _client.Nodes[_client.HomeId].Position;
            var allies = Allies();
            var total = army + allies;
            var travelSeconds = March.TravelSeconds(from, Target.Position, _kind == OrderKind.JoinRally ? total : army);
            if (_kind == OrderKind.Reinforce)
            {
                ShowGuard(army, allies, travelSeconds);
                return;
            }

            var forecast = army.IsEmpty ? Forecast.None : Combat.Predict(total, Target.Garrison);
            _screen.SetSummary(army, total.Power, Target.Garrison.Power, forecast, travelSeconds);
            _screen.SetLoot(BaseRules.ExpectedLoot(Target, army).Total, army.CarryCapacity);
        }

        private void ShowGuard(Army army, Army allies, double travelSeconds)
        {
            var attack = Attack;
            var forecast = army.IsEmpty || attack == null ? Forecast.None : Combat.PredictDefence(attack.Army, army + allies);
            _screen.SetSummary(army, (army + allies).Power, attack?.Army.Power ?? 0, forecast, travelSeconds);
            _screen.HideLoot();
            if (army.IsEmpty) return;
            if (attack == null) _screen.SetVerdict(Loc.Get("dispatch.guard"), _screen._theme.Ally);
            else if (_now + travelSeconds > attack.EndAt) _screen.SetVerdict(Loc.Get("dispatch.late"), _screen._theme.Warning);
        }

        private void Send()
        {
            // the order raises PlayerChanged while this screen is still open
            _isSending = true;
            var error = SendOrder();
            _isSending = false;
            if (_toast.ShowError(error, _screen._theme)) return;
            _screens.Close(_screen);
            Sent?.Invoke(Target);
        }

        private OrderError SendOrder()
        {
            switch (_kind)
            {
                case OrderKind.StartRally: return _client.StartRally(_targetId, _army, _screen.GatherSeconds);
                case OrderKind.JoinRally: return _client.JoinRally(_rallyId, _army);
                default: return _client.Dispatch(_targetId, _army);
            }
        }

        private void Refresh()
        {
            if (!_screen.IsOpen || _isSending) return;
            if (_kind == OrderKind.JoinRally && (JoinedRally == null || JoinedRally.PlayerAction != RallyAction.Join))
            {
                _toast.ShowError(OrderError.TooLate, _screen._theme);
                _screens.Close(_screen);
                return;
            }
            _screen.SetAvailable(_client.AvailableArmy);
            SetArmy(Army.Min(_army, _client.AvailableArmy));
        }

        private void OnNodeChanged(MapNode before, MapNode after)
        {
            if (!_screen.IsOpen || after.Id != _targetId) return;
            if (DispatchRules.ValidateTarget(after, _now) != OrderError.None) _screens.Close(_screen);
            else Refresh();
        }
    }
}
