using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Composition root: the one place where objects are created and the one Update that drives them, in a fixed order.</summary>
    public sealed class AppRoot : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal LocTable _locTable;
        [SerializeField] internal MapView _mapView;
        [SerializeField] internal HudView _hudView;
        [SerializeField] internal TargetSheet _targetSheet;
        [SerializeField] internal DispatchScreen _dispatchScreen;
        [SerializeField] internal ReportScreen _reportScreen;

        private FakeServer _server;
        private GameClient _client;
        private MapPresenter _map;
        private HudPresenter _hud;
        private BattlePresenter _battle;
        private ScreenStack _screens;

        private void Start()
        {
            Application.targetFrameRate = 60;
            Loc.Load(_locTable);
            ScreenShape.Tick();
            GameInput.ReserveRightStick();

            var world = WorldGenerator.Generate();
            var network = new NetworkConditions();
            _server = new FakeServer(world, new Army(600, 450, 300, 40), new ResourceBundle(12400, 9800, 6150, 1200), network);
            _client = new GameClient(_server, world);
            var viewport = new MapViewport(world.Size, 24f, 120f);

            _screens = new ScreenStack(_hudView._group, _hudView._homeButton);
            _map = new MapPresenter(_mapView, _client, viewport, world.Size);
            _hud = new HudPresenter(_hudView, _client, viewport, network, _theme);
            _battle = new BattlePresenter(_client, _map, viewport, _screens, _targetSheet, _dispatchScreen, _reportScreen, _hudView);
            _hud.ReportsRequested += _battle.OpenLatestReport;

            _client.Connect(Time.unscaledTimeAsDouble);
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
            _battle.Tick();
            _map.Tick(now, deltaTime, _screens.IsEmpty || !_dispatchScreen.IsOpen && !_reportScreen.IsOpen);
            _hud.Tick(now, deltaTime);
            UiTween.Tick(deltaTime);
        }
    }
}
