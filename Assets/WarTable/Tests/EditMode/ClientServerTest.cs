using System.Linq;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public abstract class ClientServerTest
    {
        protected static readonly Army StartArmy = new Army(500, 400, 300, 40);

        protected static readonly AllianceRoster Roster = AllianceRoster.Generate(StartArmy.Power);

        protected readonly WorldData _world = WorldGenerator.Generate(roster: Roster);
        protected NetworkConditions _network;
        protected FakeServer _server;
        protected GameClient _client;
        protected double _now;
        protected NetworkLog _log;

        [SetUp]
        public void StartOnGoodNetwork() => Start(GoodNetwork(), seed: 1);

        protected static NetworkConditions GoodNetwork() => new NetworkConditions { Latency = 0.1, Jitter = 0 };

        protected void Start(NetworkConditions network, int seed, WorldActivity activity = null)
        {
            _now = 0;
            _network = network;
            _log = new NetworkLog();
            _server = new FakeServer(_world, StartArmy, default, _network, seed, activity, _log);
            _client = new GameClient(_server, _world, log: _log);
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

        protected static int FindWeakTarget(WorldData world)
        {
            var best = -1;
            for (var i = 1; i < world.Nodes.Length; i++)
            {
                if (world.Nodes[i].Kind == NodeKind.Base) continue;
                if (best < 0 || world.Nodes[i].Garrison.Power < world.Nodes[best].Garrison.Power) best = i;
            }
            return best;
        }

        protected MapNode Nearest(System.Func<MapNode, bool> predicate)
        {
            var home = _world.Nodes[_world.HomeId].Position;
            return _world.Nodes.Where(predicate).OrderBy(node => Float2.Distance(node.Position, home)).First();
        }
    }
}
