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

        private static readonly ProfilerMarker RefreshMarker = new ProfilerMarker("WarTable.Map.RefreshMarkers");
        private static readonly ProfilerMarker MarchesMarker = new ProfilerMarker("WarTable.Map.Marches");

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal MapInputSurface _input;
        [SerializeField] internal RawImage _terrain;
        [SerializeField] internal RawImage _grid;
        [SerializeField] internal RectTransform _content;
        [SerializeField] internal RectTransform _markerRoot;
        [SerializeField] internal RectTransform _tokenRoot;
        [SerializeField] internal RouteGraphic _routes;
        [SerializeField] internal RectTransform _selection;
        [SerializeField] internal CanvasGroup _reticle;
        [SerializeField] internal MarkerView _markerPrefab;
        [SerializeField] internal MarchTokenView _tokenPrefab;

        private readonly MarkerClusterer _clusterer = new MarkerClusterer(MarkerCell);
        private readonly List<MarkerInfo> _visible = new List<MarkerInfo>(256);
        private readonly Dictionary<long, MarkerView> _markers = new Dictionary<long, MarkerView>(256);
        private readonly List<long> _stale = new List<long>(64);
        private readonly List<MarchTokenView> _tokens = new List<MarchTokenView>();
        private readonly List<int> _pinnedTargets = new List<int>();

        private ComponentPool<MarkerView> _markerPool;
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

        public MapInputSurface Surface => _input;

        public void Bind(MapViewport viewport, IReadOnlyList<MapNode> nodes, float worldSize, int homeId)
        {
            _viewport = viewport;
            _nodes = nodes;
            _worldSize = worldSize;
            _homeId = homeId;
            _input.Bind(viewport);
            _markerPool = new ComponentPool<MarkerView>(_markerPrefab, _markerRoot, 80);
            _tokenPool = new ComponentPool<MarchTokenView>(_tokenPrefab, _tokenRoot, 3);
            _clusterer.SetPinned(homeId, true);
            _selection.gameObject.SetActive(false);
            UpdateViewSize();
        }

        public void NodesChanged()
        {
            _dataDirty = true;
            _clusterer.Invalidate();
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
            UiTween.Scale(_selection, _theme.ReducedMotion ? 1f : 1.5f, 1f, 0.25f);
        }

        public void SetMarches(IReadOnlyList<March> marches)
        {
            // pin new targets first, Unpin checks the current list
            var previous = _pinnedTargets.Count;
            for (var i = 0; i < marches.Count; i++)
            {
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
            for (var i = 0; i < marches.Count; i++) _tokens[i].Bind(marches[i]);

            _routes.SetRoutes(marches, _viewport.Zoom, _theme);
            _dataDirty = true;
        }

        public void Tick(IReadOnlyList<March> marches, double now)
        {
            UpdateViewSize();
            _reticle.alpha = GameInput.IsNavigating ? 1 : 0;

            var zoomChanged = _drawnZoom != _viewport.Zoom;
            if (_seenVersion != _viewport.Version || _dataDirty || _hasMissingMarkers)
            {
                using (RefreshMarker.Auto())
                {
                    MoveCamera();
                    RefreshMarkers(zoomChanged);
                }
                if (zoomChanged)
                {
                    _routes.SetRoutes(marches, _viewport.Zoom, _theme);
                    PlaceSelection();
                }
                _seenVersion = _viewport.Version;
                _drawnZoom = _viewport.Zoom;
                _dataDirty = false;
            }

            using (MarchesMarker.Auto())
            {
                for (var i = 0; i < _tokens.Count && i < marches.Count; i++)
                    ((RectTransform)_tokens[i].transform).anchoredPosition = ToContent(marches[i].PositionAt(now));
            }
        }

        public bool TryPick(Vector2 view, out MarkerInfo picked)
        {
            picked = default;
            var best = TapRadius;
            for (var i = 0; i < _visible.Count; i++)
            {
                var position = _viewport.WorldToView(_visible[i].Position);
                var distance = Vector2.Distance(view, position.ToVector2());
                if (distance >= best) continue;
                best = distance;
                picked = _visible[i];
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
            _clusterer.CollectVisible(_nodes, _viewport, MarkerMargin, _visible);
            _stamp++;
            _hasMissingMarkers = false;
            var created = 0;

            for (var i = 0; i < _visible.Count; i++)
            {
                var info = _visible[i];
                var isNew = !_markers.TryGetValue(info.Key, out var marker);
                if (isNew)
                {
                    if (_markerPool.IsEmpty && ++created > MaxCreatedPerFrame)
                    {
                        _hasMissingMarkers = true; // the rest appears in the next frames
                        continue;
                    }
                    marker = _markerPool.Get();
                    _markers.Add(info.Key, marker);
                    marker.Appear();
                }
                marker.LastSeen = _stamp;
                marker.Bind(_nodes[info.NodeId], info.Count, info.Key == _homeId);
                if (isNew || zoomChanged || _dataDirty)
                    ((RectTransform)marker.transform).anchoredPosition = ToContent(info.Position);
            }

            foreach (var pair in _markers)
            {
                if (pair.Value.LastSeen != _stamp) _stale.Add(pair.Key);
            }
            for (var i = 0; i < _stale.Count; i++)
            {
                _markerPool.Release(_markers[_stale[i]]);
                _markers.Remove(_stale[i]);
            }
            _stale.Clear();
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
