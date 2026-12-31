using System;

namespace WarTable.Core
{
    public enum TroopType
    {
        Infantry = 0,
        Archer = 1,
        Cavalry = 2,
        Siege = 3
    }

    public readonly struct TroopStats
    {
        public readonly double Attack;
        public readonly double Health;
        public readonly float Speed;
        public readonly int Carry;
        public readonly int Power;

        public TroopStats(double attack, double health, float speed, int carry, int power)
        {
            Attack = attack;
            Health = health;
            Speed = speed;
            Carry = carry;
            Power = power;
        }
    }

    public static class Troops
    {
        public const int TypeCount = 4;

        private static readonly TroopStats[] Table =
        {
            new TroopStats(attack: 10, health: 30, speed: 1.6f, carry: 12, power: 4),
            new TroopStats(attack: 14, health: 18, speed: 1.8f, carry: 10, power: 4),
            new TroopStats(attack: 16, health: 26, speed: 3.0f, carry: 16, power: 6),
            new TroopStats(attack: 24, health: 16, speed: 1.1f, carry: 40, power: 8)
        };

        public static TroopStats Stats(TroopType type) => Table[(int)type];

        /// <summary>Infantry beats cavalry, cavalry beats archers, archers beat infantry. Siege is weak to cavalry.</summary>
        public static double Matchup(TroopType attacker, TroopType defender)
        {
            switch (attacker)
            {
                case TroopType.Infantry when defender == TroopType.Cavalry:
                case TroopType.Cavalry when defender == TroopType.Archer:
                case TroopType.Cavalry when defender == TroopType.Siege:
                case TroopType.Archer when defender == TroopType.Infantry:
                    return 1.35;
                case TroopType.Infantry when defender == TroopType.Archer:
                case TroopType.Cavalry when defender == TroopType.Infantry:
                case TroopType.Archer when defender == TroopType.Cavalry:
                    return 0.75;
                default:
                    return 1.0;
            }
        }
    }

    /// <summary>Troop counts by type. A value type on purpose: the dispatch screen recalculates it on every slider tick.</summary>
    public readonly struct Army : IEquatable<Army>
    {
        public readonly int Infantry;
        public readonly int Archers;
        public readonly int Cavalry;
        public readonly int Siege;

        public Army(int infantry, int archers, int cavalry, int siege)
        {
            Infantry = infantry;
            Archers = archers;
            Cavalry = cavalry;
            Siege = siege;
        }

        public int this[TroopType type]
        {
            get
            {
                switch (type)
                {
                    case TroopType.Infantry: return Infantry;
                    case TroopType.Archer: return Archers;
                    case TroopType.Cavalry: return Cavalry;
                    case TroopType.Siege: return Siege;
                    default: throw new ArgumentOutOfRangeException(nameof(type));
                }
            }
        }

        public int Total => Infantry + Archers + Cavalry + Siege;
        public bool IsEmpty => Total <= 0;
        public bool IsValid => Infantry >= 0 && Archers >= 0 && Cavalry >= 0 && Siege >= 0;

        public int Power
        {
            get
            {
                var sum = 0;
                for (var i = 0; i < Troops.TypeCount; i++)
                    sum += this[(TroopType)i] * Troops.Stats((TroopType)i).Power;
                return sum;
            }
        }

        public int CarryCapacity
        {
            get
            {
                var sum = 0;
                for (var i = 0; i < Troops.TypeCount; i++)
                    sum += this[(TroopType)i] * Troops.Stats((TroopType)i).Carry;
                return sum;
            }
        }

        /// <summary>Tiles per second. A march moves at the pace of its slowest unit.</summary>
        public float Speed
        {
            get
            {
                var slowest = float.MaxValue;
                for (var i = 0; i < Troops.TypeCount; i++)
                {
                    if (this[(TroopType)i] > 0)
                        slowest = Math.Min(slowest, Troops.Stats((TroopType)i).Speed);
                }
                return slowest < float.MaxValue ? slowest : 0f;
            }
        }

        public Army With(TroopType type, int count) => new Army(
            type == TroopType.Infantry ? count : Infantry,
            type == TroopType.Archer ? count : Archers,
            type == TroopType.Cavalry ? count : Cavalry,
            type == TroopType.Siege ? count : Siege);

        public bool Covers(Army other) =>
            Infantry >= other.Infantry && Archers >= other.Archers &&
            Cavalry >= other.Cavalry && Siege >= other.Siege;

        public static Army Min(Army a, Army b) => new Army(
            Math.Min(a.Infantry, b.Infantry), Math.Min(a.Archers, b.Archers),
            Math.Min(a.Cavalry, b.Cavalry), Math.Min(a.Siege, b.Siege));

        public static Army operator +(Army a, Army b) =>
            new Army(a.Infantry + b.Infantry, a.Archers + b.Archers, a.Cavalry + b.Cavalry, a.Siege + b.Siege);

        public static Army operator -(Army a, Army b) =>
            new Army(a.Infantry - b.Infantry, a.Archers - b.Archers, a.Cavalry - b.Cavalry, a.Siege - b.Siege);

        public bool Equals(Army o) =>
            Infantry == o.Infantry && Archers == o.Archers && Cavalry == o.Cavalry && Siege == o.Siege;

        public override bool Equals(object obj) => obj is Army other && Equals(other);
        public override int GetHashCode() => (((Infantry * 397) ^ Archers) * 397 ^ Cavalry) * 397 ^ Siege;
        public override string ToString() => $"[{Infantry}/{Archers}/{Cavalry}/{Siege}]";
    }
}
