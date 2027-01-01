using UnityEngine;

namespace WarTable.UI
{
    public sealed class TabMark : MonoBehaviour, ITweenValue
    {
        [SerializeField] internal int _tabCount;

        private float _shown;

        public void Select(int tab) => UiTween.Value(this, _shown, tab, 0.2f);

        public void SetTweenValue(float value)
        {
            _shown = value;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(value / _tabCount, 0);
            rect.anchorMax = new Vector2((value + 1) / _tabCount, 0);
        }
    }
}
