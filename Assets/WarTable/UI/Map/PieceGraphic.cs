using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Wooden pieces of the strategic view: a tower for every base and stronghold, a banner for every clan. All in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PieceGraphic : MaskableGraphic
    {
        private const float TowerSize = 66f;
        private const float HomeSize = 96f;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal Sprite _shadow;

        private IReadOnlyList<MapNode> _nodes;
        private IReadOnlyList<MarkerInfo> _places;
        private int _homeId;
        private float _zoom;

        public override Texture mainTexture => _shadow != null ? _shadow.texture : base.mainTexture;

        public void Bind(IReadOnlyList<MapNode> nodes, IReadOnlyList<MarkerInfo> places, int homeId)
        {
            _nodes = nodes;
            _places = places;
            _homeId = homeId;
        }

        public void Draw(float zoom)
        {
            _zoom = zoom;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_nodes == null) return;
            // from the top of the map to the bottom, so that the closer pieces cover the others
            for (var i = 0; i < _places.Count; i++)
            {
                var node = _nodes[_places[i].NodeId];
                var size = node.Id == _homeId ? HomeSize : TowerSize;
                var foot = node.Position.ToVector2() * _zoom - new Vector2(0, size * 0.42f);
                AddQuad(vh, _shadow, foot + new Vector2(size * 0.1f, size * 0.03f), new Vector2(size * 0.84f, size * 0.3f), new Color32(0x20, 0x14, 0x08, 0x68));
                AddQuad(vh, node.Kind == NodeKind.Base ? _theme.Tower : _theme.Fort, foot + new Vector2(0, size * 0.46f), new Vector2(size, size),
                    node.Id == _homeId ? _theme.Accent : _theme.Wood);
            }
        }

        private static void AddQuad(VertexHelper vh, Sprite sprite, Vector2 center, Vector2 size, Color32 tint)
        {
            var uv = DataUtility.GetOuterUV(sprite);
            var half = size / 2;
            var index = vh.currentVertCount;
            vh.AddVert(center - half, tint, new Vector2(uv.x, uv.y));
            vh.AddVert(center + new Vector2(-half.x, half.y), tint, new Vector2(uv.x, uv.w));
            vh.AddVert(center + half, tint, new Vector2(uv.z, uv.w));
            vh.AddVert(center + new Vector2(half.x, -half.y), tint, new Vector2(uv.z, uv.y));
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
