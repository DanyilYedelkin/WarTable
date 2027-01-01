using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>What a session starts with.</summary>
    public sealed class GameSetup
    {
        public Army Army = new Army(600, 450, 300, 40);
        public ResourceBundle Resources = new ResourceBundle(12400, 9800, 6150, 1200);
        public readonly NetworkConditions Network = new NetworkConditions();
        /// <summary>Null means that the other players do nothing and say nothing.</summary>
        public WorldActivity Activity = new WorldActivity { RallyInterval = 90, AttackInterval = 150, Gatherers = 6 };
        public AllianceRoster Roster;
        public WorldData World;

        public static GameSetup Create(int nodeCount)
        {
            var setup = new GameSetup();
            setup.Roster = AllianceRoster.Generate(setup.Army.Power);
            setup.World = WorldGenerator.Generate(nodeCount: nodeCount, roster: setup.Roster);
            return setup;
        }
    }

    /// <summary>The server, the client and all presenters. Runs in the game and in the UI Preview window.</summary>
    public sealed class GameSession
    {
        public const float MinZoom = 14f;
        private const float MaxZoom = 120f;

        private readonly FakeServer _server;
        private readonly HudPresenter _hud;
        private readonly NavigationPresenter _navigation;
        private readonly DispatchPresenter _dispatch;
        private readonly AlliancePresenter _alliance;

        internal GameSession(AppRoot views, GameSetup setup, double now)
        {
            var theme = views._theme;
            var hud = views._hudView;
            var toast = hud._toast;
            var effects = views._mapView.Effects;
            var world = setup.World;
            var log = new NetworkLog();

            _server = new FakeServer(world, setup.Army, setup.Resources, setup.Network, activity: setup.Activity, log: log);
            Client = new GameClient(_server, world, log: log);
            Viewport = new MapViewport(world.Size, MinZoom, MaxZoom);

            Screens = new ScreenStack(hud._group, hud._homeButton);
            Map = new MapPresenter(views._mapView, Client, Viewport, world.Size);
            _hud = new HudPresenter(hud, Client, Viewport, theme);
            NetLab = new NetLabPresenter(hud, setup.Network, log);
            _navigation = new NavigationPresenter(hud, Client, Viewport, views._mapView.MiniMapMaterial, world.Size);
            _dispatch = new DispatchPresenter(Client, Screens, views._dispatchScreen, toast);
            Target = new TargetPresenter(Client, Map, Screens, views._targetSheet, _dispatch, toast);
            Order = new QuickOrderPresenter(Client, Map, views._mapView, Viewport, Screens, views._orderCard, toast);
            Menu = new PlaceMenuPresenter(Client, Map, Viewport, Screens, views._placeMenu, Target, Order);
            var reports = new ReportPresenter(Client, Screens, views._reportScreen);
            _alliance = new AlliancePresenter(Client, setup.Roster, Screens, views._allianceScreen, hud);

            Order.ChangeRequested += Target.OpenDispatch;
            Order.Sent += effects.Seal;
            _dispatch.Sent += effects.Seal;
            Client.ReportReceived += report => effects.Outcome(Client.Nodes[report.NodeId], report.Victory);
            reports.PlacePicked += Target.ShowOnMap;
            _hud.ReportsRequested += reports.OpenLatest;
            _hud.RecallRequested += Target.Recall;
            _hud.AttackPicked += Target.ShowOnMap;
            _alliance.RallyOpened += Target.ShowRally;
            _alliance.RallyActionClicked += Target.ActOnRally;
            _alliance.BasePicked += Target.ShowOnMap;

            toast.Show(Loc.Get("toast.pull"), theme.Accent);
            Client.Connect(now);
        }

        internal GameClient Client { get; }
        internal MapViewport Viewport { get; }
        internal ScreenStack Screens { get; }
        internal MapPresenter Map { get; }
        internal TargetPresenter Target { get; }
        internal QuickOrderPresenter Order { get; }
        internal PlaceMenuPresenter Menu { get; }
        internal NetLabPresenter NetLab { get; }

        /// <summary>Something moves that the player follows.</summary>
        public bool IsMoving => Viewport.IsMoving || Map.HasMarches || UiTween.IsPlaying;

        public void Tick(double now, float deltaTime)
        {
            _server.Tick(now);
            Client.Tick(now);
            Screens.Tick();
            _dispatch.Tick(now);
            Target.Tick(now);
            _alliance.Tick(now, deltaTime);
            Map.Tick(now, deltaTime, !Screens.HasModal);
            Order.Tick(now, deltaTime, !Screens.HasModal);
            Menu.Tick(now);
            _navigation.Tick();
            _hud.Tick(now, deltaTime, Screens.HasModal);
            NetLab.Tick(now);
            UiTween.Tick(deltaTime);
        }
    }
}
