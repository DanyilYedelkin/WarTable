using System;
using UnityEngine;

namespace WarTable.UI
{
    /// <summary>Two authored placements of the same panel. A bottom sheet on a phone becomes a side panel on a wide screen.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class OrientationLayout : MonoBehaviour
    {
        [Serializable]
        public struct Placement
        {
            public Vector2 AnchorMin;
            public Vector2 AnchorMax;
            public Vector2 Pivot;
            public Vector2 Position;
            public Vector2 Size;

            public Placement(Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
            {
                AnchorMin = anchorMin;
                AnchorMax = anchorMax;
                Pivot = pivot;
                Position = position;
                Size = size;
            }
        }

        [SerializeField] internal Placement _portrait;
        [SerializeField] internal Placement _landscape;

        private void OnEnable()
        {
            ScreenShape.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => ScreenShape.Changed -= Refresh;

        private void Refresh() => Apply(ScreenShape.IsLandscape);

        internal void Apply(bool landscape)
        {
            var placement = landscape ? _landscape : _portrait;
            var rect = (RectTransform)transform;
            rect.anchorMin = placement.AnchorMin;
            rect.anchorMax = placement.AnchorMax;
            rect.pivot = placement.Pivot;
            rect.anchoredPosition = placement.Position;
            rect.sizeDelta = placement.Size;
        }
    }
}
