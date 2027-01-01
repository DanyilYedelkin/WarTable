using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MarchTokenView : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal Image _border;
        [SerializeField] internal Image _plate;
        [SerializeField] internal Image _icon;
        [SerializeField] internal CanvasGroup _disc;
        [SerializeField] internal CanvasGroup _pieceGroup;
        [SerializeField] internal Image _piece;

        private const float GathererScale = 0.72f;
        private const float GuardScale = 0.8f;
        private static readonly Vector2 GuardOffset = new Vector2(62, 44);

        private long _key;

        /// <summary>Guards stand beside the base, so that it stays visible.</summary>
        public Vector2 Offset { get; private set; }

        public void Bind(March march, bool isAttack)
        {
            var leader = TroopType.Infantry;
            for (var i = 1; i < Troops.TypeCount; i++)
            {
                if (march.Army[(TroopType)i] > march.Army[leader]) leader = (TroopType)i;
            }
            var isRally = march.Phase == MarchPhase.Rally;
            _icon.sprite = isRally ? _theme.RallyIcon : _theme.TroopIcons[(int)leader];
            var isGuard = march.Phase == MarchPhase.Stationed;
            Offset = isGuard ? GuardOffset : Vector2.zero;
            transform.localScale = Vector3.one * (isRally || isAttack ? 1.4f : isGuard ? GuardScale : march.Owner != NodeOwner.Player ? GathererScale : 1f);
            if (march.Phase == MarchPhase.Pending && march.Key != _key) UiTween.Scale(transform, 0, 1, 0.3f, 0, Ease.Back);
            _key = march.Key;
            _border.sprite = _plate.sprite = march.Owner == NodeOwner.Enemy ? _theme.RivalMarchPlate : _theme.MarchPlate;
            _plate.color = _theme.MarchColor(march);
            _piece.color = _theme.PieceColor(_plate.color);
            _group.alpha = march.Phase == MarchPhase.Pending ? 0.5f : 1f;
        }

        /// <param name="blend">1 shows a wooden piece instead of the disc.</param>
        public void SetTable(float blend)
        {
            if (_pieceGroup.alpha == blend) return;
            _pieceGroup.alpha = blend;
            _disc.alpha = 1 - blend;
        }
    }
}
