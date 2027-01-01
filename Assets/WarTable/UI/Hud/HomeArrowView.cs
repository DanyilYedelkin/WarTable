using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Shows where the base is while it is off the screen. Moves along the edges of its parent.</summary>
    public sealed class HomeArrowView : MonoBehaviour
    {
        [SerializeField] internal Button _button;
        [SerializeField] internal RectTransform _arrow;
        [SerializeField] internal TMP_Text _distance;

        private readonly TextBuffer _text = new TextBuffer(8);
        private int _shownDistance = -1;

        /// <param name="home">In world space of the canvas.</param>
        public void Point(Vector3 home, int distance)
        {
            gameObject.SetActive(true);
            var area = (RectTransform)transform.parent;
            var rect = area.rect;
            var delta = (Vector2)area.InverseTransformPoint(home) - rect.center;
            var reach = Mathf.Max(Mathf.Abs(delta.x) / (rect.width / 2), Mathf.Abs(delta.y) / (rect.height / 2));
            ((RectTransform)transform).anchoredPosition = delta / Mathf.Max(reach, 1);
            _arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            if (distance == _shownDistance) return;
            _shownDistance = distance;
            _distance.SetText(_text.Clear().AppendInt(distance));
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
