using System;
using System.Linq;
using WarTable.Core;
using WarTable.UI;

namespace WarTable.EditorTools
{
    public sealed class PreviewState
    {
        private const string LongName = "Wolfgang Stormbringer";
        private const long LongPower = 1_987_654_321;

        public static readonly PreviewState[] All =
        {
            new PreviewState("Empty", setup =>
            {
                setup.Resources = default;
                setup.Activity = null;
            }),
            new PreviewState("Normal", hasBattle: true),
            new PreviewState("Long names, large numbers", UseLongNames, hasBattle: true),
            new PreviewState("Offline", hasBattle: true, isOffline: true)
        };

        public readonly string Name;
        /// <summary>The player has fought, and another army is on its way.</summary>
        public readonly bool HasBattle;
        public readonly bool IsOffline;
        private readonly Action<GameSetup> _change;

        private PreviewState(string name, Action<GameSetup> change = null, bool hasBattle = false, bool isOffline = false)
        {
            Name = name;
            HasBattle = hasBattle;
            IsOffline = isOffline;
            _change = change;
        }

        public GameSetup CreateSetup()
        {
            var setup = GameSetup.Create(WorldGenerator.DefaultNodeCount);
            _change?.Invoke(setup);
            return setup;
        }

        private static void UseLongNames(GameSetup setup)
        {
            setup.Army = new Army(99_999, 99_999, 99_999, 99_999);
            setup.Resources = new ResourceBundle(999_949_999, 999_949_999, 999_949_999, 999_949_999);

            var members = new AllianceMember[setup.Roster.Count];
            for (var i = 0; i < members.Length; i++)
            {
                var member = setup.Roster[i];
                var name = member.Id == AllianceRoster.PlayerId ? member.Name : LongName;
                members[i] = new AllianceMember(member.Id, name, LongPower - i, member.Role);
            }
            setup.Roster = new AllianceRoster(members);

            var world = setup.World;
            setup.World = new WorldData(world.Size, world.HomeId, world.Nodes.Select(Rename).ToArray());
        }

        private static MapNode Rename(MapNode node)
        {
            if (!node.IsAllyBase && !node.IsRivalBase) return node;
            var resident = new Resident(node.Resident.PlayerId, LongName, LongPower, node.Resident.ClanId);
            return new MapNode(node.Id, node.Kind, node.Owner, node.Position, node.Level, node.Garrison, node.Loot, resident);
        }
    }
}
