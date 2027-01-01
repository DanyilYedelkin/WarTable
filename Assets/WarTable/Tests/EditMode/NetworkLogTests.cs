using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class NetworkLogTests : ClientServerTest
    {
        private static readonly Army Strike = new Army(200, 150, 100, 0);

        private readonly List<NetworkEvent> _events = new List<NetworkEvent>();
        private int _target;

        [SetUp]
        public void PickTarget() => _target = FindWeakTarget(_world);

        [Test]
        public void GoodNetwork_ShowsOneTransmissionAndOneExecution()
        {
            _client.Dispatch(_target, Strike);
            Advance(0.5);
            Assert.That(StatesOf(RequestKind.Dispatch), Is.EqualTo(new[] { NetworkState.Sent, NetworkState.Executed, NetworkState.Confirmed }));
            AssertCounters(requests: 1, transmissions: 1, executed: 1, repeated: 0);
        }

        [Test]
        public void LostRequest_IsMarkedAndSentAgain()
        {
            _network.LossRate = 1;
            _client.Dispatch(_target, Strike);
            _network.LossRate = 0;
            Advance(3);
            Assert.That(StatesOf(RequestKind.Dispatch),
                Is.EqualTo(new[] { NetworkState.Lost, NetworkState.Retried, NetworkState.Executed, NetworkState.Confirmed }));
            Assert.That(EventsOf(RequestKind.Dispatch).First(entry => entry.State == NetworkState.Retried).Repeat, Is.EqualTo(2));
            AssertCounters(requests: 1, transmissions: 2, executed: 1, repeated: 0);
        }

        [Test]
        public void LostAnswer_ShowsThatTheRetryWasNotExecuted()
        {
            _client.Dispatch(_target, Strike);
            _network.LossRate = 1; // the request is already on its way, only the answer gets lost
            Advance(0.15);
            _network.LossRate = 0;
            Assert.That(Events().Any(entry => entry.Request == null && entry.Message == MessageKind.OrderResult && entry.State == NetworkState.Lost));

            _server.Send(ClientRequest.Dispatch(1, _target, Strike));
            Advance(0.5);
            Assert.That(StatesOf(RequestKind.Dispatch),
                Is.EqualTo(new[] { NetworkState.Sent, NetworkState.Executed, NetworkState.Repeated, NetworkState.Confirmed }));
            Assert.That(_log.Executed, Is.EqualTo(1));
            Assert.That(_log.Repeated, Is.EqualTo(1));
        }

        [Test]
        public void Disconnect_LosesWhatIsOnItsWay()
        {
            _client.Dispatch(_target, Strike);
            _network.Offline = true;
            Advance(0.1);
            Assert.That(StatesOf(RequestKind.Dispatch), Is.EqualTo(new[] { NetworkState.Lost }));

            _network.Offline = false;
            Advance(1);
            Assert.That(StatesOf(RequestKind.Dispatch),
                Is.EqualTo(new[] { NetworkState.Lost, NetworkState.Retried, NetworkState.Executed, NetworkState.Confirmed }));
        }

        [Test]
        public void RejectedRequest_IsAProblem()
        {
            _server.Send(ClientRequest.Dispatch(9999, _target, new Army(450, 0, 0, 0)));
            _client.Dispatch(_target, Strike);
            Advance(0.5);
            _log.CopyTo(_events, onlyProblems: true);
            Assert.That(_events.Select(entry => entry.State), Is.EqualTo(new[] { NetworkState.Rejected }));
        }

        [Test]
        public void HeavyLoss_ExecutesNothingTwice([Range(1, 10)] int seed)
        {
            Start(new NetworkConditions { Latency = 0.1, Jitter = 0.05, LossRate = 0.6 }, seed);
            for (var i = 0; i < 10; i++)
            {
                _client.SendChat("Message " + i);
                Advance(1);
            }
            _network.LossRate = 0;
            Advance(20);
            _client.RetryFailedChat();
            Advance(20);
            AssertCounters(requests: 10, _log.Transmissions, executed: 10, _log.Repeated);
            Assert.That(_log.Transmissions, Is.GreaterThan(10));
        }

        [Test]
        public void FullLog_DropsTheOldestEvents()
        {
            var log = new NetworkLog(3);
            for (var key = 1; key <= 5; key++) log.RequestSent(ClientRequest.Chat(key, "Hi"), 1, key);
            log.RequestLost(ClientRequest.Chat(1, "Hi")); // already dropped
            log.RequestLost(ClientRequest.Chat(4, "Hi"));

            log.CopyTo(_events, onlyProblems: false);
            Assert.That(_events.Select(entry => entry.Key), Is.EqualTo(new[] { 5, 4, 3 }));
            log.CopyTo(_events, onlyProblems: true);
            Assert.That(_events.Select(entry => entry.Key), Is.EqualTo(new[] { 4 }));
            Assert.That(log.Requests, Is.EqualTo(5));
        }

        [Test]
        public void EqualMessagesInARow_ShareOneEvent()
        {
            var log = new NetworkLog();
            var world = new ServerMessage { Kind = MessageKind.WorldChanged };
            log.MessageReceived(world, 1);
            log.MessageReceived(world, 2);
            log.MessageLost(world, 3);
            log.CopyTo(_events, onlyProblems: false);
            Assert.That(_events.Select(entry => (entry.State, entry.Repeat, entry.Time)),
                Is.EqualTo(new[] { (NetworkState.Lost, 1, 3.0), (NetworkState.Received, 2, 2.0) }));
        }

        private IEnumerable<NetworkEvent> Events()
        {
            _log.CopyTo(_events, onlyProblems: false);
            return Enumerable.Reverse(_events);
        }

        private IEnumerable<NetworkEvent> EventsOf(RequestKind kind) => Events().Where(entry => entry.Request == kind);
        private NetworkState[] StatesOf(RequestKind kind) => EventsOf(kind).Select(entry => entry.State).ToArray();

        private void AssertCounters(int requests, int transmissions, int executed, int repeated)
        {
            Assert.That(new[] { _log.Requests, _log.Transmissions, _log.Executed, _log.Repeated },
                Is.EqualTo(new[] { requests, transmissions, executed, repeated }));
        }
    }
}
