using System.Collections.Generic;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class AllianceTests
    {
        private const long PlayerPower = 6320;

        private readonly AllianceRoster _roster = AllianceRoster.Generate(PlayerPower);

        [Test]
        public void Roster_IsTheSameForTheSameSeed()
        {
            var again = AllianceRoster.Generate(PlayerPower);
            Assert.That(again.Count, Is.EqualTo(AllianceRoster.DefaultCount));
            for (var i = 0; i < _roster.Count; i++) Assert.That(again[i], Is.EqualTo(_roster[i]));

            var other = AllianceRoster.Generate(PlayerPower, seed: AllianceRoster.DefaultSeed + 1);
            Assert.That(other[0].Power, Is.Not.EqualTo(_roster[0].Power));
        }

        [Test]
        public void Ranking_GoesFromTheStrongestToTheWeakest()
        {
            for (var i = 1; i < _roster.Count; i++)
                Assert.That(_roster[i].Power, Is.LessThanOrEqualTo(_roster[i - 1].Power));
            Assert.That(_roster[0].Role, Is.EqualTo(AllianceRole.Leader));
            Assert.That(_roster[_roster.Count - 1].Role, Is.EqualTo(AllianceRole.Member));
        }

        [Test]
        public void Members_HaveUniqueIdsAndNames()
        {
            var ids = new HashSet<int>();
            var names = new HashSet<string>();
            for (var i = 0; i < _roster.Count; i++)
            {
                Assert.That(ids.Add(_roster[i].Id), Is.True);
                Assert.That(names.Add(_roster[i].Name), Is.True, _roster[i].Name);
            }
        }

        [Test]
        public void Player_IsFoundByIndexAndById()
        {
            Assert.That(_roster[_roster.PlayerIndex].Id, Is.EqualTo(AllianceRoster.PlayerId));
            Assert.That(_roster[_roster.PlayerIndex].Power, Is.EqualTo(PlayerPower));
            Assert.That(_roster.ById(AllianceRoster.PlayerId), Is.EqualTo(_roster[_roster.PlayerIndex]));
            Assert.That(_roster.ById(_roster[77].Id), Is.EqualTo(_roster[77]));
        }
    }
}
