using System;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class CombatTests
    {
        [Test]
        public void SameSeed_GivesSameOutcome()
        {
            var a = Combat.Resolve(new Army(100, 80, 40, 5), new Army(90, 70, 50, 0), 42);
            var b = Combat.Resolve(new Army(100, 80, 40, 5), new Army(90, 70, 50, 0), 42);

            Assert.That(a.AttackerWon, Is.EqualTo(b.AttackerWon));
            Assert.That(a.AttackerLosses, Is.EqualTo(b.AttackerLosses));
            Assert.That(a.DefenderLosses, Is.EqualTo(b.DefenderLosses));
        }

        [Test]
        public void Losses_NeverExceedTheArmy([Range(0, 40)] int seed)
        {
            var random = new Random(seed);
            var attacker = new Army(random.Next(300), random.Next(300), random.Next(300), random.Next(50));
            var defender = new Army(random.Next(300), random.Next(300), random.Next(300), random.Next(50));

            var outcome = Combat.Resolve(attacker, defender, seed);

            Assert.That(attacker.Covers(outcome.AttackerLosses), Is.True);
            Assert.That(defender.Covers(outcome.DefenderLosses), Is.True);
            Assert.That(outcome.AttackerLosses.IsValid && outcome.DefenderLosses.IsValid, Is.True);
        }

        [TestCase(TroopType.Infantry, TroopType.Cavalry)]
        [TestCase(TroopType.Cavalry, TroopType.Archer)]
        [TestCase(TroopType.Archer, TroopType.Infantry)]
        public void Triangle_HasAWinner(TroopType strong, TroopType weak)
        {
            Assert.That(Troops.Matchup(strong, weak), Is.GreaterThan(1));
            Assert.That(Troops.Matchup(weak, strong), Is.LessThan(1));
        }

        [Test]
        public void Forecast_GetsBetterWithMoreTroops()
        {
            var garrison = new Army(100, 80, 40, 0);
            var previous = Forecast.None;
            for (var size = 10; size <= 1000; size += 10)
            {
                var forecast = Combat.Predict(new Army(size, size, size, 0), garrison);
                Assert.That(forecast, Is.GreaterThanOrEqualTo(previous));
                previous = forecast;
            }
            Assert.That(previous, Is.EqualTo(Forecast.Overwhelming));
        }

        [Test]
        public void Forecast_IsHonest([Range(0, 60)] int seed)
        {
            var random = new Random(seed);
            var attacker = new Army(random.Next(1, 200), random.Next(200), random.Next(200), random.Next(20));
            var defender = new Army(random.Next(1, 200), random.Next(200), random.Next(200), 0);

            var forecast = Combat.Predict(attacker, defender);
            var won = Combat.Resolve(attacker, defender, seed * 31).AttackerWon;

            if (forecast >= Forecast.Favourable) Assert.That(won, Is.True);
            if (forecast == Forecast.Hopeless) Assert.That(won, Is.False);
        }

        [Test]
        public void Recommendation_WinsWithoutSendingEveryone()
        {
            var available = new Army(500, 400, 300, 40);
            var garrison = new Army(60, 40, 20, 0);
            var army = ArmyPlanner.Recommend(available, garrison);

            Assert.That(Combat.Predict(army, garrison), Is.GreaterThanOrEqualTo(Forecast.Favourable));
            Assert.That(army.Total, Is.LessThan(available.Total / 2));
            Assert.That(ArmyPlanner.Recommend(new Army(1, 0, 0, 0), garrison), Is.EqualTo(new Army(1, 0, 0, 0)));
        }

        [Test]
        public void Loot_IsLimitedByCarryCapacity()
        {
            var loot = new ResourceBundle(900, 900, 900, 300).LimitTo(1000);
            Assert.That(loot.Total, Is.LessThanOrEqualTo(1000).And.GreaterThan(990));
            Assert.That(new ResourceBundle(1, 2, 3, 4).LimitTo(0).Total, Is.Zero);
        }
    }
}
