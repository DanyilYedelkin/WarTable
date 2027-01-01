using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>One quad per route. Route.shader draws and moves the arrows, so the mesh changes only with the marches and the zoom.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RouteGraphic : MaskableGraphic
    {
        private const float Speed = 60f;

        private readonly struct Route
        {
            public readonly Vector2 From;
            public readonly Vector2 To;
            public readonly Color32 Color;
            public readonly float Speed;

            public Route(Vector2 from, Vector2 to, Color32 color, float speed)
            {
                From = from;
                To = to;
                Color = color;
                Speed = speed;
            }
        }

        [SerializeField] internal float _thickness = 18f;

        private readonly List<Route> _routes = new List<Route>();

        public void SetRoutes(IReadOnlyList<March> marches, IReadOnlyList<MapNode> nodes, float zoom, UiTheme theme)
        {
            _routes.Clear();
            for (var i = 0; i < marches.Count; i++)
            {
                var march = marches[i];
                if (march.Phase == MarchPhase.Stationed) continue;
                var isPending = march.Phase == MarchPhase.Pending;
                var tint = theme.MarchColor(march);
                if (isPending || march.Owner != NodeOwner.Player && !AttackRules.IsAttack(march, nodes)) tint.a *= 0.45f;
                var from = march.From.ToVector2() * zoom;
                var to = march.To.ToVector2() * zoom;
                var speed = isPending || UiTween.IsMotionReduced ? 0 : Speed;
                _routes.Add(march.Phase == MarchPhase.Returning ? new Route(to, from, tint, speed) : new Route(from, to, tint, speed));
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

            var half = _thickness / 2;
            var side = new Vector2(-delta.y, delta.x) * (half / length);
            var index = vh.currentVertCount;
            AddVertex(vh, route, route.From - side, 0, -half);
            AddVertex(vh, route, route.From + side, 0, half);
            AddVertex(vh, route, route.To + side, length, half);
            AddVertex(vh, route, route.To - side, length, -half);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 2, index + 3, index);
        }

        private static void AddVertex(VertexHelper vh, in Route route, Vector2 position, float along, float across)
        {
            var vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = route.Color;
            vertex.uv0 = new Vector4(along, across, route.Speed, 0);
            vh.AddVert(vertex);
        }
    }
}
