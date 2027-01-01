using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>The strategic view. The further the map is zoomed out, the more it looks like a table with pieces.</summary>
    public sealed class TableLayer : MonoBehaviour
    {
        private const int FieldSize = 256;

        private static readonly int TableId = Shader.PropertyToID("_Table");
        private static readonly int LandsId = Shader.PropertyToID("_Lands");

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RawImage _terrain;
        [SerializeField] internal RawImage _grid;
        [SerializeField] internal RouteGraphic _routes;
        [SerializeField] internal CanvasGroup _markers;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal PieceGraphic _pieces;
        [SerializeField] internal ClanBannerView[] _banners;

        private readonly List<MarkerInfo> _places = new List<MarkerInfo>();
        private readonly Color32[] _pixels = new Color32[FieldSize * FieldSize];
        private IReadOnlyList<MapNode> _nodes;
        private TerritoryField _field;
        private Texture2D _lands;
        private Material _terrainMaterial;
        private Material _routeMaterial;
        private Material _miniMapMaterial;
        private float _zoom;
        private bool _isDirty;

        public float Blend { get; private set; } = -1;
        public bool ShowsPieces => Blend >= 0.55f;
        /// <summary>Everything that is a piece on the table.</summary>
        public IReadOnlyList<MarkerInfo> Places => _places;
        public Material MiniMapMaterial => _miniMapMaterial;

        public void Bind(IReadOnlyList<MapNode> nodes, float worldSize, int homeId)
        {
            _nodes = nodes;
            _field = new TerritoryField(FieldSize, worldSize);
            _lands = new Texture2D(FieldSize, FieldSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            _terrainMaterial = _terrain.material = WithLands(_terrain.material);
            _miniMapMaterial = WithLands(_terrain.material);
            _miniMapMaterial.SetFloat(TableId, 1);
            _routeMaterial = _routes.material = new Material(_routes.material);

            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                if (node.Kind == NodeKind.Base || node.Kind == NodeKind.Stronghold)
                    _places.Add(new MarkerInfo { Key = node.Id, NodeId = node.Id, Position = node.Position, Count = 1 });
            }
            _places.Sort((a, b) => b.Position.Y.CompareTo(a.Position.Y));
            _pieces.Bind(nodes, _places, homeId);
            for (var i = 0; i < _banners.Length; i++) SetBanner(i);
            _isDirty = true;
        }

        public void OwnersChanged() => _isDirty = true;

        public void Tick(MapViewport viewport)
        {
            if (_isDirty) PaintLands();
            if (_isDirty || _zoom != viewport.Zoom && viewport.TableBlend > 0)
            {
                _pieces.Draw(viewport.Zoom);
                foreach (var banner in _banners) banner.Place(viewport.Zoom);
            }
            _isDirty = false;
            _zoom = viewport.Zoom;
            if (Blend == viewport.TableBlend) return;

            Blend = viewport.TableBlend;
            _terrainMaterial.SetFloat(TableId, Blend);
            _routeMaterial.SetFloat(TableId, Blend);
            _grid.canvasRenderer.SetAlpha(1 - Blend);
            // both at once would be hard to read, so the markers are almost gone when the pieces appear
            _markers.alpha = 1 - Mathf.InverseLerp(0.25f, 0.6f, Blend);
            _group.alpha = Mathf.InverseLerp(0.5f, 0.85f, Blend);
        }

        private Material WithLands(Material source)
        {
            var material = new Material(source);
            material.SetTexture(LandsId, _lands);
            return material;
        }

        private void SetBanner(int clanId)
        {
            var place = ClanLand.FindBannerPlace(_nodes, _places, clanId);
            _banners[clanId].gameObject.SetActive(place.HasValue);
            var color = clanId == Clans.Own ? _theme.Ally : _theme.RivalColors[clanId - 1];
            if (place.HasValue) _banners[clanId].Set(Clans.All[clanId], _theme.ClanEmblems[clanId], color, place.Value.ToVector2());
        }

        private void PaintLands()
        {
            _field.Update(_nodes);
            for (var i = 0; i < _pixels.Length; i++)
            {
                Color32 color = _field.Sides[i] == TerritoryField.NoSide ? Color.clear : _theme.SideColor(_nodes[_field.Sides[i]]);
                color.a = (byte)(_field.Strength[i] * 255);
                _pixels[i] = color;
            }
            _lands.SetPixels32(_pixels);
            _lands.Apply();
        }

        private void OnDestroy()
        {
            UiExtensions.Release(_lands);
            UiExtensions.Release(_terrainMaterial);
            UiExtensions.Release(_miniMapMaterial);
            UiExtensions.Release(_routeMaterial);
        }
    }
}
