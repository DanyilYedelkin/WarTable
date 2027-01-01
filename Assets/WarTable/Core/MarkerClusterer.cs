using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public struct MarkerInfo
    {
        /// <summary>Stable between frames.</summary>
        public long Key;
        public Float2 Position;
        public int Count;
        /// <summary>For a cluster, its most important node: a base if there is one, then the highest level.</summary>
        public int NodeId;

        public bool IsCluster => Count > 1;
    }

    /// <summary>Cells are aligned to the world and the zoom is stepped, so panning never changes the clusters.</summary>
    public sealed class MarkerClusterer
    {
        private const long ClusterFlag = 1L << 62;
        private const float LevelStep = 1.35f;

        private readonly float _cellViewSize;
        private readonly Dictionary<long, int> _cells = new Dictionary<long, int>(256);
        private readonly List<MarkerInfo> _markers = new List<MarkerInfo>(512);
        private readonly HashSet<int> _pinned = new HashSet<int>();
        private int _level = int.MinValue;
        private bool _dirty = true;

        public MarkerClusterer(float cellViewSize)
        {
            _cellViewSize = cellViewSize;
        }

        public int RebuildCount { get; private set; }

        public void Invalidate() => _dirty = true;

        /// <summary>Pinned nodes are never clustered.</summary>
        public void SetPinned(int nodeId, bool pinned)
        {
            if (pinned ? _pinned.Add(nodeId) : _pinned.Remove(nodeId)) _dirty = true;
        }

        public void CollectVisible(IReadOnlyList<MapNode> nodes, MapViewport viewport, float margin, List<MarkerInfo> result)
        {
            var level = (int)Math.Floor(Math.Log(viewport.Zoom) / Math.Log(LevelStep));
            if (_dirty || level != _level) Rebuild(nodes, level);

            result.Clear();
            var halfX = viewport.ViewSize.X / 2 + margin;
            var halfY = viewport.ViewSize.Y / 2 + margin;
            for (var i = 0; i < _markers.Count; i++)
            {
                var view = viewport.WorldToView(_markers[i].Position);
                if (Math.Abs(view.X) <= halfX && Math.Abs(view.Y) <= halfY) result.Add(_markers[i]);
            }
        }

        private static bool IsMoreImportant(MapNode node, MapNode than)
        {
            var isBase = node.Kind == NodeKind.Base;
            return isBase == (than.Kind == NodeKind.Base) ? node.Level > than.Level : isBase;
        }

        private void Rebuild(IReadOnlyList<MapNode> nodes, int level)
        {
            _level = level;
            _dirty = false;
            RebuildCount++;
            _cells.Clear();
            _markers.Clear();

            var cellSize = _cellViewSize / (float)Math.Pow(LevelStep, level);
            for (var i = 0; i < nodes.Count; i++)
            {
                var node = nodes[i];
                var single = new MarkerInfo { Key = node.Id, Position = node.Position, Count = 1, NodeId = node.Id };
                if (_pinned.Contains(node.Id))
                {
                    _markers.Add(single);
                    continue;
                }

                var cellX = (int)Math.Floor(node.Position.X / cellSize);
                var cellY = (int)Math.Floor(node.Position.Y / cellSize);
                var cellKey = ((long)(uint)cellX << 32 | (uint)cellY) & ~ClusterFlag;
                if (!_cells.TryGetValue(cellKey, out var index))
                {
                    _cells.Add(cellKey, _markers.Count);
                    _markers.Add(single);
                    continue;
                }

                var cluster = _markers[index];
                var count = cluster.Count + 1;
                cluster.Position = Float2.Lerp(cluster.Position, node.Position, 1f / count); // running average
                cluster.Count = count;
                cluster.Key = ClusterFlag | cellKey;
                if (IsMoreImportant(node, nodes[cluster.NodeId])) cluster.NodeId = node.Id;
                _markers[index] = cluster;
            }
        }
    }
}
