using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>Who holds the land. One cell per texel of the map texture, the bottom row is first.</summary>
    public sealed class TerritoryField
    {
        public const int NoSide = -1;

        private const float Radius = 3.6f;
        private const float BaseRadius = 5.4f;
        /// <summary>Owners first, rival clans after them.</summary>
        private const int OwnerCount = 4;
        private static readonly int SideCount = OwnerCount + Clans.All.Length - 1;

        private readonly float _cellSize;
        private readonly float[] _influence;
        private readonly float[] _best;

        public TerritoryField(int size, float worldSize)
        {
            Size = size;
            _cellSize = worldSize / size;
            _influence = new float[size * size];
            _best = new float[size * size];
            Strength = new float[size * size];
            Sides = new int[size * size];
        }

        public int Size { get; }
        /// <summary>From 0 to 1. Falls towards the edge and towards the land of somebody else.</summary>
        public float[] Strength { get; }
        /// <summary>The id of a node that belongs to the side, or NoSide.</summary>
        public int[] Sides { get; }

        public void Update(IReadOnlyList<MapNode> nodes)
        {
            Array.Clear(_best, 0, _best.Length);
            Array.Clear(Strength, 0, Strength.Length);
            for (var i = 0; i < Sides.Length; i++) Sides[i] = NoSide;
            for (var side = 0; side < SideCount; side++) AddSide(nodes, side);
            for (var i = 0; i < Strength.Length; i++) Strength[i] = Math.Min(1, Strength[i]);
        }

        private static int SideOf(MapNode node)
        {
            if (node.IsRivalBase) return OwnerCount + node.Resident.ClanId - 1;
            return node.IsFriendly || node.Kind == NodeKind.Stronghold ? (int)node.Owner : NoSide;
        }

        private void AddSide(IReadOnlyList<MapNode> nodes, int side)
        {
            Array.Clear(_influence, 0, _influence.Length);
            var representative = NoSide;
            for (var i = 0; i < nodes.Count; i++)
            {
                if (SideOf(nodes[i]) != side) continue;
                representative = nodes[i].Id;
                Spread(nodes[i]);
            }
            if (representative == NoSide) return;

            for (var i = 0; i < _influence.Length; i++)
            {
                if (_influence[i] <= 0) continue;
                if (_influence[i] > _best[i])
                {
                    Strength[i] = _influence[i] - _best[i];
                    _best[i] = _influence[i];
                    Sides[i] = representative;
                }
                else
                {
                    Strength[i] = Math.Min(Strength[i], _best[i] - _influence[i]);
                }
            }
        }

        private void Spread(MapNode node)
        {
            var radius = node.Kind == NodeKind.Base ? BaseRadius : Radius;
            var minX = Math.Max(0, (int)((node.Position.X - radius) / _cellSize));
            var maxX = Math.Min(Size - 1, (int)((node.Position.X + radius) / _cellSize));
            var minY = Math.Max(0, (int)((node.Position.Y - radius) / _cellSize));
            var maxY = Math.Min(Size - 1, (int)((node.Position.Y + radius) / _cellSize));
            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var dx = (x + 0.5f) * _cellSize - node.Position.X;
                var dy = (y + 0.5f) * _cellSize - node.Position.Y;
                var left = 1 - (dx * dx + dy * dy) / (radius * radius);
                if (left > 0) _influence[y * Size + x] += left * left;
            }
        }
    }
}
