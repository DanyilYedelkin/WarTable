using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public sealed class NetworkConditions
    {
        public double Latency = 0.12;
        public double Jitter = 0.04;
        /// <summary>Per message, in either direction.</summary>
        public double LossRate;
        public bool Offline;
    }

    /// <summary>In-process server. Time moves only in Tick, so tests can use a manual clock.</summary>
    public sealed class FakeServer : IGameTransport
    {
        private const double HeartbeatInterval = 1.5;
        private const int ReportHistory = 20;
        private const int ChatHistory = 100;
        private const int MarchSlotCount = 3;

        private sealed class Channel<T>
        {
            private readonly Queue<(double DueAt, T Payload)> _queue = new Queue<(double, T)>();
            private double _lastDue;

            public void Send(T payload, double dueAt)
            {
                _lastDue = Math.Max(_lastDue, dueAt); // keeps the order, like TCP
                _queue.Enqueue((_lastDue, payload));
            }

            public bool TryReceive(double now, out T payload)
            {
                payload = default;
                if (_queue.Count == 0 || _queue.Peek().DueAt > now) return false;
                payload = _queue.Dequeue().Payload;
                return true;
            }

            public void Clear() => _queue.Clear();
        }

        private readonly Channel<ClientRequest> _inbound = new Channel<ClientRequest>();
        private readonly Channel<ServerMessage> _outbound = new Channel<ServerMessage>();
        private readonly Dictionary<long, DispatchError> _processed = new Dictionary<long, DispatchError>();
        private readonly List<March> _marches = new List<March>();
        private readonly List<BattleReport> _reports = new List<BattleReport>();
        private readonly List<ChatMessage> _chat = new List<ChatMessage>();
        private readonly Dictionary<long, ChatMessage> _chatByKey = new Dictionary<long, ChatMessage>();
        private readonly ChatScript _script;
        private readonly Action<int, string> _postReply;
        private readonly MapNode[] _nodes;
        private readonly int _homeId;
        private readonly Random _random;

        private Army _army;
        private ResourceBundle _resources;
        private double _now;
        private double _nextHeartbeat;
        private long _sequence;
        private int _nextReportId = 1;
        private bool _connected = true;

        public FakeServer(WorldData world, Army army, ResourceBundle resources, NetworkConditions network, int seed = 1,
            AllianceRoster roster = null)
        {
            _nodes = (MapNode[])world.Nodes.Clone();
            _homeId = world.HomeId;
            _army = army;
            _resources = resources;
            _random = new Random(seed);
            Network = network;
            if (roster == null) return;
            _script = new ChatScript(roster);
            _postReply = (author, text) => PostChat(StoreChat(0, author, text));
            _script.Open((author, text) => StoreChat(0, author, text));
        }

        public event Action<bool> ConnectionChanged;
        public event Action<ServerMessage> MessageReceived;

        public NetworkConditions Network { get; }
        public bool IsConnected => _connected;

        /// <summary>Used by tests to catch duplicated orders.</summary>
        public int AcceptedDispatches { get; private set; }

        public IReadOnlyList<ChatMessage> Chat => _chat;

        public void Send(in ClientRequest request) => Transmit(_inbound, request);

        public void Tick(double now)
        {
            _now = now;
            UpdateConnection();
            AdvanceMarches();
            _script?.Tick(now, _postReply);

            while (_inbound.TryReceive(now, out var request)) Handle(request);

            if (_connected && now >= _nextHeartbeat)
            {
                _nextHeartbeat = now + HeartbeatInterval;
                Post(new ServerMessage { Kind = MessageKind.Heartbeat, Sequence = _sequence });
            }

            while (_outbound.TryReceive(now, out var message)) MessageReceived?.Invoke(message);
        }

        private void UpdateConnection()
        {
            var shouldBeConnected = !Network.Offline;
            if (shouldBeConnected == _connected) return;

            _connected = shouldBeConnected;
            if (!_connected)
            {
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
            if (request.Kind == RequestKind.Chat)
            {
                HandleChat(request);
                return;
            }

            // a retry gets the same answer and is not executed again
            if (!_processed.TryGetValue(request.Key, out var error))
            {
                error = TryDispatch(request);
                _processed.Add(request.Key, error);
            }

            PostState(new ServerMessage { Kind = MessageKind.DispatchResult, Key = request.Key, Error = error });
        }

        private void HandleChat(in ClientRequest request)
        {
            if (_chatByKey.TryGetValue(request.Key, out var known))
            {
                PostChat(known);
                return;
            }

            // the client never sends this; without an answer it will mark the message as failed
            if (!ChatRules.TryNormalize(request.Text, out var text)) return;
            var message = StoreChat(request.Key, AllianceRoster.PlayerId, text);
            _chatByKey.Add(request.Key, message);
            PostChat(message);
            _script?.OnPlayerMessage(text, _now);
        }

        private ChatMessage StoreChat(long key, int authorId, string text)
        {
            var message = new ChatMessage(_chat.Count + 1, key, authorId, text);
            _chat.Add(message);
            return message;
        }

        private void PostChat(ChatMessage message) =>
            PostState(new ServerMessage { Kind = MessageKind.ChatPosted, Key = message.Key, Chat = message });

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
                // after a long pause a march can arrive and return in the same tick
                if (_marches[i].Phase == MarchPhase.Outbound && _marches[i].EndAt <= _now) Arrive(i);
                if (i < _marches.Count && _marches[i].Phase == MarchPhase.Returning && _marches[i].EndAt <= _now) Return(i);
            }
        }

        private void Arrive(int index)
        {
            var march = _marches[index];
            var node = _nodes[march.TargetId];

            // already captured by another march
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
            var accepted = new List<long>(_chatByKey.Keys);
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
                ChatHistory = _chat.GetRange(Math.Max(0, _chat.Count - ChatHistory), Math.Min(_chat.Count, ChatHistory)).ToArray(),
                AcceptedKeys = accepted.ToArray()
            });
        }

        private PlayerState CaptureState() => new PlayerState(_army, _resources, _marches.ToArray(), MarchSlotCount);

        private void Post(ServerMessage message) => Transmit(_outbound, message);

        private void Transmit<T>(Channel<T> channel, T payload)
        {
            if (_connected && !IsLost()) channel.Send(payload, _now + Delay());
        }

        private bool IsLost() => Network.LossRate > 0 && _random.NextDouble() < Network.LossRate;
        private double Delay() => Math.Max(0, Network.Latency + (_random.NextDouble() * 2 - 1) * Network.Jitter);
    }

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
