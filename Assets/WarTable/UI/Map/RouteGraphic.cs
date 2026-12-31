using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>All march routes in one mesh. It is rebuilt when the set of marches or the zoom changes, not when the map pans.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RouteGraphic : MaskableGraphic
    {
        private const float DashLength = 22f;
        private const float DashGap = 16f;
        private const int MaxDashes = 160;

        private readonly struct Route
        {
            public readonly Vector2 From;
            public readonly Vector2 To;
            public readonly Color32 Color;

            public Route(Vector2 from, Vector2 to, Color32 color)
            {
                From = from;
                To = to;
                Color = color;
            }
        }

        [SerializeField] internal float _thickness = 7f;

        private readonly List<Route> _routes = new List<Route>();

        public void SetRoutes(IReadOnlyList<March> marches, float zoom, UiTheme theme)
        {
            _routes.Clear();
            for (var i = 0; i < marches.Count; i++)
            {
                var march = marches[i];
                var tint = march.Phase == MarchPhase.Returning ? theme.Player : theme.Accent;
                if (march.Phase == MarchPhase.Pending) tint.a *= 0.45f;
                _routes.Add(new Route(
                    new Vector2(march.From.X, march.From.Y) * zoom,
                    new Vector2(march.To.X, march.To.Y) * zoom, tint));
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (var i = 0; i < _routes.Count; i++) AddRoute(vh, _routes[i]);
        }

        private void AddRoute(VertexHelper vh, in Route route)
        {
            var delta = route.To - route.From;
            var length = delta.magnitude;
            if (length < 1f) return;

            var direction = delta / length;
            var side = new Vector2(-direction.y, direction.x) * (_thickness * 0.5f);
            var step = Mathf.Max(DashLength + DashGap, length / MaxDashes);
            var dash = step * DashLength / (DashLength + DashGap);

            for (var at = 0f; at < length; at += step)
            {
                var a = route.From + direction * at;
                var b = route.From + direction * Mathf.Min(at + dash, length);
                var index = vh.currentVertCount;
                vh.AddVert(a - side, route.Color, Vector2.zero);
                vh.AddVert(a + side, route.Color, Vector2.zero);
                vh.AddVert(b + side, route.Color, Vector2.zero);
                vh.AddVert(b - side, route.Color, Vector2.zero);
                vh.AddTriangle(index, index + 1, index + 2);
                vh.AddTriangle(index + 2, index + 3, index);
            }
        }
    }
}
