using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>Live-tunable network conditions, driven by the Net Lab panel and by tests.</summary>
    public sealed class NetworkConditions
    {
        public double Latency = 0.12;
        public double Jitter = 0.04;
        /// <summary>Chance to lose any single message, in either direction.</summary>
        public double LossRate;
        public bool Offline;
    }

    /// <summary>
    /// Authoritative server living in the same process. It has no timers and no threads: time only moves in
    /// <see cref="Tick"/>, so tests can replay an hour of disconnects in a millisecond.
    /// </summary>
    public sealed class FakeServer : IGameTransport
    {
        private const double HeartbeatInterval = 1.5;
        private const int ReportHistory = 20;
        private const int MarchSlotCount = 3;

        private readonly struct Envelope<T>
        {
            public readonly double DueAt;
            public readonly T Payload;

            public Envelope(double dueAt, T payload)
            {
                DueAt = dueAt;
                Payload = payload;
            }
        }

        private readonly Queue<Envelope<ClientRequest>> _inbound = new Queue<Envelope<ClientRequest>>();
        private readonly Queue<Envelope<ServerMessage>> _outbound = new Queue<Envelope<ServerMessage>>();
        private readonly Dictionary<long, DispatchError> _processed = new Dictionary<long, DispatchError>();
        private readonly List<March> _marches = new List<March>();
        private readonly List<BattleReport> _reports = new List<BattleReport>();
        private readonly MapNode[] _nodes;
        private readonly int _homeId;
        private readonly Random _random;

        private Army _army;
        private ResourceBundle _resources;
        private double _now;
        private double _lastInboundDue;
        private double _lastOutboundDue;
        private double _nextHeartbeat;
        private long _sequence;
        private int _nextReportId = 1;
        private bool _connected = true;

        public FakeServer(WorldData world, Army army, ResourceBundle resources, NetworkConditions network, int seed = 1)
        {
            _nodes = (MapNode[])world.Nodes.Clone();
            _homeId = world.HomeId;
            _army = army;
            _resources = resources;
            _random = new Random(seed);
            Network = network;
        }

        public event Action<bool> ConnectionChanged;
        public event Action<ServerMessage> MessageReceived;

        public NetworkConditions Network { get; }
        public bool IsConnected => _connected;

        /// <summary>Marches actually created, for asserting that retries do not duplicate orders.</summary>
        public int AcceptedDispatches { get; private set; }

        public void Send(in ClientRequest request)
        {
            if (!_connected || IsLost()) return;
            _lastInboundDue = Math.Max(_lastInboundDue, _now + Delay()); // ordered, like TCP
            _inbound.Enqueue(new Envelope<ClientRequest>(_lastInboundDue, request));
        }

        public void Tick(double now)
        {
            _now = now;
            UpdateConnection();
            AdvanceMarches();

            while (_inbound.Count > 0 && _inbound.Peek().DueAt <= now)
                Handle(_inbound.Dequeue().Payload);

            if (_connected && now >= _nextHeartbeat)
            {
                _nextHeartbeat = now + HeartbeatInterval;
                Post(new ServerMessage { Kind = MessageKind.Heartbeat, Sequence = _sequence });
            }

            while (_outbound.Count > 0 && _outbound.Peek().DueAt <= now)
                MessageReceived?.Invoke(_outbound.Dequeue().Payload);
        }

        private void UpdateConnection()
        {
            var shouldBeConnected = !Network.Offline;
            if (shouldBeConnected == _connected) return;

            _connected = shouldBeConnected;
            if (!_connected)
            {
                // Whatever was on the wire is gone. The simulation itself keeps running.
                _inbound.Clear();
                _outbound.Clear();
            }
            ConnectionChanged?.Invoke(_connected);
        }

        private void Handle(ClientRequest request)
        {
            if (request.Kind == RequestKind.Snapshot)
            {
                PostSnapshot();
                return;
            }

            // A retry of an order we already processed: repeat the answer, not the order.
            if (!_processed.TryGetValue(request.Key, out var error))
            {
                error = TryDispatch(request);
                _processed.Add(request.Key, error);
            }

            PostState(new ServerMessage { Kind = MessageKind.DispatchResult, Key = request.Key, Error = error });
        }

        private DispatchError TryDispatch(in ClientRequest request)
        {
            var error = DispatchRules.Validate(_nodes, request.NodeId, request.Army, _army, _marches.Count, MarchSlotCount);
            if (error != DispatchError.None) return error;

            var from = _nodes[_homeId].Position;
            var to = _nodes[request.NodeId].Position;
            _army -= request.Army;
            _marches.Add(new March(request.Key, request.NodeId, from, to, request.Army, default,
                MarchPhase.Outbound, _now, _now + March.TravelSeconds(from, to, request.Army)));
            AcceptedDispatches++;
            return DispatchError.None;
        }

        private void AdvanceMarches()
        {
            for (var i = _marches.Count - 1; i >= 0; i--)
            {
                // After a long pause one march may both arrive and return within a single tick.
                if (_marches[i].Phase == MarchPhase.Outbound && _marches[i].EndAt <= _now) Arrive(i);
                if (i < _marches.Count && _marches[i].Phase == MarchPhase.Returning && _marches[i].EndAt <= _now) Return(i);
            }
        }

        private void Arrive(int index)
        {
            var march = _marches[index];
            var node = _nodes[march.TargetId];

            // Another march of ours took it first: turn around without a fight.
            if (node.Owner == NodeOwner.Player)
            {
                _marches[index] = TurnBack(march, march.Army, default);
                PostState(new ServerMessage { Kind = MessageKind.MarchReturned });
                return;
            }

            var outcome = Combat.Resolve(march.Army, node.Garrison, _random.Next());
            var survivors = march.Army - outcome.AttackerLosses;
            var loot = outcome.AttackerWon ? node.Loot.LimitTo(survivors.CarryCapacity) : default;
            var report = new BattleReport(_nextReportId++, node.Id, march.Army, node.Garrison, outcome, loot);

            _reports.Add(report);
            if (_reports.Count > ReportHistory) _reports.RemoveAt(0);

            _nodes[node.Id] = outcome.AttackerWon
                ? node.With(NodeOwner.Player, default, default)
                : node.With(node.Owner, node.Garrison - outcome.DefenderLosses, node.Loot);

            if (survivors.IsEmpty) _marches.RemoveAt(index);
            else _marches[index] = TurnBack(march, survivors, loot);

            PostState(new ServerMessage { Kind = MessageKind.BattleFinished, Node = _nodes[node.Id], Report = report });
        }

        private static March TurnBack(March march, Army survivors, ResourceBundle loot) =>
            new March(march.Key, march.TargetId, march.From, march.To, survivors, loot, MarchPhase.Returning,
                march.EndAt, march.EndAt + March.TravelSeconds(march.From, march.To, survivors));

        private void Return(int index)
        {
            var march = _marches[index];
            _marches.RemoveAt(index);
            _army += march.Army;
            _resources += march.Loot;
            PostState(new ServerMessage { Kind = MessageKind.MarchReturned });
        }

        private void PostState(ServerMessage message)
        {
            message.Sequence = ++_sequence;
            message.State = CaptureState();
            Post(message);
        }

        private void PostSnapshot()
        {
            var accepted = new List<long>();
            foreach (var pair in _processed)
            {
                if (pair.Value == DispatchError.None) accepted.Add(pair.Key);
            }

            Post(new ServerMessage
            {
                Kind = MessageKind.Snapshot,
                Sequence = _sequence,
                State = CaptureState(),
                Nodes = (MapNode[])_nodes.Clone(),
                Reports = _reports.ToArray(),
                AcceptedKeys = accepted.ToArray()
            });
        }

        private PlayerState CaptureState() => new PlayerState(_army, _resources, _marches.ToArray(), MarchSlotCount);

        private void Post(ServerMessage message)
        {
            if (!_connected || IsLost()) return;
            _lastOutboundDue = Math.Max(_lastOutboundDue, _now + Delay());
            _outbound.Enqueue(new Envelope<ServerMessage>(_lastOutboundDue, message));
        }

        private bool IsLost() => Network.LossRate > 0 && _random.NextDouble() < Network.LossRate;
        private double Delay() => Math.Max(0, Network.Latency + (_random.NextDouble() * 2 - 1) * Network.Jitter);
    }

    /// <summary>One set of rules for both sides: the client uses it for instant feedback, the server for authority.</summary>
    public static class DispatchRules
    {
        public static DispatchError Validate(IReadOnlyList<MapNode> nodes, int nodeId, Army army, Army available,
            int activeMarches, int slots)
        {
            if (nodeId < 0 || nodeId >= nodes.Count || nodes[nodeId].Owner == NodeOwner.Player) return DispatchError.InvalidTarget;
            if (!army.IsValid || army.IsEmpty) return DispatchError.EmptyArmy;
            if (!available.Covers(army)) return DispatchError.NotEnoughTroops;
            return activeMarches >= slots ? DispatchError.NoFreeSlot : DispatchError.None;
        }
    }
}
