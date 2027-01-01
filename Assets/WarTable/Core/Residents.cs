using System;

namespace WarTable.Core
{
    public sealed class Clan
    {
        public readonly string Tag;
        public readonly string Name;

        public Clan(string tag, string name)
        {
            Tag = tag;
            Name = name;
        }
    }

    public static class Clans
    {
        public const int Own = 0;

        /// <summary>The player's clan is first, the rest are rivals.</summary>
        public static readonly Clan[] All =
        {
            new Clan("DWN", "Dawnguard"), new Clan("IRN", "Iron Tide"), new Clan("ASH", "Ashen Pact"), new Clan("VYR", "Vyrn Horde")
        };
    }

    /// <summary>The player who lives in a base.</summary>
    public sealed class Resident
    {
        /// <summary>The id in the roster. Negative for rivals, they are not in it.</summary>
        public readonly int PlayerId;
        public readonly string Name;
        public readonly long Power;
        public readonly int ClanId;

        public Resident(int playerId, string name, long power, int clanId)
        {
            PlayerId = playerId;
            Name = name;
            Power = power;
            ClanId = clanId;
        }

        public Clan Clan => Clans.All[ClanId];
    }

    public static class BaseRules
    {
        /// <summary>A looted base can't be raided again until this time is over. Every base recovers from a battle in the same time.</summary>
        public const double RecoverySeconds = 180;

        private const int UnprotectedPercent = 60;
        private const double WeakestPower = 400;

        public static int LevelOf(long power) =>
            Math.Clamp((int)Math.Round(3 + 2.2 * Math.Log(Math.Max(power, WeakestPower) / WeakestPower)), 1, 15);

        /// <summary>What the winner finds. Bases keep a part of their stock in a vault.</summary>
        public static ResourceBundle Available(MapNode node) =>
            node.Kind == NodeKind.Base ? node.Loot.Share(UnprotectedPercent, 100) : node.Loot;

        public static ResourceBundle ExpectedLoot(MapNode node, Army army) => Available(node).LimitTo(army.CarryCapacity);
    }
}
