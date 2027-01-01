using System;

namespace WarTable.Core
{
    public enum AllianceRole
    {
        Member = 0,
        Officer = 1,
        Leader = 2
    }

    public readonly struct AllianceMember
    {
        public readonly int Id;
        /// <summary>Empty for the player.</summary>
        public readonly string Name;
        public readonly long Power;
        public readonly AllianceRole Role;

        public AllianceMember(int id, string name, long power, AllianceRole role)
        {
            Id = id;
            Name = name;
            Power = power;
            Role = role;
        }
    }

    /// <summary>Sorted by power, strongest first.</summary>
    public sealed class AllianceRoster
    {
        public const int PlayerId = 0;
        public const int DefaultCount = 10_000;
        public const int DefaultSeed = 11;

        private const int OfficerCount = 12;

        private static readonly string[] Starts =
        {
            "Ash", "Black", "Bright", "Cold", "Dawn", "Dusk", "Elder", "Ember", "Fell", "Frost", "Gold", "Grey",
            "Iron", "Moon", "Night", "Oak", "Raven", "Red", "Salt", "Silver", "Stone", "Storm", "Thorn", "Winter"
        };
        private static readonly string[] Ends =
        {
            "bane", "blade", "born", "brook", "crest", "fall", "fang", "field", "forge", "guard", "hand", "heart",
            "helm", "horn", "mane", "march", "shield", "song", "spear", "strider", "vale", "ward", "watch", "wolf"
        };

        private readonly AllianceMember[] _ranking;
        private readonly int[] _indexById;

        /// <param name="ranking">Already sorted.</param>
        public AllianceRoster(AllianceMember[] ranking)
        {
            _ranking = ranking;
            _indexById = new int[ranking.Length];
            for (var i = 0; i < ranking.Length; i++) _indexById[ranking[i].Id] = i;
        }

        public int Count => _ranking.Length;
        public int PlayerIndex => _indexById[PlayerId];
        public AllianceMember this[int index] => _ranking[index];

        public AllianceMember ById(int id) => _ranking[_indexById[id]];

        public static AllianceRoster Generate(long playerPower, int count = DefaultCount, int seed = DefaultSeed)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));

            var random = new Random(seed);
            var power = new long[count];
            power[PlayerId] = playerPower;
            for (var id = 1; id < count; id++)
            {
                // most accounts are small, a few are huge
                var luck = random.NextDouble();
                power[id] = 400 + (long)(luck * luck * luck * luck * 60_000) + random.Next(100);
            }

            var order = new int[count];
            for (var id = 0; id < count; id++) order[id] = id;
            // Array.Sort is not stable
            Array.Sort(order, (a, b) => power[a] != power[b] ? power[b].CompareTo(power[a]) : a.CompareTo(b));

            var ranking = new AllianceMember[count];
            for (var i = 0; i < count; i++)
            {
                var id = order[i];
                var role = i == 0 ? AllianceRole.Leader : i <= OfficerCount ? AllianceRole.Officer : AllianceRole.Member;
                ranking[i] = new AllianceMember(id, id == PlayerId ? string.Empty : NameOf(id), power[id], role);
            }
            return new AllianceRoster(ranking);
        }

        private static string NameOf(int id)
        {
            var pair = id % (Starts.Length * Ends.Length);
            var round = id / (Starts.Length * Ends.Length);
            var name = Starts[pair / Ends.Length] + Ends[pair % Ends.Length];
            return round == 0 ? name : name + round;
        }
    }
}
