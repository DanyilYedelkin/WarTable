using UnityEngine;
using UnityEngine.Rendering;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Creates everything and owns the only Update.</summary>
    public sealed class AppRoot : MonoBehaviour
    {
        private const float FullRateAfterInput = 2f; // lists can still be scrolling
        private const int IdleFrameInterval = 2;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal LocTable _locTable;
        [SerializeField] internal MapView _mapView;
        [SerializeField] internal HudView _hudView;
        [SerializeField] internal PlaceMenu _placeMenu;
        [SerializeField] internal OrderCard _orderCard;
        [SerializeField] internal TargetSheet _targetSheet;
        [SerializeField] internal DispatchScreen _dispatchScreen;
        [SerializeField] internal ReportScreen _reportScreen;
        [SerializeField] internal AllianceScreen _allianceScreen;

        private FakeServer _server;
        private GameClient _client;
        private MapPresenter _map;
        private HudPresenter _hud;
        private NavigationPresenter _navigation;
        private QuickOrderPresenter _order;
        private PlaceMenuPresenter _menu;
        private DispatchPresenter _dispatch;
        private TargetPresenter _target;
        private AlliancePresenter _alliance;
        private ScreenStack _screens;
        private MapViewport _viewport;

        private bool IsWired => _theme && _locTable && _mapView && _hudView && _placeMenu && _orderCard && _targetSheet && _dispatchScreen &&
            _reportScreen && _allianceScreen;

        private void Start()
        {
            enabled = false; // stays off if the setup below fails, instead of throwing every frame
            if (!IsWired)
            {
                Debug.LogError("The scene is out of date. Run War Table > Build Project.", this);
                return;
            }

            QualitySettings.vSyncCount = 0; // on a PC the limit below doesn't work with it
            Application.targetFrameRate = 60;
            UiTween.IsMotionReduced = _theme.ReducedMotion;
            Loc.Load(_locTable);
            ScreenShape.Tick();
            GameInput.ReserveRightStick();

            var army = new Army(600, 450, 300, 40);
            var roster = AllianceRoster.Generate(army.Power);
            var world = WorldGenerator.Generate(
                nodeCount: DemoSettings.HasLargeMap ? WorldGenerator.LargeNodeCount : WorldGenerator.DefaultNodeCount, roster: roster);
            var network = new NetworkConditions();
            _server = new FakeServer(world, army, new ResourceBundle(12400, 9800, 6150, 1200), network,
                activity: new WorldActivity { RallyInterval = 90, AttackInterval = 150, Gatherers = 6 });
            _client = new GameClient(_server, world);
            _viewport = new MapViewport(world.Size, 14f, 120f);

            _screens = new ScreenStack(_hudView._group, _hudView._homeButton);
            _map = new MapPresenter(_mapView, _client, _viewport, world.Size);
            _hud = new HudPresenter(_hudView, _client, _viewport, network, _theme);
            _navigation = new NavigationPresenter(_hudView, _client, _viewport, _mapView.MiniMapMaterial, world.Size);
            _dispatch = new DispatchPresenter(_client, _screens, _dispatchScreen, _hudView._toast);
            _target = new TargetPresenter(_client, _map, _screens, _targetSheet, _dispatch, _hudView._toast);
            _order = new QuickOrderPresenter(_client, _map, _mapView, _viewport, _screens, _orderCard, _hudView._toast);
            _menu = new PlaceMenuPresenter(_client, _map, _viewport, _screens, _placeMenu, _target, _order);
            var reports = new ReportPresenter(_client, _screens, _reportScreen);
            _alliance = new AlliancePresenter(_client, roster, _screens, _allianceScreen, _hudView);
            _order.ChangeRequested += _target.OpenDispatch;
            _order.Sent += _mapView.Effects.Seal;
            _dispatch.Sent += _mapView.Effects.Seal;
            _client.ReportReceived += report => _mapView.Effects.Outcome(_client.Nodes[report.NodeId], report.Victory);
            reports.PlacePicked += _target.ShowOnMap;
            _hud.ReportsRequested += reports.OpenLatest;
            _hud.RecallRequested += _target.Recall;
            _hud.AttackPicked += _target.ShowOnMap;
            _alliance.RallyOpened += _target.ShowRally;
            _alliance.RallyActionClicked += _target.ActOnRally;
            _alliance.BasePicked += _target.ShowOnMap;

            _hudView._toast.Show(Loc.Get("toast.pull"), _theme.Accent);
            _client.Connect(Time.unscaledTimeAsDouble);
            enabled = true;
        }

        private void Update()
        {
            var now = Time.unscaledTimeAsDouble;
            var deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            ScreenShape.Tick();
            GameInput.Tick();
            _server.Tick(now);
            _client.Tick(now);
            _screens.Tick();
            _dispatch.Tick(now);
            _target.Tick(now);
            _alliance.Tick(now, deltaTime);
            _map.Tick(now, deltaTime, !_screens.HasModal);
            _order.Tick(now, deltaTime, !_screens.HasModal);
            _menu.Tick(now);
            _navigation.Tick();
            _hud.Tick(now, deltaTime, _screens.HasModal);
            UiTween.Tick(deltaTime);

            // Input is still read in every frame, so the first touch brings the full rate back at once.
            var isBusy = GameInput.IdleTime < FullRateAfterInput || _viewport.IsMoving || _map.HasMarches || UiTween.IsPlaying;
            OnDemandRendering.renderFrameInterval = isBusy ? 1 : IdleFrameInterval;
        }

        private void OnDisable() => OnDemandRendering.renderFrameInterval = 1;
    }
}
