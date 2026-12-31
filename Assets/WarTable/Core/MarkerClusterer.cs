using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public struct MarkerInfo
    {
        /// <summary>Stable between frames: a node keeps its id, a cluster keeps the key of its cell.</summary>
        public long Key;
        public Float2 Position;
        public int Count;
        /// <summary>The only node of a single marker, or the strongest one of a cluster.</summary>
        public int NodeId;

        public bool IsCluster => Count > 1;
    }

    /// <summary>
    /// Groups map nodes that would overlap on screen. Cells are anchored to the world and depend on a stepped
    /// zoom level, so panning never reshuffles clusters and zooming does it only at a few thresholds.
    /// All buffers are reused: after warm-up there are no allocations.
    /// </summary>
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

        /// <param name="cellViewSize">Cell size in canvas units, roughly the size of a marker.</param>
        public MarkerClusterer(float cellViewSize)
        {
            _cellViewSize = cellViewSize;
        }

        public int RebuildCount { get; private set; }

        public void Invalidate() => _dirty = true;

        /// <summary>Pinned nodes (home, march targets, selection) are always shown on their own.</summary>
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
                if (node.Level > nodes[cluster.NodeId].Level) cluster.NodeId = node.Id;
                _markers[index] = cluster;
            }
        }
    }
}
