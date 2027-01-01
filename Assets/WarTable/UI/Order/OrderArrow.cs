using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    /// <summary>The arrow of an order that is being drawn. Its tip follows the finger with a small delay and its middle with a larger one.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class OrderArrow : MaskableGraphic
    {
        private const int Segments = 20;
        private const float StartWidth = 7f;
        private const float EndWidth = 17f;
        private const float HeadWidth = 44f;
        private const float HeadLength = 66f;
        private const float Rim = 6f;
        private const float Soft = 2f;
        private const float MinLength = 30f;
        private const float Bend = 0.13f;
        private const float MaxBend = 130f;
        private const float MiddleLag = 3f; // times slower than the tip

        private static readonly Color RimColor = new Color32(0x1B, 0x14, 0x0C, 0xD8);

        private Vector2 _from;
        private Vector2 _tip;
        private Vector2 _middle;
        private Vector2 _tipSpeed;
        private Vector2 _middleSpeed;

        public void Begin(Vector2 from)
        {
            _from = _tip = _middle = from;
            _tipSpeed = _middleSpeed = Vector2.zero;
            SetVerticesDirty();
        }

        /// <param name="lag">Seconds. Zero moves the arrow at once.</param>
        public void Follow(Vector2 from, Vector2 tip, float lag, float deltaTime)
        {
            var delta = tip - from;
            // bends up, like a throw; straight up it bends to the side that it came from
            var side = new Vector2(-delta.y, delta.x).normalized * (delta.x < 0 ? -1 : 1);
            var middle = (from + tip) / 2 + side * Mathf.Min(delta.magnitude * Bend, MaxBend);
            if (lag > 0 && deltaTime > 0)
            {
                tip = Vector2.SmoothDamp(_tip, tip, ref _tipSpeed, lag, float.MaxValue, deltaTime);
                middle = Vector2.SmoothDamp(_middle, middle, ref _middleSpeed, lag * MiddleLag, float.MaxValue, deltaTime);
            }
            if (_from == from && (_tip - tip).sqrMagnitude < 0.01f && (_middle - middle).sqrMagnitude < 0.01f) return;
            _from = from;
            _tip = tip;
            _middle = middle;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if ((_tip - _from).magnitude < MinLength) return;
            AddShape(vh, Rim, RimColor);
            AddShape(vh, 0, color);
        }

        private void AddShape(VertexHelper vh, float grow, Color tint)
        {
            var clear = tint;
            clear.a = 0;
            var control = _middle * 2 - (_from + _tip) / 2; // so that the curve goes through the middle
            var headStart = Mathf.Clamp01(1 - HeadLength / (Vector2.Distance(_from, _middle) + Vector2.Distance(_middle, _tip)));
            var first = vh.currentVertCount;
            for (var i = 0; i <= Segments; i++)
            {
                var t = headStart * i / Segments;
                var side = Side(control, t);
                var width = Mathf.Lerp(StartWidth, EndWidth, t) + grow;
                AddRow(vh, Point(control, t), side, width, tint, clear);
                if (i == 0) continue;
                for (var strip = 0; strip < 3; strip++)
                {
                    var a = first + (i - 1) * 4 + strip;
                    vh.AddTriangle(a, a + 1, a + 5);
                    vh.AddTriangle(a + 5, a + 4, a);
                }
            }

            var neck = Point(control, headStart);
            var along = (_tip - neck).normalized;
            var across = new Vector2(-along.y, along.x);
            var index = vh.currentVertCount;
            vh.AddVert(_tip + along * grow * 1.6f, tint, Vector4.zero);
            vh.AddVert(neck + across * (HeadWidth + grow * 1.3f) - along * (12 + grow), tint, Vector4.zero);
            vh.AddVert(neck + along * (6 - grow), tint, Vector4.zero);
            vh.AddVert(neck - across * (HeadWidth + grow * 1.3f) - along * (12 + grow), tint, Vector4.zero);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 2, index + 3, index);
        }

        private static void AddRow(VertexHelper vh, Vector2 center, Vector2 side, float width, Color tint, Color clear)
        {
            vh.AddVert(center + side * (width + Soft), clear, Vector4.zero);
            vh.AddVert(center + side * width, tint, Vector4.zero);
            vh.AddVert(center - side * width, tint, Vector4.zero);
            vh.AddVert(center - side * (width + Soft), clear, Vector4.zero);
        }

        private Vector2 Point(Vector2 control, float t) => Vector2.Lerp(Vector2.Lerp(_from, control, t), Vector2.Lerp(control, _tip, t), t);

        private Vector2 Side(Vector2 control, float t)
        {
            var along = Vector2.Lerp(control - _from, _tip - control, t).normalized;
            return new Vector2(-along.y, along.x);
        }
    }
}
