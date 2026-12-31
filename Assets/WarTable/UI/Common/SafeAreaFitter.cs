using UnityEngine;

namespace WarTable.UI
{
    /// <summary>Keeps content clear of notches, punch holes and the home indicator.</summary>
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
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var safe = Screen.safeArea;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            rect.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
