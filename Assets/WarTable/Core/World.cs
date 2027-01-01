using System;

namespace WarTable.Core
{
    public enum NodeKind
    {
        Farm = 0,
        LumberMill = 1,
        Quarry = 2,
        GoldMine = 3,
        Camp = 4,
        Stronghold = 5,
        /// <summary>Where a player lives. Can be raided, but never changes its owner.</summary>
        Base = 6
    }

    public enum NodeOwner
    {
        Neutral = 0,
        Player = 1,
        Enemy = 2,
        Ally = 3
    }

    public sealed class MapNode
    {
        public readonly int Id;
        public readonly NodeKind Kind;
        public readonly NodeOwner Owner;
        public readonly Float2 Position;
        public readonly int Level;
        public readonly Army Garrison;
        public readonly ResourceBundle Loot;
        /// <summary>Null unless it is a base.</summary>
        public readonly Resident Resident;
        public readonly double ShieldedUntil;

        public MapNode(int id, NodeKind kind, NodeOwner owner, Float2 position, int level, Army garrison, ResourceBundle loot,
            Resident resident = null, double shieldedUntil = 0)
        {
            Id = id;
            Kind = kind;
            Owner = owner;
            Position = position;
            Level = level;
            Garrison = garrison;
            Loot = loot;
            Resident = resident;
            ShieldedUntil = shieldedUntil;
        }

        public bool IsFriendly => Owner == NodeOwner.Player || Owner == NodeOwner.Ally;
        public bool IsAllyBase => Kind == NodeKind.Base && Owner == NodeOwner.Ally;
        public bool IsRivalBase => Kind == NodeKind.Base && Owner == NodeOwner.Enemy;

        public bool IsShielded(double now) => now < ShieldedUntil;

        public bool WasAttackedSince(MapNode before) =>
            Owner != before.Owner || ShieldedUntil > before.ShieldedUntil || Garrison.Total < before.Garrison.Total;

        public MapNode With(NodeOwner owner, Army garrison, ResourceBundle loot) =>
            new MapNode(Id, Kind, owner, Position, Level, garrison, loot, Resident, ShieldedUntil);

        public MapNode Shield(double until) => new MapNode(Id, Kind, Owner, Position, Level, Garrison, Loot, Resident, until);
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

    public static class TerrainField
    {
        public const float SeaLevel = 0.36f;

        private const float Beach = 0.02f;

        public static bool IsLand(Float2 point, int seed) => Height(point.X, point.Y, seed) >= SeaLevel + Beach;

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
}
