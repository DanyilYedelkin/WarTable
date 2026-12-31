using UnityEngine;
using UnityEngine.EventSystems;

namespace WarTable.UI
{
    /// <summary>One frame that follows the selected control. Visible only while the player uses a gamepad or keyboard.</summary>
    public sealed class FocusRing : MonoBehaviour
    {
        private const float Padding = 10f;

        [SerializeField] internal CanvasGroup _group;

        private readonly Vector3[] _corners = new Vector3[4];

        private void LateUpdate()
        {
            var selected = GameInput.IsNavigating && EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject
                : null;
            var target = selected != null && selected.activeInHierarchy ? selected.transform as RectTransform : null;
            _group.alpha = target != null ? 1 : 0;
            if (target == null) return;

            var rect = (RectTransform)transform;
            var parent = rect.parent;
            target.GetWorldCorners(_corners);
            var min = parent.InverseTransformPoint(_corners[0]);
            var max = parent.InverseTransformPoint(_corners[2]);
            var goal = new Rect(min.x - Padding, min.y - Padding, max.x - min.x + Padding * 2, max.y - min.y + Padding * 2);

            var t = 1 - Mathf.Exp(-28f * Time.unscaledDeltaTime);
            rect.localPosition = Vector3.Lerp(rect.localPosition, goal.center, t);
            rect.sizeDelta = Vector2.Lerp(rect.sizeDelta, goal.size, t);
        }
    }
}
