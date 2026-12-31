using UnityEngine;
using UnityEngine.Rendering;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Creates everything and owns the only Update.</summary>
    public sealed class AppRoot : MonoBehaviour
    {
        private const double MemberRallyInterval = 90;
        private const float FullRateAfterInput = 2f; // lists can still be scrolling
        private const int IdleFrameInterval = 2;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal LocTable _locTable;
        [SerializeField] internal MapView _mapView;
        [SerializeField] internal HudView _hudView;
        [SerializeField] internal TargetSheet _targetSheet;
        [SerializeField] internal DispatchScreen _dispatchScreen;
        [SerializeField] internal ReportScreen _reportScreen;
        [SerializeField] internal AllianceScreen _allianceScreen;

        private FakeServer _server;
        private GameClient _client;
        private MapPresenter _map;
        private HudPresenter _hud;
        private BattlePresenter _battle;
        private AlliancePresenter _alliance;
        private ScreenStack _screens;
        private MapViewport _viewport;

        private bool IsWired => _theme && _locTable && _mapView && _hudView && _targetSheet && _dispatchScreen && _reportScreen && _allianceScreen;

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
            Loc.Load(_locTable);
            ScreenShape.Tick();
            GameInput.ReserveRightStick();

            var world = WorldGenerator.Generate(
                nodeCount: DemoSettings.HasLargeMap ? WorldGenerator.LargeNodeCount : WorldGenerator.DefaultNodeCount);
            var network = new NetworkConditions();
            var army = new Army(600, 450, 300, 40);
            var roster = AllianceRoster.Generate(army.Power);
            _server = new FakeServer(world, army, new ResourceBundle(12400, 9800, 6150, 1200), network,
                roster: roster, memberRallyInterval: MemberRallyInterval);
            _client = new GameClient(_server, world);
            _viewport = new MapViewport(world.Size, 24f, 120f);

            _screens = new ScreenStack(_hudView._group, _hudView._homeButton);
            _map = new MapPresenter(_mapView, _client, _viewport, world.Size);
            _hud = new HudPresenter(_hudView, _client, _viewport, network, _theme);
            _battle = new BattlePresenter(_client, _map, _screens, _targetSheet, _dispatchScreen, _reportScreen, _hudView);
            _alliance = new AlliancePresenter(_client, roster, _screens, _allianceScreen, _hudView);
            _hud.ReportsRequested += _battle.OpenLatestReport;
            _alliance.RallyOpened += _battle.ShowRally;
            _alliance.RallyActionClicked += _battle.ActOnRally;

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
            _battle.Tick();
            _alliance.Tick(now, deltaTime);
            _map.Tick(now, deltaTime, !_screens.HasModal);
            _hud.Tick(now, deltaTime, _screens.HasModal);
            UiTween.Tick(deltaTime);

            // Input is still read in every frame, so the first touch brings the full rate back at once.
            var isBusy = GameInput.IdleTime < FullRateAfterInput || _viewport.IsMoving || UiTween.IsPlaying;
            OnDemandRendering.renderFrameInterval = isBusy ? 1 : IdleFrameInterval;
        }

        private void OnDisable() => OnDemandRendering.renderFrameInterval = 1;
    }
}
