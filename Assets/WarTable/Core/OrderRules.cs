using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public static class DispatchRules
    {
        public static OrderError Validate(IReadOnlyList<MapNode> nodes, int nodeId, Army army, Army available, int usedSlots, int slots, double now)
        {
            if (nodeId < 0 || nodeId >= nodes.Count) return OrderError.InvalidTarget;
            var error = ValidateTarget(nodes[nodeId], now);
            return error != OrderError.None ? error : ValidateArmy(army, available, usedSlots, slots);
        }

        /// <summary>An army reinforces the base of an ally and attacks everything that is not friendly.</summary>
        public static OrderError ValidateTarget(MapNode node, double now) => node.IsAllyBase ? OrderError.None : ValidateAttack(node, now);

        public static OrderError ValidateAttack(MapNode node, double now)
        {
            if (node.IsFriendly) return OrderError.InvalidTarget;
            return node.IsShielded(now) ? OrderError.Shielded : OrderError.None;
        }

        public static OrderError ValidateRecall(IReadOnlyList<March> marches, long key)
        {
            var march = Find(marches, key);
            return march != null && march.CanBeRecalled ? OrderError.None : OrderError.CannotRecall;
        }

        public static March Find(IReadOnlyList<March> marches, long key)
        {
            for (var i = 0; i < marches.Count; i++)
            {
                if (marches[i].Key == key) return marches[i];
            }
            return null;
        }

        public static OrderError ValidateArmy(Army army, Army available, int usedSlots, int slots)
        {
            if (!army.IsValid || army.IsEmpty) return OrderError.EmptyArmy;
            if (!available.Covers(army)) return OrderError.NotEnoughTroops;
            return usedSlots >= slots ? OrderError.NoFreeSlot : OrderError.None;
        }

        /// <summary>The player's troops that guard this base.</summary>
        public static Army CountGuards(IReadOnlyList<March> marches, int nodeId)
        {
            Army guards = default;
            for (var i = 0; i < marches.Count; i++)
            {
                if (marches[i].IsGuarding(nodeId)) guards += marches[i].Army;
            }
            return guards;
        }

        /// <summary>A rally keeps a slot from the moment the player joins until their troops are home.</summary>
        public static int CountUsedSlots(IReadOnlyList<March> marches, IReadOnlyList<Rally> rallies)
        {
            var used = marches.Count;
            for (var i = 0; i < rallies.Count; i++)
            {
                if (rallies[i].IsActive && rallies[i].HasPlayer) used++;
            }
            return used;
        }
    }

    public static class RallyRules
    {
        public static readonly int[] GatherSeconds = { 30, 60, 120 };

        public static bool NeedsAllies(MapNode target, Army available) =>
            target.Owner == NodeOwner.Enemy &&
            (target.Kind == NodeKind.Stronghold || Combat.Predict(available, target.Garrison) < Forecast.Favourable);

        public static OrderError ValidateStart(IReadOnlyList<MapNode> nodes, int nodeId, int gatherSeconds, Army army, Army available,
            IReadOnlyList<Rally> rallies, int usedSlots, int slots, double now)
        {
            if (Array.IndexOf(GatherSeconds, gatherSeconds) < 0 || FindActive(rallies, nodeId) != null) return OrderError.InvalidTarget;
            var error = DispatchRules.Validate(nodes, nodeId, army, available, usedSlots, slots, now);
            return error == OrderError.None ? DispatchRules.ValidateAttack(nodes[nodeId], now) : error;
        }

        public static OrderError ValidateJoin(Rally rally, Army army, Army available, int usedSlots, int slots) =>
            rally == null || rally.PlayerAction != RallyAction.Join
                ? OrderError.TooLate
                : DispatchRules.ValidateArmy(army, available, usedSlots, slots);

        public static OrderError ValidateLeave(Rally rally) =>
            rally != null && (rally.PlayerAction == RallyAction.Leave || rally.PlayerAction == RallyAction.Cancel)
                ? OrderError.None
                : OrderError.TooLate;

        public static Rally Find(IReadOnlyList<Rally> rallies, long id)
        {
            for (var i = 0; i < rallies.Count; i++)
            {
                if (rallies[i].Id == id) return rallies[i];
            }
            return null;
        }

        public static Rally FindActive(IReadOnlyList<Rally> rallies, int targetId)
        {
            for (var i = 0; i < rallies.Count; i++)
            {
                if (rallies[i].TargetId == targetId && rallies[i].IsActive) return rallies[i];
            }
            return null;
        }

        public static Army ShareLosses(Army losses, Army own, Army total) => new Army(
            Share(losses.Infantry, own.Infantry, total.Infantry), Share(losses.Archers, own.Archers, total.Archers),
            Share(losses.Cavalry, own.Cavalry, total.Cavalry), Share(losses.Siege, own.Siege, total.Siege));

        // rounded up, but never above own: losses never exceed total
        private static int Share(int losses, int own, int total) =>
            total == 0 ? 0 : (int)(((long)losses * own + total - 1) / total);
    }
}
