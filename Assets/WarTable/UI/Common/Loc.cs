using System;
using System.Collections.Generic;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public static class Loc
    {
        private static readonly string[] NodeKeys =
            { "node.farm", "node.lumbermill", "node.quarry", "node.goldmine", "node.camp", "node.stronghold" };
        private static readonly string[] TroopKeys = { "troop.infantry", "troop.archer", "troop.cavalry", "troop.siege" };
        private static readonly string[] ForecastKeys =
            { "forecast.none", "forecast.hopeless", "forecast.risky", "forecast.favourable", "forecast.overwhelming" };
        private static readonly string[] ErrorKeys =
            { "", "error.empty", "error.troops", "error.slot", "error.target", "error.timeout",
                "error.late", "error.inprogress" };
        private static readonly string[] RallyStateKeys =
        {
            "rally.pending", "rally.gathering", "rally.marching", "rally.won", "rally.lost", "rally.cancelled", "rally.taken"
        };
        private static readonly string[] RallyActionKeys = { "", "rally.join", "rally.leave", "rally.cancel" };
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
        public static string Error(OrderError error) => Get(ErrorKeys[(int)error]);
        public static string RallyState(RallyState state) => Get(RallyStateKeys[(int)state]);
        public static string RallyAction(RallyAction action) => Get(RallyActionKeys[(int)action]);
        public static string Role(AllianceRole role) => Get(RoleKeys[(int)role]);
        public static string NodeTitle(MapNode node) => Format("node.title", Node(node.Kind), node.Level);
    }
}
