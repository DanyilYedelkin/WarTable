using System;

namespace WarTable.Core
{
    public enum ResourceType
    {
        Food = 0,
        Wood = 1,
        Stone = 2,
        Gold = 3
    }

    public readonly struct ResourceBundle : IEquatable<ResourceBundle>
    {
        public const int TypeCount = 4;

        public readonly int Food;
        public readonly int Wood;
        public readonly int Stone;
        public readonly int Gold;

        public ResourceBundle(int food, int wood, int stone, int gold)
        {
            Food = food;
            Wood = wood;
            Stone = stone;
            Gold = gold;
        }

        public int this[ResourceType type]
        {
            get
            {
                switch (type)
                {
                    case ResourceType.Food: return Food;
                    case ResourceType.Wood: return Wood;
                    case ResourceType.Stone: return Stone;
                    case ResourceType.Gold: return Gold;
                    default: throw new ArgumentOutOfRangeException(nameof(type));
                }
            }
        }

        public int Total => Food + Wood + Stone + Gold;

        public ResourceBundle LimitTo(int capacity)
        {
            if (Total <= capacity) return this;
            if (capacity <= 0) return default;
            return Share(capacity, Total);
        }

        public ResourceBundle Share(int part, int whole)
        {
            if (whole <= 0) return default;
            var k = part / (double)whole;
            return new ResourceBundle((int)(Food * k), (int)(Wood * k), (int)(Stone * k), (int)(Gold * k));
        }

        public static ResourceBundle operator +(ResourceBundle a, ResourceBundle b) =>
            new ResourceBundle(a.Food + b.Food, a.Wood + b.Wood, a.Stone + b.Stone, a.Gold + b.Gold);

        public static ResourceBundle operator -(ResourceBundle a, ResourceBundle b) =>
            new ResourceBundle(a.Food - b.Food, a.Wood - b.Wood, a.Stone - b.Stone, a.Gold - b.Gold);

        public bool Equals(ResourceBundle o) => Food == o.Food && Wood == o.Wood && Stone == o.Stone && Gold == o.Gold;
        public override bool Equals(object obj) => obj is ResourceBundle other && Equals(other);
        public override int GetHashCode() => (((Food * 397) ^ Wood) * 397 ^ Stone) * 397 ^ Gold;
        public override string ToString() => $"[{Food}/{Wood}/{Stone}/{Gold}]";
    }
}
