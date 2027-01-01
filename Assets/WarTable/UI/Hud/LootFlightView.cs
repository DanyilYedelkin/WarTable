using UnityEngine;

namespace WarTable.UI
{
    /// <summary>Icons that fly from the base to the resources when an army brings loot home.</summary>
    public sealed class LootFlightView : MonoBehaviour
    {
        private const int IconsPerResource = 4;
        private const float Interval = 0.06f;
        private const float Spread = 110f;

        [SerializeField] internal LootIconView _iconPrefab;

        private ComponentPool<LootIconView> _pool;

        private void Awake() => _pool = new ComponentPool<LootIconView>(_iconPrefab, transform, IconsPerResource * 4);

        /// <param name="from">From the middle of the screen, in canvas units.</param>
        public void Fly(Sprite icon, Color color, Vector2 from, ResourcePill target)
        {
            var rect = ((RectTransform)transform).rect;
            from = new Vector2(Mathf.Clamp(from.x, rect.xMin, rect.xMax), Mathf.Clamp(from.y, rect.yMin, rect.yMax));
            Vector2 to = transform.InverseTransformPoint(target._icon.position);
            var side = Vector2.Perpendicular(to - from).normalized;
            for (var i = 0; i < IconsPerResource; i++)
            {
                var view = _pool.Get();
                var bend = Vector2.Lerp(from, to, 0.3f) + side * ((i - (IconsPerResource - 1) / 2f) * Spread);
                view.Fly(icon, color, from, bend, to, i * Interval, () =>
                {
                    _pool.Release(view);
                    target.Bump();
                });
            }
        }
    }
}
