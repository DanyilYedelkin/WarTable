using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public abstract class ClientServerTest
    {
        protected static readonly Army StartArmy = new Army(500, 400, 300, 40);

        protected readonly WorldData _world = WorldGenerator.Generate();
        protected NetworkConditions _network;
        protected FakeServer _server;
        protected GameClient _client;
        protected double _now;

        [SetUp]
        public void StartOnGoodNetwork() => Start(GoodNetwork(), seed: 1);

        protected static NetworkConditions GoodNetwork() => new NetworkConditions { Latency = 0.1, Jitter = 0 };

        protected void Start(NetworkConditions network, int seed, AllianceRoster roster = null, double memberRallyInterval = 0)
        {
            _now = 0;
            _network = network;
            _server = new FakeServer(_world, StartArmy, default, _network, seed, roster, memberRallyInterval);
            _client = new GameClient(_server, _world);
            _client.Connect(_now);
            Advance(1);
        }

        protected void Advance(double seconds)
        {
            for (var end = _now + seconds; _now < end;)
            {
                _now += 0.02;
                _server.Tick(_now);
                _client.Tick(_now);
            }
        }
    }
}
