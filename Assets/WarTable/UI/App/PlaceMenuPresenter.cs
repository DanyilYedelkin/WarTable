using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>The menu that opens when the player taps a place.</summary>
    public sealed class PlaceMenuPresenter
    {
        private const int NoPlace = -1;

        private readonly GameClient _client;
        private readonly MapPresenter _map;
        private readonly MapViewport _viewport;
        private readonly ScreenStack _screens;
        private readonly PlaceMenu _menu;
        private readonly TargetPresenter _target;
        private readonly QuickOrderPresenter _order;

        private int _placeId = NoPlace;
        private double _now;

        public PlaceMenuPresenter(GameClient client, MapPresenter map, MapViewport viewport, ScreenStack screens, PlaceMenu menu,
            TargetPresenter target, QuickOrderPresenter order)
        {
            _client = client;
            _map = map;
            _viewport = viewport;
            _screens = screens;
            _menu = menu;
            _target = target;
            _order = order;

            screens.Register(menu);
            map.NodePicked += Open;
            map.EmptyPicked += () => screens.Close(menu);
            menu.Closed += OnClosed;
            menu.MainClicked += () => _order.Confirm(Leave());
            menu.SecondClicked += () => _target.ActSecond(Leave());
            menu.InfoClicked += () => _target.Open(Leave());
            client.PlayerChanged += Refresh;
            client.NodeChanged += (before, after) => Refresh();
        }

        public void Tick(double now)
        {
            _now = now;
            if (_placeId != NoPlace) _menu.Place(_viewport.WorldToView(_client.Nodes[_placeId].Position).ToVector2());
        }

        internal void Open(MapNode node)
        {
            _screens.CloseAll();
            if (node.IsFriendly && !node.IsAllyBase && node.Id != _client.HomeId)
            {
                _target.Open(node); // nothing else to do there
                return;
            }
            _placeId = node.Id;
            Refresh();
            Tick(_now);
            _screens.Open(_menu);
            _map.Select(node);
            _map.Reveal(node, MapPresenter.MenuInset);
        }

        private void Refresh()
        {
            if (_placeId == NoPlace) return;
            var node = _client.Nodes[_placeId];
            if (node.Id == _client.HomeId)
            {
                _menu.SetTitle(Loc.NodeTitle(node), Loc.Get("menu.pull"), _menu._theme.Accent);
                _menu.SetActions(node, default, default);
                return;
            }
            var plan = OrderPlan.Create(_client, _placeId, _now);
            _menu.SetTitle(Loc.NodeTitle(node), Loc.PlanWithTime(plan), _menu._theme.PlanColor(plan));
            _menu.SetActions(node, new PlaceAction(Loc.Get(TargetPresenter.MainKey(node)), plan.Error == OrderError.None), _target.SecondAction(node));
        }

        private MapNode Leave()
        {
            var node = _client.Nodes[_placeId];
            _screens.Close(_menu);
            return node;
        }

        private void OnClosed()
        {
            _placeId = NoPlace;
            _map.Select(null);
        }
    }
}
