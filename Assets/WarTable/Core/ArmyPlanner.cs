using System;

namespace WarTable.Core
{
    public static class ArmyPlanner
    {
        private const int Steps = 20;

        /// <summary>The smallest army that is likely to win.</summary>
        public static Army Recommend(Army available, Army garrison, Army allies = default) =>
            FindSmallest(available, army => Combat.Predict(army + allies, garrison));

        /// <param name="attacker">Empty if nobody is attacking yet, then a third of the troops goes.</param>
        public static Army RecommendGuard(Army available, Army attacker, Army defenders) => attacker.IsEmpty
            ? Share(available, 1, 3)
            : FindSmallest(available, army => Combat.PredictDefence(attacker, army + defenders));

        private static Army FindSmallest(Army available, Func<Army, Forecast> predict)
        {
            for (var step = 1; step < Steps; step++)
            {
                var candidate = Share(available, step, Steps);
                if (!candidate.IsEmpty && predict(candidate) >= Forecast.Favourable) return candidate;
            }
            return available;
        }

        public static Army Share(Army army, int part, int whole) => new Army(
            army.Infantry * part / whole, army.Archers * part / whole,
            army.Cavalry * part / whole, army.Siege * part / whole);
    }
}
