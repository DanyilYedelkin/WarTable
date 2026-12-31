using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public enum NodeKind
    {
        Farm = 0,
        LumberMill = 1,
        Quarry = 2,
        GoldMine = 3,
        Camp = 4,
        Stronghold = 5
    }

    public enum NodeOwner
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2
    }

    /// <summary>Immutable: a change arrives from the server as a new instance, so readers can never see half an update.</summary>
    public sealed class MapNode
    {
        public readonly int Id;
        public readonly NodeKind Kind;
        public readonly NodeOwner Owner;
        public readonly Float2 Position;
        public readonly int Level;
        public readonly Army Garrison;
        public readonly ResourceBundle Loot;

        public MapNode(int id, NodeKind kind, NodeOwner owner, Float2 position, int level, Army garrison, ResourceBundle loot)
        {
            Id = id;
            Kind = kind;
            Owner = owner;
            Position = position;
            Level = level;
            Garrison = garrison;
            Loot = loot;
        }

        public MapNode With(NodeOwner owner, Army garrison, ResourceBundle loot) =>
            new MapNode(Id, Kind, owner, Position, Level, garrison, loot);
    }

    public sealed class WorldData
    {
        public readonly float Size;
        public readonly int HomeId;
        public readonly MapNode[] Nodes;

        public WorldData(float size, int homeId, MapNode[] nodes)
        {
            Size = size;
            HomeId = homeId;
            Nodes = nodes;
        }
    }

    /// <summary>Height field shared by the world generator (nodes avoid water) and the baked terrain texture.</summary>
    public static class TerrainField
    {
        public const float SeaLevel = 0.36f;

        public static float Height(float x, float y, int seed)
        {
            float sum = 0, amplitude = 0.5f, frequency = 0.035f, total = 0;
            for (var octave = 0; octave < 5; octave++)
            {
                sum += Noise(x * frequency, y * frequency, seed + octave * 101) * amplitude;
                total += amplitude;
                amplitude *= 0.5f;
                frequency *= 2.05f;
            }
            return sum / total;
        }

        private static float Noise(float x, float y, int seed)
        {
            var x0 = (int)Math.Floor(x);
            var y0 = (int)Math.Floor(y);
            var tx = Smooth(x - x0);
            var ty = Smooth(y - y0);
            var bottom = Lerp(Hash(x0, y0, seed), Hash(x0 + 1, y0, seed), tx);
            var top = Lerp(Hash(x0, y0 + 1, seed), Hash(x0 + 1, y0 + 1, seed), tx);
            return Lerp(bottom, top, ty);
        }

        private static float Smooth(float t) => t * t * t * (t * (t * 6 - 15) + 10);
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }
    }

    public static class WorldGenerator
    {
        public const float DefaultSize = 128f;
        public const int DefaultSeed = 7;

        private const float MinSpacing = 2.6f;

        public static WorldData Generate(int seed = DefaultSeed, int nodeCount = 520, float size = DefaultSize)
        {
            var random = new Random(seed);
            var home = new Float2(size / 2, size / 2);
            var nodes = new List<MapNode>(nodeCount)
            {
                new MapNode(0, NodeKind.Stronghold, NodeOwner.Player, home, 9, default, default)
            };

            // Bounded attempts: a crowded map ends up with fewer nodes instead of hanging.
            for (var attempt = 0; attempt < nodeCount * 30 && nodes.Count < nodeCount; attempt++)
            {
                var position = new Float2(
                    3 + (float)random.NextDouble() * (size - 6),
                    3 + (float)random.NextDouble() * (size - 6));
                if (TerrainField.Height(position.X, position.Y, seed) < TerrainField.SeaLevel + 0.02f) continue;
                if (!IsFree(nodes, position)) continue;
                nodes.Add(CreateNode(nodes.Count, position, Float2.Distance(position, home) / (size / 2), random));
            }

            return new WorldData(size, 0, nodes.ToArray());
        }

        private static bool IsFree(List<MapNode> nodes, Float2 position)
        {
            for (var i = 0; i < nodes.Count; i++)
            {
                if (Float2.Distance(nodes[i].Position, position) < MinSpacing) return false;
            }
            return true;
        }

        private static MapNode CreateNode(int id, Float2 position, float remoteness, Random random)
        {
            var roll = random.Next(100);
            var kind = roll < 22 ? NodeKind.Farm
                : roll < 42 ? NodeKind.LumberMill
                : roll < 60 ? NodeKind.Quarry
                : roll < 70 ? NodeKind.GoldMine
                : roll < 94 ? NodeKind.Camp
                : NodeKind.Stronghold;

            // Difficulty grows with distance from home.
            var level = Math.Max(1, Math.Min(10, 1 + (int)(remoteness * 8) + random.Next(-1, 2)));
            var strength = 14 * level * level + 30 * level;
            if (kind == NodeKind.Stronghold) strength *= 2;
            else if (kind != NodeKind.Camp) strength = strength * 2 / 3;

            var garrison = new Army(
                strength * random.Next(25, 45) / 100,
                strength * random.Next(20, 40) / 100,
                strength * random.Next(10, 30) / 100,
                kind == NodeKind.Stronghold ? strength / 10 : 0);

            var owner = kind == NodeKind.Stronghold || kind == NodeKind.Camp ? NodeOwner.Enemy : NodeOwner.Neutral;
            return new MapNode(id, kind, owner, position, level, garrison, CreateLoot(kind, level));
        }

        private static ResourceBundle CreateLoot(NodeKind kind, int level)
        {
            var amount = 900 * level;
            switch (kind)
            {
                case NodeKind.Farm: return new ResourceBundle(amount, 0, 0, 0);
                case NodeKind.LumberMill: return new ResourceBundle(0, amount, 0, 0);
                case NodeKind.Quarry: return new ResourceBundle(0, 0, amount, 0);
                case NodeKind.GoldMine: return new ResourceBundle(0, 0, 0, amount / 2);
                case NodeKind.Camp: return new ResourceBundle(amount / 3, amount / 3, amount / 4, amount / 10);
                default: return new ResourceBundle(amount, amount, amount, amount / 3);
            }
        }
    }
}
