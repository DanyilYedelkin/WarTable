using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class PlayersTests : ClientServerTest
    {
        private const double AttackInterval = 20;
        private static readonly Army Part = new Army(150, 120, 90, 10);

        private readonly List<OrderError> _errors = new List<OrderError>();
        private MapNode _ally;
        private MapNode _rival;

        [SetUp]
        public void PickBases()
        {
            _errors.Clear();
            _client.OrderFailed += _errors.Add;
            _ally = Nearest(node => node.IsAllyBase);
            _rival = Nearest(node => node.IsRivalBase && Combat.Predict(Part, node.Garrison) == Forecast.Overwhelming);
        }

        [Test]
        public void Bases_BelongToPeopleFromTheRosterAndToRivals()
        {
            var again = WorldGenerator.Generate(roster: Roster);
            var bases = _world.Nodes.Where(node => node.Kind == NodeKind.Base).ToArray();
            Assert.That(bases.Count(node => node.IsAllyBase), Is.GreaterThan(25));
            Assert.That(bases.Count(node => node.IsRivalBase), Is.GreaterThan(25));
            Assert.That(bases.Select(node => node.Resident.PlayerId), Is.Unique);
            Assert.That(bases.Select(node => node.Resident.Name), Is.Unique);
            foreach (var node in bases)
            {
                Assert.That(again.Nodes[node.Id].Resident.Name, Is.EqualTo(node.Resident.Name));
                Assert.That(again.Nodes[node.Id].Position, Is.EqualTo(node.Position));
                if (!node.IsAllyBase) continue;
                Assert.That(Roster.ById(node.Resident.PlayerId).Name, Is.EqualTo(node.Resident.Name));
                Assert.That(Roster.ById(node.Resident.PlayerId).Power, Is.EqualTo(node.Resident.Power));
            }
        }

        [Test]
        public void Reinforcement_StaysUntilItIsRecalled()
        {
            Assert.That(_client.Dispatch(_ally.Id, Part), Is.EqualTo(OrderError.None));
            Advance(100);
            var march = _client.Marches.Single();
            Assert.That(march.Phase, Is.EqualTo(MarchPhase.Stationed));
            Assert.That(march.Army, Is.EqualTo(Part));
            Assert.That(_client.UsedSlots, Is.EqualTo(1));
            Assert.That(_client.Reports, Is.Empty);

            Assert.That(_client.Recall(march.Key), Is.EqualTo(OrderError.None));
            Assert.That(_client.IsRecalling(march.Key), Is.True);
            Assert.That(_client.Recall(march.Key), Is.EqualTo(OrderError.InProgress));
            Advance(100);
            Assert.That(_client.Marches, Is.Empty);
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));
            Assert.That(_client.Recall(march.Key), Is.EqualTo(OrderError.CannotRecall));
        }

        [Test]
        public void RecallOnTheWay_TurnsTheArmyAround()
        {
            _client.Dispatch(_rival.Id, Part);
            Advance(3);
            var march = _client.Marches.Single();
            _client.Recall(march.Key);
            Advance(0.3);
            var back = _client.Marches.Single();
            Assert.That(back.TurnBack, Is.EqualTo(TurnBackReason.Recalled));
            Assert.That(Float2.Distance(back.PositionAt(_now), march.PositionAt(_now)), Is.LessThan(1));
            Advance(4);
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));
            Assert.That(_client.Nodes[_rival.Id], Is.SameAs(_rival));
        }

        [Test]
        public void Raid_TakesLootButNotTheBase()
        {
            _client.Dispatch(_rival.Id, Part);
            WaitForReports(1);
            var report = _client.Reports.Single();
            var node = _client.Nodes[_rival.Id];
            Assert.That(report.Victory, Is.True);
            Assert.That(report.Loot.Total, Is.InRange(1, (Part - report.OwnLosses).CarryCapacity));
            Assert.That(node.Owner, Is.EqualTo(NodeOwner.Enemy));
            Assert.That(node.Loot, Is.EqualTo(_rival.Loot - report.Loot));
            Assert.That(node.IsShielded(_now), Is.True);
            Assert.That(_client.Dispatch(_rival.Id, Part), Is.EqualTo(OrderError.Shielded));

            Advance(BaseRules.RecoverySeconds + 1);
            Assert.That(_client.Nodes[_rival.Id], Is.SameAs(_rival), "the base has recovered");
            Assert.That(_client.Resources, Is.EqualTo(report.Loot));
            Assert.That(_client.Dispatch(_rival.Id, new Army(1, 0, 0, 0)), Is.EqualTo(OrderError.None));
        }

        [Test]
        public void Raid_LeavesTheVaultAlone()
        {
            var everything = BaseRules.ExpectedLoot(_rival, new Army(0, 0, 0, 100_000));
            Assert.That(everything.Total, Is.LessThan(_rival.Loot.Total));
            Assert.That(BaseRules.ExpectedLoot(_rival, new Army(10, 0, 0, 0)).Total, Is.LessThanOrEqualTo(120));
        }

        [Test]
        public void RaidOnAShieldedBase_ComesHomeAndSaysWhy()
        {
            _client.Dispatch(_rival.Id, Part);
            Advance(1);
            _client.Dispatch(_rival.Id, new Army(100, 0, 0, 1));
            WaitForReports(1);
            Advance(1.5);
            Assert.That(_client.Marches.Count(march => march.TurnBack == TurnBackReason.Shielded), Is.EqualTo(1));
            Assert.That(_client.AvailableArmy + TroopsAway(), Is.EqualTo(StartArmy - _client.Reports[0].OwnLosses));
            Advance(100);
            Assert.That(_client.Reports, Has.Count.EqualTo(1));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - _client.Reports[0].OwnLosses));
        }

        [Test]
        public void TargetTakenMeanwhile_TurnsTheArmyAround()
        {
            var camp = Nearest(node => node.Kind == NodeKind.Camp);
            _client.Dispatch(camp.Id, new Army(200, 150, 100, 0));
            Advance(0.5);
            _client.Dispatch(camp.Id, new Army(10, 10, 0, 1));
            WaitForReports(1);
            TurnBackReason? reason = null;
            _client.PlayerChanged += () =>
            {
                foreach (var march in _client.Marches)
                {
                    if (march.TurnBack != TurnBackReason.None) reason = march.TurnBack;
                }
            };
            Advance(60);
            Assert.That(reason, Is.EqualTo(TurnBackReason.AlreadyTaken));
            Assert.That(_client.Reports, Has.Count.EqualTo(1));
        }

        [Test]
        public void AttackOnAnAlly_IsLostWithoutHelpAndEndsWithAShield()
        {
            var attack = WaitForAttack();
            Assert.That(attack.EndAt - _now, Is.GreaterThan(35), "there is time to react");
            var before = _client.Chat.Count;
            Advance(attack.EndAt - _now + 3);
            Assert.That(_client.Nodes[attack.TargetId].IsShielded(_now), Is.True);
            Assert.That(_client.Nodes[attack.TargetId].Owner, Is.EqualTo(NodeOwner.Ally));
            Assert.That(_client.Reports, Is.Empty);
            Assert.That(_client.Chat.Count, Is.GreaterThan(before));
        }

        [Test]
        public void AttackOnAnAlly_IsRepelledWithHelp()
        {
            var attack = WaitForAttack();
            _client.Dispatch(attack.TargetId, new Army(400, 300, 250, 0));
            Advance(attack.EndAt - _now + 3);
            var report = _client.Reports.Single();
            Assert.That(report.Kind, Is.EqualTo(BattleKind.Defence));
            Assert.That(report.Victory, Is.True);
            Assert.That(report.IsShared, Is.True);
            Assert.That(report.Theirs, Is.EqualTo(attack.Army));
            Assert.That(_client.Nodes[attack.TargetId].IsShielded(_now), Is.False);
            var march = _client.Marches.Single();
            Assert.That(march.Phase, Is.EqualTo(MarchPhase.Stationed));
            Assert.That(march.Army, Is.EqualTo(new Army(400, 300, 250, 0) - report.OwnLosses));
            Assert.That(_client.Chat.Last().Message.AuthorId, Is.EqualTo(_world.Nodes[attack.TargetId].Resident.PlayerId));
        }

        [Test]
        public void Traffic_IsModerateAndComesBack()
        {
            Start(GoodNetwork(), seed: 1, new WorldActivity { Gatherers = 4 });
            for (var i = 0; i < 60; i++)
            {
                Advance(2);
                Assert.That(_client.Traffic.Count, Is.LessThanOrEqualTo(4));
                Assert.That(_client.Traffic.All(march => march.EndAt > _now - 1), Is.True);
            }
            Assert.That(_client.Traffic.Select(march => march.Owner).Distinct().Count(), Is.EqualTo(2));
            Assert.That(_client.Nodes, Is.EqualTo(_world.Nodes), "gathering doesn't change the map");
        }

        [TestCase(0.12, TestName = "Reinforcement_DisconnectRightAfterTheOrder")]
        [TestCase(5, TestName = "Reinforcement_DisconnectOnTheWay")]
        [TestCase(40, TestName = "Reinforcement_DisconnectWhileStationed")]
        public void Disconnect_KeepsTheReinforcement(double disconnectAt)
        {
            _client.Dispatch(_ally.Id, Part);
            Advance(disconnectAt);
            _network.Offline = true;
            Advance(5);
            var march = _client.Marches.Single();
            var canRecall = _client.Recall(march.Key) == OrderError.None;
            Assert.That(canRecall, Is.EqualTo(disconnectAt > 1), "an unconfirmed march can't be recalled");
            Advance(30);
            _network.Offline = false;
            Advance(120);

            Assert.That(_errors, Is.Empty);
            Assert.That(_server.AcceptedDispatches, Is.EqualTo(1));
            Assert.That(_client.AvailableArmy + TroopsAway(), Is.EqualTo(StartArmy));
            Assert.That(_client.Marches.Count, Is.EqualTo(canRecall ? 0 : 1));
        }

        [Test]
        public void LossyNetwork_NeverLosesTroopsOrResources([Range(1, 40)] int seed)
        {
            Start(new NetworkConditions { Latency = 0.15, Jitter = 0.1, LossRate = 0.6 }, seed,
                new WorldActivity { RallyInterval = 60, AttackInterval = AttackInterval, Gatherers = 4 });
            Advance(5);
            _client.Dispatch(_ally.Id, Part);
            _client.Dispatch(_rival.Id, Part);
            Advance(seed % 7 * 3);
            if (seed % 3 == 0) _network.Offline = true;
            RecallAll();
            Advance(6);
            _network.Offline = false;
            _client.Dispatch(_client.Traffic.FirstOrDefault(march => AttackRules.IsAttack(march, _client.Nodes))?.TargetId ?? _ally.Id,
                new Army(100, 80, 60, 5));
            Advance(60);
            if (seed % 2 == 0) RecallAll();
            _network.LossRate = 0;
            Advance(150);

            var losses = _client.Reports.Aggregate(default(Army), (sum, report) => sum + report.OwnLosses);
            var loot = _client.Reports.Aggregate(default(ResourceBundle), (sum, report) => sum + report.Loot);
            Assert.That(_client.AvailableArmy + TroopsAway(), Is.EqualTo(StartArmy - losses));
            Assert.That(_client.Marches.Aggregate(_client.Resources, (sum, march) => sum + march.Loot), Is.EqualTo(loot));

            var fresh = new GameClient(_server, _world, firstKey: 100000);
            fresh.Connect(_now);
            Advance(1);
            Assert.That(_client.Nodes, Is.EqualTo(fresh.Nodes));
            Assert.That(_client.Traffic, Is.EqualTo(fresh.Traffic));
        }

        private void RecallAll()
        {
            foreach (var march in _client.Marches.ToArray())
            {
                if (march.CanBeRecalled) _client.Recall(march.Key);
            }
        }

        private March WaitForAttack()
        {
            Start(GoodNetwork(), seed: 1, new WorldActivity { AttackInterval = AttackInterval });
            Advance(AttackInterval / 4);
            return _client.Traffic.Single(march => AttackRules.IsAttack(march, _client.Nodes));
        }

        private void WaitForReports(int count)
        {
            for (var i = 0; i < 2000 && _client.Reports.Count < count; i++) Advance(0.1);
        }

        private Army TroopsAway() => _client.Marches.Aggregate(default(Army), (sum, march) => sum + march.Army);
    }
}
