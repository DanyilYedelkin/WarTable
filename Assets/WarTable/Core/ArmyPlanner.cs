namespace WarTable.Core
{
    public static class ArmyPlanner
    {
        private const int Steps = 20;

        /// <summary>The smallest proportional share of the army that is expected to win. Everything, if nothing smaller will do.</summary>
        public static Army Recommend(Army available, Army garrison)
        {
            for (var step = 1; step < Steps; step++)
            {
                var candidate = Share(available, step, Steps);
                if (!candidate.IsEmpty && Combat.Predict(candidate, garrison) >= Forecast.Favourable) return candidate;
            }
            return available;
        }

        public static Army Share(Army army, int part, int whole) => new Army(
            army.Infantry * part / whole, army.Archers * part / whole,
            army.Cavalry * part / whole, army.Siege * part / whole);
    }
}
