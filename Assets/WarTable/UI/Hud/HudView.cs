using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal ResourcePill[] _resources;
        [SerializeField] internal MarchSlotView[] _slots;
        [SerializeField] internal CanvasGroup _statusChip;
        [SerializeField] internal TMP_Text _statusText;
        [SerializeField] internal Button _homeButton;
        [SerializeField] internal Button _zoomInButton;
        [SerializeField] internal Button _zoomOutButton;
        [SerializeField] internal Button _reportsButton;
        [SerializeField] internal BadgeView _reportsBadge;
        [SerializeField] internal Button _allianceButton;
        [SerializeField] internal BadgeView _allianceBadge;
        [SerializeField] internal Button _netLabButton;
        [SerializeField] internal NetLabPanel _netLab;
        [SerializeField] internal PerformancePanel _performance;
        [SerializeField] internal ToastView _toast;
    }
}
