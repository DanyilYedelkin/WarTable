using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MarchTokenView : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal Image _plate;
        [SerializeField] internal Image _icon;

        public void Bind(March march)
        {
            var leader = TroopType.Infantry;
            for (var i = 1; i < Troops.TypeCount; i++)
            {
                if (march.Army[(TroopType)i] > march.Army[leader]) leader = (TroopType)i;
            }
            _icon.sprite = _theme.TroopIcons[(int)leader];
            _plate.color = _theme.MarchColor(march.Phase);
            _group.alpha = march.Phase == MarchPhase.Pending ? 0.5f : 1f;
        }
    }
}
