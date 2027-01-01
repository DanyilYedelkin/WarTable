using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class RallyTests : ClientServerTest
    {
        private const int Gather = 60;
        private static readonly Army Part = new Army(200, 150, 100, 10);

        private readonly List<OrderError> _errors = new List<OrderError>();
        private int _target;

        [SetUp]
        public void StartWithAllies()
        {
            StartWithAllies(GoodNetwork(), seed: 1);
            _target = NearestEnemy();
        }

        private void StartWithAllies(NetworkConditions network, int seed, double memberRallyInterval = 0)
        {
            Start(network, seed, new WorldActivity { RallyInterval = memberRallyInterval });
            _errors.Clear();
            _client.OrderFailed += _errors.Add;
        }

        [Test]
        public void Start_IsVisibleAtOnceAndPostsACard()
        {
            Assert.That(_client.StartRally(_target, Part, Gather), Is.EqualTo(OrderError.None));
            Assert.That(_client.Rallies.Single().State, Is.EqualTo(RallyState.Pending));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - Part));
            Assert.That(_client.UsedSlots, Is.EqualTo(1));

            Advance(0.5);
            var rally = _client.Rallies.Single();
            Assert.That(rally.State, Is.EqualTo(RallyState.Gathering));
            Assert.That(_client.Chat.Count(entry => entry.Message.RallyId == rally.Id), Is.EqualTo(1));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - Part));
        }

        [Test]
        public void Members_JoinTheSameWayForTheSameSeed()
        {
            _client.StartRally(_target, Part, Gather);
            Advance(Gather - 2);
            var first = _client.Rallies.Single().Members;
            Assert.That(first.Length, Is.GreaterThan(3));
            Assert.That(first.Select(member => member.MemberId), Is.Unique);

            StartWithAllies(GoodNetwork(), seed: 1);
            _client.StartRally(_target, Part, Gather);
            Advance(Gather - 2);
            Assert.That(_client.Rallies.Single().Members, Is.EqualTo(first));
        }

        [Test]
        public void Battle_IsFoughtTogetherAndLossesAreShared()
        {
            _client.StartRally(_target, Part, Gather);
            Advance(Gather + 0.5);
            var rally = _client.Rallies.Single();
            Assert.That(rally.State, Is.EqualTo(RallyState.Marching));
            Assert.That(rally.March.Army, Is.EqualTo(rally.Army));

            Advance(300);
            var report = _client.Reports.Single();
            Assert.That(report.IsShared, Is.True);
            Assert.That(report.Victory, Is.True);
            Assert.That(report.Attacker, Is.EqualTo(rally.Army));
            Assert.That(report.OwnArmy, Is.EqualTo(Part));
            Assert.That(report.OwnArmy.Covers(report.OwnLosses), Is.True);
            Assert.That(_client.Rallies.Single().State, Is.EqualTo(RallyState.Won));
            Assert.That(_client.Nodes[_target].Owner, Is.EqualTo(NodeOwner.Player));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - report.OwnLosses));
            Assert.That(_client.Resources, Is.EqualTo(report.Loot));
            Assert.That(_client.UsedSlots, Is.Zero);
        }

        [Test]
        public void Cancel_ReturnsTheTroops()
        {
            _client.StartRally(_target, Part, Gather);
            Advance(10);
            Assert.That(_client.LeaveRally(_client.Rallies[0].Id), Is.EqualTo(OrderError.None));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));

            Advance(200);
            Assert.That(_client.Rallies.Single().State, Is.EqualTo(RallyState.Cancelled));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));
            Assert.That(_client.Reports, Is.Empty);
        }

        [Test]
        public void TargetTakenWhileGathering_EndsTheRally()
        {
            _client.StartRally(_target, new Army(1, 0, 0, 0), 120);
            Advance(0.5);
            _client.Dispatch(_target, StartArmy - new Army(1, 0, 0, 0));
            Advance(300);
            Assert.That(_client.Nodes[_target].Owner, Is.EqualTo(NodeOwner.Player));
            Assert.That(_client.Rallies.Single().State, Is.EqualTo(RallyState.TargetTaken));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - _client.Reports.Single().OwnLosses));
        }

        [Test]
        public void MemberRally_CanBeJoinedAndLeft()
        {
            var rally = WaitForMemberRally();
            Assert.That(rally.PlayerAction, Is.EqualTo(RallyAction.Join));

            Assert.That(_client.JoinRally(rally.Id, Part), Is.EqualTo(OrderError.None));
            Assert.That(_client.FindRally(rally.Id).HasPlayer, Is.True);
            Assert.That(_client.LeaveRally(rally.Id), Is.EqualTo(OrderError.InProgress));
            Advance(0.5);
            Assert.That(_client.FindRally(rally.Id).PlayerArmy, Is.EqualTo(Part));

            Assert.That(_client.LeaveRally(rally.Id), Is.EqualTo(OrderError.None));
            Advance(0.5);
            Assert.That(_client.FindRally(rally.Id).HasPlayer, Is.False);
            Assert.That(_client.FindRally(rally.Id).State, Is.EqualTo(RallyState.Gathering));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));
        }

        [Test]
        public void MemberRally_BringsTheTroopsHome()
        {
            var rally = WaitForMemberRally();
            _client.JoinRally(rally.Id, Part);
            Advance(75);
            var report = _client.Reports.Single();
            Assert.That(_client.AvailableArmy + TroopsAway(), Is.EqualTo(StartArmy - report.OwnLosses));
            if (report.Victory) Assert.That(_client.Nodes[rally.TargetId].Owner, Is.EqualTo(NodeOwner.Ally));
        }

        [Test]
        public void JoinThatArrivesTooLate_IsRejectedWithTheTroopsBack()
        {
            var rally = WaitForMemberRally();
            _network.Latency = 1;
            Advance(rally.DepartAt - _now - 0.5);
            Assert.That(_client.JoinRally(rally.Id, Part), Is.EqualTo(OrderError.None));
            Advance(3);

            Assert.That(_errors, Is.EqualTo(new[] { OrderError.TooLate }));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));
            Assert.That(_client.JoinRally(rally.Id, Part), Is.EqualTo(OrderError.TooLate));
        }

        [Test]
        public void Validation_StopsBadRalliesLocally()
        {
            Assert.That(_client.StartRally(_target, default, Gather), Is.EqualTo(OrderError.EmptyArmy));
            Assert.That(_client.StartRally(_target, Part, 1), Is.EqualTo(OrderError.InvalidTarget));
            Assert.That(_client.StartRally(_world.HomeId, Part, Gather), Is.EqualTo(OrderError.InvalidTarget));
            Assert.That(_client.StartRally(_target, Part, Gather), Is.EqualTo(OrderError.None));
            Assert.That(_client.StartRally(_target, new Army(1, 0, 0, 0), Gather), Is.EqualTo(OrderError.InvalidTarget));
        }

        [TestCase(0.12, TestName = "Disconnect_RightAfterTheStart")]
        [TestCase(20, TestName = "Disconnect_WhileGathering")]
        [TestCase(61, TestName = "Disconnect_WhileMarching")]
        public void Disconnect_KeepsTheTroops(double disconnectAt)
        {
            _client.StartRally(_target, Part, Gather);
            Advance(disconnectAt);
            _network.Offline = true;
            Advance(disconnectAt < 1 ? 5 : 200);
            _network.Offline = false;
            Advance(300);

            Assert.That(_errors, Is.Empty);
            Assert.That(_server.Rallies.Count, Is.EqualTo(1));
            Assert.That(_client.Reports, Has.Count.EqualTo(1));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - _client.Reports[0].OwnLosses));
        }

        [Test]
        public void LossyNetwork_NeverDuplicatesOrLosesTroops([Range(1, 40)] int seed)
        {
            StartWithAllies(new NetworkConditions { Latency = 0.15, Jitter = 0.1, LossRate = 0.6 }, seed, memberRallyInterval: 40);
            Advance(20);
            var target = NearestEnemy();
            _client.StartRally(target, new Army(100, 80, 40, 0), 30);
            Advance(8);
            foreach (var rally in _client.Rallies.ToArray())
            {
                if (rally.IsLedByPlayer) continue;
                _client.JoinRally(rally.Id, new Army(50, 40, 30, 5));
                Advance(6);
                if (seed % 2 == 0) _client.LeaveRally(rally.Id);
            }
            if (seed % 3 == 0) _network.Offline = true;
            Advance(5);
            _network.Offline = false;
            if (seed % 4 == 0) _client.LeaveRally(_client.Rallies.FirstOrDefault(rally => rally.IsLedByPlayer)?.Id ?? 0);

            Advance(60);
            _network.LossRate = 0;
            Advance(120);

            var losses = _client.Reports.Aggregate(default(Army), (sum, report) => sum + report.OwnLosses);
            Assert.That(_client.AvailableArmy + TroopsAway(), Is.EqualTo(StartArmy - losses));
            Assert.That(_server.Rallies.Count(rally => rally.IsLedByPlayer), Is.LessThanOrEqualTo(1));
            Assert.That(_client.Rallies.Select(rally => rally.Id), Is.EqualTo(_server.Rallies.Select(rally => rally.Id)));
            Assert.That(_client.Rallies.Select(rally => rally.State), Is.EqualTo(_server.Rallies.Select(rally => rally.State)));
        }

        [Test]
        public void SharedLosses_NeverExceedTheOwnArmy([Range(1, 20)] int seed)
        {
            var random = new System.Random(seed);
            var own = new Army(random.Next(100), random.Next(100), random.Next(100), random.Next(10));
            var total = own + new Army(random.Next(500), random.Next(500), random.Next(500), random.Next(50));
            var losses = Combat.Resolve(total, new Army(300, 200, 100, 10), seed).AttackerLosses;

            Assert.That(own.Covers(RallyRules.ShareLosses(losses, own, total)), Is.True);
            Assert.That(RallyRules.ShareLosses(total, own, total), Is.EqualTo(own));
            Assert.That(RallyRules.ShareLosses(default, own, total), Is.EqualTo(default(Army)));
        }

        private Rally WaitForMemberRally()
        {
            StartWithAllies(GoodNetwork(), seed: 1, memberRallyInterval: 20);
            Advance(8);
            return _client.Rallies.Single(rally => !rally.IsLedByPlayer);
        }

        private Army TroopsAway()
        {
            var army = _client.Marches.Aggregate(default(Army), (sum, march) => sum + march.Army);
            return _client.Rallies.Where(rally => rally.IsActive).Aggregate(army, (sum, rally) => sum + rally.PlayerArmy);
        }

        private int NearestEnemy()
        {
            var home = _world.Nodes[_world.HomeId].Position;
            return _world.Nodes.Where(node => node.Owner == NodeOwner.Enemy && !node.IsRivalBase)
                .OrderBy(node => Float2.Distance(node.Position, home)).First().Id;
        }
    }
}
