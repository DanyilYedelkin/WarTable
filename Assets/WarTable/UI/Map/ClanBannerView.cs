using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Stands in the middle of a clan's land in the strategic view.</summary>
    public sealed class ClanBannerView : MonoBehaviour
    {
        [SerializeField] internal Image _cloth;
        [SerializeField] internal Image _emblem;
        [SerializeField] internal TMP_Text _name;

        private Vector2 _center;

        public void Set(Clan clan, Sprite emblem, Color color, Vector2 center)
        {
            _cloth.color = color;
            _emblem.sprite = emblem;
            _name.text = clan.Name;
            _center = center;
        }

        public void Place(float zoom) => ((RectTransform)transform).anchoredPosition = _center * zoom;
    }
}
