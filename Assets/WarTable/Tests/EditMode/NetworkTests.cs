using System.Collections.Generic;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    /// <summary>The whole client-server conversation, replayed on a manual clock.</summary>
    public sealed class NetworkTests
    {
        private static readonly Army StartArmy = new Army(500, 400, 300, 40);
        private static readonly Army Strike = new Army(200, 150, 100, 0);

        private WorldData _world;
        private NetworkConditions _network;
        private FakeServer _server;
        private GameClient _client;
        private double _now;
        private int _target;

        [SetUp]
        public void SetUp()
        {
            _world = WorldGenerator.Generate();
            _target = FindWeakTarget(_world);
            Start(new NetworkConditions { Latency = 0.1, Jitter = 0 }, seed: 1);
        }

        [Test]
        public void Dispatch_IsVisibleBeforeTheServerAnswers()
        {
            Assert.That(_client.Dispatch(_target, Strike), Is.EqualTo(DispatchError.None));

            Assert.That(_client.Marches, Has.Count.EqualTo(1));
            Assert.That(_client.Marches[0].Phase, Is.EqualTo(MarchPhase.Pending));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - Strike));

            Advance(0.5);
            Assert.That(_client.Marches, Has.Count.EqualTo(1));
            Assert.That(_client.Marches[0].Phase, Is.EqualTo(MarchPhase.Outbound));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - Strike));
        }

        [Test]
        public void Rejection_RollsBackTheOptimisticMarch()
        {
            var reasons = new List<DispatchError>();
            _client.DispatchFailed += reasons.Add;

            // A second device spends the troops first; this client cannot know about it.
            _server.Send(ClientRequest.Dispatch(9999, _target, new Army(450, 0, 0, 0)));
            Assert.That(_client.Dispatch(_target, Strike), Is.EqualTo(DispatchError.None));
            Advance(0.5);

            Assert.That(reasons, Is.EqualTo(new[] { DispatchError.NotEnoughTroops }));
            Assert.That(_client.Marches, Has.Count.EqualTo(1));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - new Army(450, 0, 0, 0)));
        }

        [Test]
        public void FullCycle_ReturnsSurvivorsAndLoot()
        {
            BattleReport report = null;
            _client.ReportReceived += r => report = r;
            _client.Dispatch(_target, Strike);
            Advance(300);

            Assert.That(report, Is.Not.Null);
            Assert.That(report.Victory, Is.True);
            Assert.That(_client.Marches, Is.Empty);
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - report.AttackerLosses));
            Assert.That(_client.Resources, Is.EqualTo(report.Loot));
            Assert.That(_client.Nodes[_target].Owner, Is.EqualTo(NodeOwner.Player));
        }

        [Test]
        public void OrderMadeOffline_GoesOutOnReconnect()
        {
            _network.Offline = true;
            Advance(1);
            Assert.That(_client.Status, Is.EqualTo(ConnectionStatus.Offline));

            _client.Dispatch(_target, Strike);
            Advance(60);
            Assert.That(_client.Marches[0].Phase, Is.EqualTo(MarchPhase.Pending));
            Assert.That(_server.AcceptedDispatches, Is.Zero);

            _network.Offline = false;
            Advance(1);
            Assert.That(_client.Status, Is.EqualTo(ConnectionStatus.Online));
            Assert.That(_client.Marches[0].Phase, Is.EqualTo(MarchPhase.Outbound));
            Assert.That(_server.AcceptedDispatches, Is.EqualTo(1));
        }

        [Test]
        public void BattleFoughtWhileOffline_IsDeliveredBySnapshot()
        {
            _client.Dispatch(_target, Strike);
            Advance(0.5);
            _network.Offline = true;
            Advance(300);
            Assert.That(_client.Reports, Is.Empty);

            _network.Offline = false;
            Advance(1);
            Assert.That(_client.Reports, Has.Count.EqualTo(1));
            Assert.That(_client.Nodes[_target].Owner, Is.EqualTo(NodeOwner.Player));
        }

        [Test]
        public void ConnectionLostRightAfterAccept_DoesNotDuplicateTheMarch()
        {
            _client.Dispatch(_target, Strike);
            Advance(0.12); // the server has the order, the answer is still on the wire
            Assert.That(_server.AcceptedDispatches, Is.EqualTo(1));
            Assert.That(_client.Marches[0].Phase, Is.EqualTo(MarchPhase.Pending));

            _network.Offline = true;
            Advance(0.2);
            _network.Offline = false;
            Advance(1);

            Assert.That(_server.AcceptedDispatches, Is.EqualTo(1));
            Assert.That(_client.Marches, Has.Count.EqualTo(1));
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy - Strike));
        }

        [Test]
        public void LostBattleMessage_IsRecoveredAfterAGapIsNoticed()
        {
            _client.Dispatch(_target, Strike);
            Advance(0.5);
            _network.LossRate = 1; // still connected, but nothing gets through
            Advance(120);
            Assert.That(_client.Reports, Is.Empty);

            _network.LossRate = 0;
            Advance(3);
            Assert.That(_client.Reports, Has.Count.EqualTo(1));
            Assert.That(_client.Marches, Is.Empty);
        }

        [Test]
        public void OrderThatNeverArrived_IsCancelledWithAMessage()
        {
            var reasons = new List<DispatchError>();
            _client.DispatchFailed += reasons.Add;
            _network.LossRate = 1;
            _client.Dispatch(_target, Strike);
            Advance(60);
            Assert.That(_client.Marches, Has.Count.EqualTo(1), "no verdict without the server");

            _network.LossRate = 0;
            Advance(3);
            Assert.That(reasons, Is.EqualTo(new[] { DispatchError.TimedOut }));
            Assert.That(_client.Marches, Is.Empty);
            Assert.That(_client.AvailableArmy, Is.EqualTo(StartArmy));
        }

        [Test]
        public void AcceptedOrderWithLostAnswers_IsNotReportedAsFailed()
        {
            var failures = 0;
            _client.DispatchFailed += _ => failures++;
            _client.Dispatch(_target, Strike);
            Advance(0.12);
            _network.LossRate = 1;
            Advance(60);
            _network.LossRate = 0;
            Advance(300);

            Assert.That(failures, Is.Zero);
            Assert.That(_server.AcceptedDispatches, Is.EqualTo(1));
            Assert.That(_client.Reports, Has.Count.EqualTo(1));
        }

        [Test]
        public void LossyNetwork_ConvergesToTheServerState([Range(1, 40)] int seed)
        {
            Start(new NetworkConditions { Latency = 0.15, Jitter = 0.1, LossRate = 0.35 }, seed);
            var failures = 0;
            _client.DispatchFailed += _ => failures++;

            Advance(10);
            var sent = 0;
            for (var i = 0; i < 3; i++)
            {
                if (_client.Dispatch(_target, new Army(60, 40, 20, 0)) == DispatchError.None) sent++;
                Advance(0.7);
            }

            Advance(60); // battles and returns also happen on the bad network
            _network.LossRate = 0;
            Advance(400);

            Assert.That(_server.AcceptedDispatches + failures, Is.EqualTo(sent), "every order has exactly one fate");
            Assert.That(_client.Marches, Is.Empty);
            Assert.That(_client.Status, Is.EqualTo(ConnectionStatus.Online));

            var fresh = new GameClient(_server, _world, firstKey: 100000);
            fresh.Connect(_now);
            Advance(2);
            Assert.That(_client.AvailableArmy, Is.EqualTo(fresh.AvailableArmy));
            Assert.That(_client.Resources, Is.EqualTo(fresh.Resources));
            Assert.That(_client.Reports.Count, Is.EqualTo(fresh.Reports.Count));
            Assert.That(_client.Nodes[_target], Is.SameAs(fresh.Nodes[_target]));
        }

        [Test]
        public void Validation_StopsBadOrdersLocally()
        {
            Assert.That(_client.Dispatch(_target, default), Is.EqualTo(DispatchError.EmptyArmy));
            Assert.That(_client.Dispatch(_target, new Army(501, 0, 0, 0)), Is.EqualTo(DispatchError.NotEnoughTroops));
            Assert.That(_client.Dispatch(_world.HomeId, Strike), Is.EqualTo(DispatchError.InvalidTarget));

            for (var i = 0; i < _client.MarchSlots; i++)
                Assert.That(_client.Dispatch(_target, new Army(1, 0, 0, 0)), Is.EqualTo(DispatchError.None));
            Assert.That(_client.Dispatch(_target, new Army(1, 0, 0, 0)), Is.EqualTo(DispatchError.NoFreeSlot));
        }

        private void Start(NetworkConditions network, int seed)
        {
            _now = 0;
            _network = network;
            _server = new FakeServer(_world, StartArmy, default, _network, seed);
            _client = new GameClient(_server, _world);
            _client.Connect(_now);
            Advance(1);
        }

        private void Advance(double seconds)
        {
            for (var end = _now + seconds; _now < end;)
            {
                _now += 0.02;
                _server.Tick(_now);
                _client.Tick(_now);
            }
        }

        private static int FindWeakTarget(WorldData world)
        {
            var best = -1;
            for (var i = 1; i < world.Nodes.Length; i++)
            {
                if (best < 0 || world.Nodes[i].Garrison.Power < world.Nodes[best].Garrison.Power) best = i;
            }
            return best;
        }
    }
}
