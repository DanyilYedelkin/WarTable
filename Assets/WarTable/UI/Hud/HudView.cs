using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal CommanderView _commander;
        [SerializeField] internal ResourcePill[] _resources;
        [SerializeField] internal MarchSlotView[] _slots;
        [SerializeField] internal AlertView _alert;
        [SerializeField] internal CanvasGroup _statusChip;
        [SerializeField] internal TMP_Text _statusText;
        [SerializeField] internal MiniMapView _miniMap;
        [SerializeField] internal HomeArrowView _homeArrow;
        [SerializeField] internal ChatPreviewView _chatPreview;
        [SerializeField] internal Button _homeButton;
        [SerializeField] internal Button _zoomInButton;
        [SerializeField] internal Button _zoomOutButton;
        [SerializeField] internal Button _reportsButton;
        [SerializeField] internal BadgeView _reportsBadge;
        [SerializeField] internal Button _allianceButton;
        [SerializeField] internal BadgeView _allianceBadge;
        [SerializeField] internal Button _netLabButton;
        [SerializeField] internal NetLabPanel _netLab;
        [SerializeField] internal NetworkLogPanel _networkLog;
        [SerializeField] internal PerformancePanel _performance;
        [SerializeField] internal ToastView _toast;
        [SerializeField] internal LootFlightView _loot;
    }
}
