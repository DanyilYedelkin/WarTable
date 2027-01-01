using UnityEngine;
using UnityEngine.Rendering;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Starts the game and owns the only Update.</summary>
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

        private GameSession _session;

        internal bool IsWired => _theme && _locTable && _mapView && _hudView && _placeMenu && _orderCard && _targetSheet && _dispatchScreen &&
            _reportScreen && _allianceScreen && _hudView._networkLog;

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

            var nodeCount = DemoSettings.HasLargeMap ? WorldGenerator.LargeNodeCount : WorldGenerator.DefaultNodeCount;
            _session = new GameSession(this, GameSetup.Create(nodeCount), Time.unscaledTimeAsDouble);
            enabled = true;
        }

        private void Update()
        {
            ScreenShape.Tick();
            GameInput.Tick();
            _session.Tick(Time.unscaledTimeAsDouble, Mathf.Min(Time.unscaledDeltaTime, 0.1f));

            // Input is still read in every frame, so the first touch brings the full rate back at once.
            var isBusy = GameInput.IdleTime < FullRateAfterInput || _session.IsMoving;
            OnDemandRendering.renderFrameInterval = isBusy ? 1 : IdleFrameInterval;
        }

        private void OnDisable() => OnDemandRendering.renderFrameInterval = 1;
    }
}
