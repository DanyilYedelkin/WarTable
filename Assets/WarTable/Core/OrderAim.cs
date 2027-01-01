using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>Finds the target of an order that the player draws on the map.</summary>
    public sealed class OrderAim
    {
        private const float SnapRadius = 96;
        private const float ReleaseRadius = 128; // larger, so that the arrow doesn't jump between neighbours

        public const int NoTarget = -1;

        public int TargetId { get; private set; } = NoTarget;

        public void Reset() => TargetId = NoTarget;

        /// <param name="tip">In view units.</param>
        /// <returns>True if the target has changed.</returns>
        public bool Move(Float2 tip, IReadOnlyList<MarkerInfo> markers, IReadOnlyList<MapNode> nodes, MapViewport viewport)
        {
            var target = FindNearest(tip, markers, nodes, viewport);
            if (target == TargetId) return false;
            if (target == NoTarget && TargetId != NoTarget && Distance(tip, nodes[TargetId], viewport) < ReleaseRadius) return false;
            TargetId = target;
            return true;
        }

        private static int FindNearest(Float2 tip, IReadOnlyList<MarkerInfo> markers, IReadOnlyList<MapNode> nodes, MapViewport viewport)
        {
            var nearest = NoTarget;
            var best = SnapRadius;
            for (var i = 0; i < markers.Count; i++)
            {
                if (markers[i].IsCluster) continue;
                var node = nodes[markers[i].NodeId];
                if (node.IsFriendly && !node.IsAllyBase) continue;
                var distance = Distance(tip, node, viewport);
                if (distance >= best) continue;
                best = distance;
                nearest = node.Id;
            }
            return nearest;
        }

        private static float Distance(Float2 tip, MapNode node, MapViewport viewport) => Float2.Distance(tip, viewport.WorldToView(node.Position));
    }
}
