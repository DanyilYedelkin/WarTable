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
        private const int ChatHistory = 100;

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

            public void Drop(Action<T> dropped)
            {
                while (_queue.Count > 0) dropped(_queue.Dequeue().Payload);
            }
        }

        private readonly Channel<ClientRequest> _inbound = new Channel<ClientRequest>();
        private readonly Channel<ServerMessage> _outbound = new Channel<ServerMessage>();
        private readonly Dictionary<long, OrderError> _processed = new Dictionary<long, OrderError>();
        private readonly List<ChatMessage> _chat = new List<ChatMessage>();
        private readonly Dictionary<long, ChatMessage> _chatByKey = new Dictionary<long, ChatMessage>();
        private readonly ChatScript _script;
        private readonly Action<int, string> _postReply;
        private readonly GameSimulation _simulation;
        private readonly Random _random;
        private readonly NetworkLog _log;

        private double _now;
        private double _nextHeartbeat;
        private long _sequence;
        private bool _connected = true;

        /// <param name="activity">Null means that the other players do nothing and say nothing.</param>
        public FakeServer(WorldData world, Army army, ResourceBundle resources, NetworkConditions network, int seed = 1,
            WorldActivity activity = null, NetworkLog log = null)
        {
            var allies = Array.FindAll(world.Nodes, node => node.IsAllyBase);
            var rallies = activity != null ? new RallyScript(allies, activity.RallyInterval, seed) : null;
            var traffic = activity != null ? new Traffic(world, activity, seed) : null;
            _simulation = new GameSimulation(world, army, resources, seed, rallies, traffic);
            _simulation.Changed += PostState;
            _simulation.RallyStarted += rally => PostChat(StoreChat(0, rally.LeaderId, string.Empty, rally.Id));
            _random = new Random(seed);
            Network = network;
            _log = log;
            if (activity == null) return;
            _script = new ChatScript(allies);
            _simulation.AllyAttacked += node => _script.OnAttack(node.Resident.PlayerId, _now);
            _simulation.AllyAttackEnded += (node, result) => _script.OnAttackEnded(node.Resident.PlayerId, result, _now);
            _postReply = (author, text) => PostChat(StoreChat(0, author, text));
            _script.Open((author, text) => StoreChat(0, author, text));
        }

        public event Action<bool> ConnectionChanged;
        public event Action<ServerMessage> MessageReceived;

        public NetworkConditions Network { get; }
        public bool IsConnected => _connected;

        /// <summary>Used by tests to catch duplicated orders.</summary>
        public int AcceptedDispatches => _simulation.AcceptedDispatches;
        public IReadOnlyList<Rally> Rallies => _simulation.Rallies;

        public IReadOnlyList<ChatMessage> Chat => _chat;

        public void Send(in ClientRequest request)
        {
            if (!TryTransmit(_inbound, request)) _log?.RequestLost(request);
        }

        public void Tick(double now)
        {
            _now = now;
            UpdateConnection();
            _simulation.Tick(now);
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
                _inbound.Drop(request => _log?.RequestLost(request));
                _outbound.Drop(message => _log?.MessageLost(message, _now));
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
            var isRepeated = _processed.TryGetValue(request.Key, out var error);
            if (!isRepeated)
            {
                error = _simulation.Execute(request);
                _processed.Add(request.Key, error);
            }

            _log?.RequestHandled(request, isRepeated, _now);
            PostState(new ServerMessage { Kind = MessageKind.OrderResult, Key = request.Key, Error = error });
        }

        private void HandleChat(in ClientRequest request)
        {
            if (_chatByKey.TryGetValue(request.Key, out var known))
            {
                _log?.RequestHandled(request, isRepeated: true, _now);
                PostChat(known);
                return;
            }

            // the client never sends this; without an answer it will mark the message as failed
            if (!ChatRules.TryNormalize(request.Text, out var text)) return;
            _log?.RequestHandled(request, isRepeated: false, _now);
            var message = StoreChat(request.Key, AllianceRoster.PlayerId, text);
            _chatByKey.Add(request.Key, message);
            PostChat(message);
            _script?.OnPlayerMessage(text, _now);
        }

        private ChatMessage StoreChat(long key, int authorId, string text, long rallyId = 0)
        {
            var message = new ChatMessage(_chat.Count + 1, key, authorId, text, rallyId);
            _chat.Add(message);
            return message;
        }

        private void PostChat(ChatMessage message) =>
            PostState(new ServerMessage { Kind = MessageKind.ChatPosted, Key = message.Key, Chat = message });

        private void PostState(ServerMessage message)
        {
            message.Sequence = ++_sequence;
            message.State = _simulation.CaptureState();
            Post(message);
        }

        private void PostSnapshot()
        {
            var accepted = new List<long>(_chatByKey.Keys);
            foreach (var pair in _processed)
            {
                if (pair.Value == OrderError.None) accepted.Add(pair.Key);
            }

            Post(new ServerMessage
            {
                Kind = MessageKind.Snapshot,
                Sequence = _sequence,
                State = _simulation.CaptureState(),
                Nodes = _simulation.CaptureNodes(),
                Reports = _simulation.CaptureReports(),
                ChatHistory = _chat.GetRange(Math.Max(0, _chat.Count - ChatHistory), Math.Min(_chat.Count, ChatHistory)).ToArray(),
                AcceptedKeys = accepted.ToArray()
            });
        }

        private void Post(ServerMessage message)
        {
            if (!TryTransmit(_outbound, message)) _log?.MessageLost(message, _now);
        }

        private bool TryTransmit<T>(Channel<T> channel, T payload)
        {
            if (!_connected || IsLost()) return false;
            channel.Send(payload, _now + Delay());
            return true;
        }

        private bool IsLost() => Network.LossRate > 0 && _random.NextDouble() < Network.LossRate;
        private double Delay() => Math.Max(0, Network.Latency + (_random.NextDouble() * 2 - 1) * Network.Jitter);
    }
}
