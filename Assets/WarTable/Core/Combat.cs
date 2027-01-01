using System;

namespace WarTable.Core
{
    public readonly struct BattleOutcome
    {
        public readonly bool AttackerWon;
        public readonly Army AttackerLosses;
        public readonly Army DefenderLosses;

        public BattleOutcome(bool attackerWon, Army attackerLosses, Army defenderLosses)
        {
            AttackerWon = attackerWon;
            AttackerLosses = attackerLosses;
            DefenderLosses = defenderLosses;
        }
    }

    public enum Forecast
    {
        None,
        Hopeless,
        Risky,
        Favourable,
        Overwhelming
    }

    public static class Combat
    {
        private const int MaxRounds = 12;
        private const double DamageScale = 0.45;
        private const double LuckSpread = 0.06;

        public static BattleOutcome Resolve(Army attacker, Army defender, int seed)
        {
            var random = new Random(seed);
            var attackerLuck = 1 + (random.NextDouble() * 2 - 1) * LuckSpread;
            var defenderLuck = 1 + (random.NextDouble() * 2 - 1) * LuckSpread;
            return Simulate(attacker, defender, attackerLuck, defenderLuck);
        }

        public static Forecast Predict(Army attacker, Army defender)
        {
            if (attacker.IsEmpty) return Forecast.None;
            if (defender.IsEmpty) return Forecast.Overwhelming;

            var expected = Simulate(attacker, defender, 1, 1);
            if (!expected.AttackerWon)
            {
                var lucky = Simulate(attacker, defender, 1 + LuckSpread, 1 - LuckSpread);
                return lucky.AttackerWon ? Forecast.Risky : Forecast.Hopeless;
            }

            var unlucky = Simulate(attacker, defender, 1 - LuckSpread, 1 + LuckSpread);
            if (!unlucky.AttackerWon) return Forecast.Risky;

            var lossShare = expected.AttackerLosses.Total / (double)attacker.Total;
            return lossShare < 0.25 ? Forecast.Overwhelming : Forecast.Favourable;
        }

        /// <summary>The chances of the defender.</summary>
        public static Forecast PredictDefence(Army attacker, Army defender)
        {
            switch (Predict(attacker, defender))
            {
                case Forecast.Hopeless: return Predict(defender, attacker) == Forecast.Overwhelming ? Forecast.Overwhelming : Forecast.Favourable;
                case Forecast.Risky: return Forecast.Risky;
                default: return Forecast.Hopeless;
            }
        }

        private static BattleOutcome Simulate(Army attacker, Army defender, double attackerLuck, double defenderLuck)
        {
            Span<double> a = stackalloc double[Troops.TypeCount];
            Span<double> d = stackalloc double[Troops.TypeCount];
            Load(attacker, a);
            Load(defender, d);

            for (var round = 0; round < MaxRounds && Count(a) >= 1 && Count(d) >= 1; round++)
            {
                // both sides hit at the same time
                var toDefender = Damage(a, d) * attackerLuck;
                var toAttacker = Damage(d, a) * defenderLuck;
                Apply(d, toDefender);
                Apply(a, toAttacker);
            }

            var won = Count(d) < 1 && Count(a) >= 1;
            var attackerLeft = Round(a);
            var defenderLeft = won ? default : Round(d);
            return new BattleOutcome(won, attacker - attackerLeft, defender - defenderLeft);
        }

        private static void Load(Army army, Span<double> into)
        {
            for (var i = 0; i < into.Length; i++) into[i] = army[(TroopType)i];
        }

        private static double Count(Span<double> units)
        {
            double sum = 0;
            for (var i = 0; i < units.Length; i++) sum += units[i];
            return sum;
        }

        private static double Damage(Span<double> from, Span<double> to)
        {
            var targets = Count(to);
            if (targets <= 0) return 0;

            double damage = 0;
            for (var i = 0; i < from.Length; i++)
            {
                double multiplier = 0;
                for (var j = 0; j < to.Length; j++)
                    multiplier += to[j] / targets * Troops.Matchup((TroopType)i, (TroopType)j);
                damage += from[i] * Troops.Stats((TroopType)i).Attack * multiplier;
            }
            return damage * DamageScale;
        }

        private static void Apply(Span<double> units, double damage)
        {
            double pool = 0;
            for (var i = 0; i < units.Length; i++) pool += units[i] * Troops.Stats((TroopType)i).Health;
            var survivors = pool <= damage ? 0 : 1 - damage / pool;
            for (var i = 0; i < units.Length; i++) units[i] *= survivors;
        }

        private static Army Round(Span<double> units) =>
            new Army((int)units[0], (int)units[1], (int)units[2], (int)units[3]);
    }
}
