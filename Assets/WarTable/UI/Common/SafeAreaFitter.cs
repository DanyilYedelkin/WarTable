using UnityEngine;

namespace WarTable.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private void OnEnable()
        {
            ScreenShape.Changed += Apply;
            Apply();
        }

        private void OnDisable() => ScreenShape.Changed -= Apply;

        private void Apply()
        {
            var size = ScreenShape.Size;
            if (size.x <= 0 || size.y <= 0) return;
            var safe = ScreenShape.SafeArea;
            var rect = (RectTransform)transform;
            rect.anchorMin = safe.min / size;
            rect.anchorMax = safe.max / size;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
