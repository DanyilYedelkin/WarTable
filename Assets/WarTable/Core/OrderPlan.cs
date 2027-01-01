namespace WarTable.Core
{
    /// <summary>What happens if the recommended army goes to a place right now.</summary>
    public readonly struct OrderPlan
    {
        public readonly OrderError Error;
        public readonly Army Army;
        public readonly Forecast Forecast;
        public readonly double TravelSeconds;
        /// <summary>The base will be attacked before this army can reach it.</summary>
        public readonly bool IsLate;

        private OrderPlan(OrderError error, Army army = default, Forecast forecast = Forecast.None, double travelSeconds = 0, bool isLate = false)
        {
            Error = error;
            Army = army;
            Forecast = forecast;
            TravelSeconds = travelSeconds;
            IsLate = isLate;
        }

        public static OrderPlan Create(GameClient client, int targetId, double now)
        {
            var target = client.Nodes[targetId];
            var error = DispatchRules.ValidateTarget(target, now);
            if (error == OrderError.None && client.UsedSlots >= client.MarchSlots) error = OrderError.NoFreeSlot;
            if (error == OrderError.None && client.AvailableArmy.IsEmpty) error = OrderError.NotEnoughTroops;
            if (error != OrderError.None) return new OrderPlan(error);

            return target.IsAllyBase ? Reinforce(client, target, now) : Attack(client, target);
        }

        private static OrderPlan Attack(GameClient client, MapNode target)
        {
            var army = ArmyPlanner.Recommend(client.AvailableArmy, target.Garrison);
            return new OrderPlan(OrderError.None, army, Combat.Predict(army, target.Garrison), TimeToReach(client, target, army));
        }

        private static OrderPlan Reinforce(GameClient client, MapNode target, double now)
        {
            var attack = AttackRules.Find(client.Traffic, client.Nodes, target.Id);
            var defenders = target.Garrison + DispatchRules.CountGuards(client.Marches, target.Id);
            var army = ArmyPlanner.RecommendGuard(client.AvailableArmy, attack?.Army ?? default, defenders);
            var travelSeconds = TimeToReach(client, target, army);
            return attack == null
                ? new OrderPlan(OrderError.None, army, Forecast.None, travelSeconds)
                : new OrderPlan(OrderError.None, army, Combat.PredictDefence(attack.Army, army + defenders), travelSeconds,
                    now + travelSeconds > attack.EndAt);
        }

        private static double TimeToReach(GameClient client, MapNode target, Army army) =>
            March.TravelSeconds(client.Nodes[client.HomeId].Position, target.Position, army);
    }
}
