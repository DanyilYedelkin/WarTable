using System;
using System.Collections.Generic;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public static class Loc
    {
        private static readonly string[] NodeKeys =
            { "node.farm", "node.lumbermill", "node.quarry", "node.goldmine", "node.camp", "node.stronghold", "node.base" };
        private static readonly string[] TroopKeys = { "troop.infantry", "troop.archer", "troop.cavalry", "troop.siege" };
        private static readonly string[] ForecastKeys =
            { "forecast.none", "forecast.hopeless", "forecast.risky", "forecast.favourable", "forecast.overwhelming" };
        private static readonly string[] ErrorKeys =
            { "", "error.empty", "error.troops", "error.slot", "error.target", "error.timeout",
                "error.late", "error.inprogress", "error.shielded", "error.recall" };
        private static readonly string[] RallyStateKeys =
        {
            "rally.pending", "rally.gathering", "rally.marching", "rally.won", "rally.lost", "rally.cancelled", "rally.taken"
        };
        private static readonly string[] RallyActionKeys = { "", "rally.join", "rally.leave", "rally.cancel" };
        private static readonly string[] RequestKeys =
            { "log.army", "rally.start", "rally.join", "rally.leave", "log.recall", "log.chat", "log.snapshot" };
        private static readonly string[] MessageKeys =
        {
            "", "log.answer", "log.battle", "log.returned", "log.arrived", "log.rally", "log.world", "log.chat", "log.snapshot"
        };
        private static readonly string[] NetworkStateKeys =
        {
            "log.sent", "log.retried", "log.lost", "log.executed", "log.repeated", "log.confirmed", "log.rejected", "log.noanswer", "log.received"
        };
        private static readonly string[] RoleKeys = { "alliance.member", "alliance.officer", "alliance.leader" };

        private static readonly Dictionary<string, string> Table = new Dictionary<string, string>();

        public static event Action Changed;

        public static void Load(LocTable table)
        {
            Table.Clear();
            foreach (var entry in table.Entries) Table[entry.Key] = entry.Text;
            Changed?.Invoke();
        }

        public static string Get(string key) => Table.TryGetValue(key, out var text) ? text : "#" + key;

        public static string Format(string key, object arg) => string.Format(Get(key), arg);
        public static string Format(string key, object arg0, object arg1) => string.Format(Get(key), arg0, arg1);

        public static string Node(NodeKind kind) => Get(NodeKeys[(int)kind]);
        public static string Troop(TroopType type) => Get(TroopKeys[(int)type]);
        public static string Forecast(Forecast forecast) => Get(ForecastKeys[(int)forecast]);
        public static string Plan(in OrderPlan plan)
        {
            if (plan.Error != OrderError.None) return Error(plan.Error);
            if (plan.IsLate) return Get("dispatch.late");
            return plan.Forecast == Core.Forecast.None ? Get("dispatch.guard") : Forecast(plan.Forecast);
        }
        public static string PlanWithTime(in OrderPlan plan)
        {
            if (plan.Error != OrderError.None) return Error(plan.Error);
            var time = new TextBuffer(16).AppendDuration(Math.Ceiling(plan.TravelSeconds));
            return Format("order.plan", new string(time.Chars, 0, time.Length), Plan(plan));
        }
        public static string Error(OrderError error) => Get(ErrorKeys[(int)error]);
        public static string RallyState(RallyState state) => Get(RallyStateKeys[(int)state]);
        public static string RallyAction(RallyAction action) => Get(RallyActionKeys[(int)action]);
        public static string NetworkSubject(in NetworkEvent entry) =>
            Get(entry.Request != null ? RequestKeys[(int)entry.Request.Value] : MessageKeys[(int)entry.Message]);
        public static string NetworkState(NetworkState state) => Get(NetworkStateKeys[(int)state]);
        public static string Role(AllianceRole role) => Get(RoleKeys[(int)role]);
        public static string NodeTitle(MapNode node) => Format("node.title", NodeName(node), node.Level);

        /// <summary>Bases are called after the player who lives there.</summary>
        public static string NodeName(MapNode node) =>
            node.IsAllyBase || node.IsRivalBase ? node.Resident.Name : Node(node.Kind);

        /// <summary>Who holds the place.</summary>
        public static string NodeSide(MapNode node, float distance)
        {
            if (node.Owner == NodeOwner.Player) return Get("owner.player");
            if (node.Kind == NodeKind.Base) return Format("owner.clan", node.Resident.Clan.Name, node.Resident.Power.ToString("N0"));
            if (node.Owner == NodeOwner.Ally) return Get("owner.ally");
            return Format(node.Owner == NodeOwner.Enemy ? "owner.enemy" : "owner.neutral", distance.ToString("0"));
        }
    }
}
