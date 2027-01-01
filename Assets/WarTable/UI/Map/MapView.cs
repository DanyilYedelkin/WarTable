using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MapView : MonoBehaviour
    {
        private const float MarkerCell = 118f;
        private const float MarkerMargin = 90f;
        private const float TapRadius = 74f;
        private const int MaxCreatedPerFrame = 6;
        private const float NameZoom = 52f;

        private static readonly ProfilerMarker RefreshMarker = new ProfilerMarker("WarTable.Map.RefreshMarkers");
        private static readonly ProfilerMarker MarchesMarker = new ProfilerMarker("WarTable.Map.Marches");

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal MapInputSurface _input;
        [SerializeField] internal RawImage _terrain;
        [SerializeField] internal RawImage _grid;
        [SerializeField] internal RectTransform _content;
        [SerializeField] internal TableLayer _table;
        [SerializeField] internal RectTransform _markerRoot;
        [SerializeField] internal MapEffects _effects;
        [SerializeField] internal RectTransform _tokenRoot;
        [SerializeField] internal RouteGraphic _routes;
        [SerializeField] internal RectTransform _selection;
        [SerializeField] internal CanvasGroup _reticle;
        [SerializeField] internal OrderOverlay _order;
        [SerializeField] internal MarkerView _markerPrefab;
        [SerializeField] internal MarkerView _basePrefab;
        [SerializeField] internal MarchTokenView _tokenPrefab;

        private readonly MarkerClusterer _clusterer = new MarkerClusterer(MarkerCell);
        private readonly List<MarkerInfo> _visible = new List<MarkerInfo>(256);
        private readonly Dictionary<long, MarkerView> _markers = new Dictionary<long, MarkerView>(256);
        private readonly List<long> _stale = new List<long>(64);
        private readonly List<MarchTokenView> _tokens = new List<MarchTokenView>();
        private readonly List<int> _pinnedTargets = new List<int>();

        private ComponentPool<MarkerView> _markerPool;
        private ComponentPool<MarkerView> _basePool;
        private ComponentPool<MarchTokenView> _tokenPool;
        private MapViewport _viewport;
        private IReadOnlyList<MapNode> _nodes;
        private float _worldSize;
        private int _homeId;
        private int _seenVersion = -1;
        private float _drawnZoom;
        private bool _dataDirty = true;
        private bool _hasMissingMarkers;
        private int _stamp;
        private int _selectedId = -1;
        private double _now;
        private long _shownSecond;

        public MapInputSurface Surface => _input;
        public OrderOverlay Order => _order;
        public MapEffects Effects => _effects;
        public Material MiniMapMaterial => _table.MiniMapMaterial;
        /// <summary>What can be picked now: markers, or pieces in the strategic view.</summary>
        public IReadOnlyList<MarkerInfo> Visible => _table.ShowsPieces ? _table.Places : _visible;
        private bool ShowsNames => _viewport.Zoom >= NameZoom;

        public void Bind(MapViewport viewport, IReadOnlyList<MapNode> nodes, float worldSize, int homeId)
        {
            _viewport = viewport;
            _nodes = nodes;
            _worldSize = worldSize;
            _homeId = homeId;
            _input.Bind(viewport);
            _markerPool = new ComponentPool<MarkerView>(_markerPrefab, _markerRoot, 70);
            _basePool = new ComponentPool<MarkerView>(_basePrefab, _markerRoot, 20);
            _tokenPool = new ComponentPool<MarchTokenView>(_tokenPrefab, _tokenRoot, 3);
            _effects.Bind();
            _table.Bind(nodes, worldSize, homeId);
            _clusterer.SetPinned(homeId, true);
            _selection.gameObject.SetActive(false);
            UpdateViewSize();
        }

        public void NodesChanged(bool isCaptured)
        {
            _dataDirty = true;
            _clusterer.Invalidate();
            if (isCaptured) _table.OwnersChanged();
        }

        public void PopMarker(int nodeId)
        {
            if (_markers.TryGetValue(nodeId, out var marker)) marker.Pop();
        }

        public void Select(int nodeId)
        {
            if (_selectedId == nodeId) return;
            if (_selectedId >= 0) Unpin(_selectedId);
            _selectedId = nodeId;
            _selection.gameObject.SetActive(nodeId >= 0);
            if (nodeId < 0) return;

            _clusterer.SetPinned(nodeId, true);
            _dataDirty = true;
            PlaceSelection();
            UiTween.Scale(_selection, 1.5f, 1f, 0.25f);
        }

        public void SetMarches(IReadOnlyList<March> marches)
        {
            // pin new targets first, Unpin checks the current list
            var previous = _pinnedTargets.Count;
            for (var i = 0; i < marches.Count; i++)
            {
                if (marches[i].Owner != NodeOwner.Player && !AttackRules.IsAttack(marches[i], _nodes)) continue;
                _pinnedTargets.Add(marches[i].TargetId);
                _clusterer.SetPinned(marches[i].TargetId, true);
            }
            for (var i = previous - 1; i >= 0; i--)
            {
                var id = _pinnedTargets[i];
                _pinnedTargets.RemoveAt(i);
                Unpin(id);
            }

            while (_tokens.Count < marches.Count) _tokens.Add(_tokenPool.Get());
            while (_tokens.Count > marches.Count)
            {
                _tokenPool.Release(_tokens[_tokens.Count - 1]);
                _tokens.RemoveAt(_tokens.Count - 1);
            }
            for (var i = 0; i < marches.Count; i++) _tokens[i].Bind(marches[i], AttackRules.IsAttack(marches[i], _nodes));

            _routes.SetRoutes(marches, _nodes, _viewport.Zoom, _theme);
            _dataDirty = true;
        }

        public void Tick(IReadOnlyList<March> marches, double now)
        {
            _now = now;
            UpdateViewSize();
            _input.Tick();
            _table.Tick(_viewport);
            _reticle.alpha = GameInput.IsNavigating ? 1 : 0;

            var zoomChanged = _drawnZoom != _viewport.Zoom;
            if (_seenVersion != _viewport.Version || _dataDirty || _hasMissingMarkers)
            {
                using (RefreshMarker.Auto())
                {
                    MoveCamera();
                    if (_table.Blend < 1) RefreshMarkers(zoomChanged);
                }
                if (zoomChanged)
                {
                    _routes.SetRoutes(marches, _nodes, _viewport.Zoom, _theme);
                    PlaceSelection();
                    _effects.SetZoom(_viewport.Zoom);
                }
                _seenVersion = _viewport.Version;
                _drawnZoom = _viewport.Zoom;
                _dataDirty = false;
            }

            if (_shownSecond != (long)now)
            {
                _shownSecond = (long)now;
                foreach (var pair in _markers) pair.Value.Tick(now, ShowsNames);
            }

            using (MarchesMarker.Auto())
            {
                for (var i = 0; i < _tokens.Count && i < marches.Count; i++) PlaceToken(_tokens[i], marches[i].PositionAt(now));
            }
        }

        public bool TryPick(Vector2 view, out MarkerInfo picked)
        {
            picked = default;
            var best = TapRadius;
            var visible = Visible;
            for (var i = 0; i < visible.Count; i++)
            {
                var position = _viewport.WorldToView(visible[i].Position);
                var distance = Vector2.Distance(view, position.ToVector2());
                if (distance >= best) continue;
                best = distance;
                picked = visible[i];
            }
            return best < TapRadius;
        }

        private void UpdateViewSize()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size.x > 0 && size.y > 0) _viewport.SetViewSize(size.x, size.y);
        }

        private void MoveCamera()
        {
            var width = _viewport.ViewSize.X / _viewport.Zoom;
            var height = _viewport.ViewSize.Y / _viewport.Zoom;
            var x = _viewport.Center.X - width / 2;
            var y = _viewport.Center.Y - height / 2;
            _terrain.uvRect = new Rect(x / _worldSize, y / _worldSize, width / _worldSize, height / _worldSize);
            _grid.uvRect = new Rect(x, y, width, height);
            _content.anchoredPosition = -ToContent(_viewport.Center);
        }

        private void RefreshMarkers(bool zoomChanged)
        {
            var clusterings = _clusterer.RebuildCount;
            _clusterer.CollectVisible(_nodes, _viewport, MarkerMargin, _visible);
            var isRegrouped = zoomChanged && _clusterer.RebuildCount != clusterings;
            _stamp++;
            _hasMissingMarkers = false;
            var created = 0;

            for (var i = 0; i < _visible.Count; i++)
            {
                var info = _visible[i];
                var isNew = !_markers.TryGetValue(info.Key, out var marker);
                if (isNew)
                {
                    var pool = PoolOf(!info.IsCluster && _nodes[info.NodeId].Kind == NodeKind.Base);
                    if (pool.IsEmpty && ++created > MaxCreatedPerFrame)
                    {
                        _hasMissingMarkers = true; // the rest appears in the next frames
                        continue;
                    }
                    marker = pool.Get();
                    marker.Place(info.Position, _viewport.Zoom);
                    marker.Appear(isRegrouped ? FindOrigin(info.Position) : info.Position);
                    _markers.Add(info.Key, marker);
                }
                marker.LastSeen = _stamp;
                marker.Bind(_nodes[info.NodeId], info.Count, info.Key == _homeId);
                marker.Tick(_now, ShowsNames);
                if (zoomChanged || _dataDirty) marker.Place(info.Position, _viewport.Zoom);
            }

            foreach (var pair in _markers)
            {
                if (pair.Value.LastSeen != _stamp) _stale.Add(pair.Key);
            }
            for (var i = 0; i < _stale.Count; i++)
            {
                var marker = _markers[_stale[i]];
                PoolOf(marker.IsBase).Release(marker);
                _markers.Remove(_stale[i]);
            }
            _stale.Clear();
        }

        private ComponentPool<MarkerView> PoolOf(bool isBase) => isBase ? _basePool : _markerPool;

        /// <summary>The closest marker of the previous clustering, or the same position if there is none nearby.</summary>
        private Float2 FindOrigin(Float2 position)
        {
            var origin = position;
            var closest = MarkerCell * 1.5f / _viewport.Zoom;
            foreach (var pair in _markers)
            {
                if (pair.Value.LastSeen != _stamp - 1) continue;
                var distance = Float2.Distance(pair.Value.Position, position);
                if (distance >= closest) continue;
                closest = distance;
                origin = pair.Value.Position;
            }
            return origin;
        }

        // armies outside the screen would rebuild the canvas in every frame
        private void PlaceToken(MarchTokenView token, Float2 position)
        {
            var view = _viewport.WorldToView(position);
            var isVisible = Mathf.Abs(view.X) < _viewport.ViewSize.X / 2 + MarkerMargin && Mathf.Abs(view.Y) < _viewport.ViewSize.Y / 2 + MarkerMargin;
            if (token.gameObject.activeSelf != isVisible) token.gameObject.SetActive(isVisible);
            if (!isVisible) return;
            token.SetTable(_table.Blend);
            ((RectTransform)token.transform).anchoredPosition = ToContent(position) + token.Offset;
        }

        private void PlaceSelection()
        {
            if (_selectedId >= 0) _selection.anchoredPosition = ToContent(_nodes[_selectedId].Position);
        }

        private void Unpin(int nodeId)
        {
            if (nodeId == _homeId || nodeId == _selectedId || _pinnedTargets.Contains(nodeId)) return;
            _clusterer.SetPinned(nodeId, false);
            _dataDirty = true;
        }

        private Vector2 ToContent(Float2 world) => world.ToVector2() * _viewport.Zoom;
    }
}
