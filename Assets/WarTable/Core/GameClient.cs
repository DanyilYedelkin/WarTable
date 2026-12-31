using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public enum ConnectionStatus
    {
        Online,
        Offline,
        /// <summary>Connected, waiting for a snapshot.</summary>
        Syncing
    }

    /// <summary>
    /// What the UI shows is the last confirmed server state plus requests in flight, recomputed on every change.
    /// A rejected request is just removed from the list.
    /// </summary>
    public sealed class GameClient
    {
        private sealed class InFlight
        {
            public ClientRequest Request;
            public March Preview;
            public ChatMessage Draft;
            public double SentAt;
            public int Attempts;
            public bool Abandoned;
            public bool Failed;
        }

        private readonly IGameTransport _transport;
        private readonly MapNode[] _nodes;
        private readonly List<InFlight> _inFlight = new List<InFlight>();
        private readonly List<March> _marches = new List<March>();
        private readonly List<BattleReport> _reports = new List<BattleReport>();
        private readonly List<ChatMessage> _chatLog = new List<ChatMessage>();
        private readonly List<ChatEntry> _chat = new List<ChatEntry>();
        private readonly double _timeout;
        private readonly int _maxAttempts;

        private PlayerState _confirmed;
        private long _sequence;
        private long _nextKey;
        private double _now;
        private double _snapshotSentAt;
        private bool _awaitingSnapshot;

        public GameClient(IGameTransport transport, WorldData world, long firstKey = 1, double timeout = 2, int maxAttempts = 4)
        {
            _transport = transport;
            _nodes = (MapNode[])world.Nodes.Clone();
            _nextKey = firstKey;
            _timeout = timeout;
            _maxAttempts = maxAttempts;
            HomeId = world.HomeId;
            _confirmed = new PlayerState(default, default, Array.Empty<March>(), 0);

            transport.ConnectionChanged += OnConnectionChanged;
            transport.MessageReceived += OnMessage;
        }

        public event Action PlayerChanged;
        public event Action<MapNode> NodeChanged;
        public event Action<BattleReport> ReportReceived;
        public event Action<ConnectionStatus> StatusChanged;
        public event Action<DispatchError> DispatchFailed;
        public event Action ChatChanged;
        public event Action ChatFailed;

        public int HomeId { get; }
        public ConnectionStatus Status { get; private set; } = ConnectionStatus.Syncing;
        public Army AvailableArmy { get; private set; }
        public ResourceBundle Resources => _confirmed.Resources;
        public int MarchSlots => _confirmed.MarchSlots;
        public IReadOnlyList<March> Marches => _marches;
        public IReadOnlyList<MapNode> Nodes => _nodes;
        public IReadOnlyList<BattleReport> Reports => _reports;
        public IReadOnlyList<ChatEntry> Chat => _chat;
        public int FailedChatCount { get; private set; }

        public void Connect(double now)
        {
            _now = now;
            SetStatus(_transport.IsConnected ? ConnectionStatus.Syncing : ConnectionStatus.Offline);
            RequestSnapshot();
        }

        public DispatchError Dispatch(int nodeId, Army army)
        {
            var error = DispatchRules.Validate(_nodes, nodeId, army, AvailableArmy, _marches.Count, MarchSlots);
            if (error != DispatchError.None) return error;

            var key = _nextKey++;
            var from = _nodes[HomeId].Position;
            var to = _nodes[nodeId].Position;
            Submit(new InFlight
            {
                Request = ClientRequest.Dispatch(key, nodeId, army),
                Preview = new March(key, nodeId, from, to, army, default, MarchPhase.Pending, _now,
                    _now + March.TravelSeconds(from, to, army))
            });
            Recompute();
            return DispatchError.None;
        }

        public bool SendChat(string text)
        {
            if (!ChatRules.TryNormalize(text, out var normalized)) return false;

            var key = _nextKey++;
            Submit(new InFlight
            {
                Request = ClientRequest.Chat(key, normalized),
                Draft = new ChatMessage(0, key, AllianceRoster.PlayerId, normalized)
            });
            RecomputeChat();
            return true;
        }

        /// <summary>Keeps the old keys, so a message that did get through is not posted twice.</summary>
        public void RetryFailedChat()
        {
            for (var i = 0; i < _inFlight.Count; i++)
            {
                var order = _inFlight[i];
                if (!order.Failed) continue;
                order.Failed = false;
                order.Abandoned = false;
                order.Attempts = 0;
                Transmit(order);
            }
            RecomputeChat();
        }

        public void Tick(double now)
        {
            _now = now;
            if (!_transport.IsConnected) return;

            if (_awaitingSnapshot && now - _snapshotSentAt > _timeout) RequestSnapshot();

            for (var i = 0; i < _inFlight.Count; i++)
            {
                var order = _inFlight[i];
                if (order.Abandoned || now - order.SentAt <= _timeout * order.Attempts) continue;

                if (order.Attempts < _maxAttempts)
                {
                    Transmit(order);
                    continue;
                }

                // The server may have accepted it and only the answer was lost, so let a snapshot decide.
                order.Abandoned = true;
                RequestSnapshot();
            }
        }

        private void Submit(InFlight order)
        {
            _inFlight.Add(order);
            Transmit(order);
        }

        private void Transmit(InFlight order)
        {
            order.SentAt = _now;
            order.Attempts++;
            _transport.Send(order.Request);
        }

        private void RequestSnapshot()
        {
            _awaitingSnapshot = true;
            _snapshotSentAt = _now;
            _transport.Send(ClientRequest.Snapshot());
        }

        private void OnConnectionChanged(bool connected)
        {
            if (!connected)
            {
                SetStatus(ConnectionStatus.Offline);
                return;
            }
            SetStatus(ConnectionStatus.Syncing);
            RequestSnapshot();
        }

        private void OnMessage(ServerMessage message)
        {
            if (message.Kind == MessageKind.Snapshot)
            {
                ApplySnapshot(message);
                return;
            }

            var expected = message.Kind == MessageKind.Heartbeat ? _sequence : _sequence + 1;
            if (message.Sequence > expected && !_awaitingSnapshot)
            {
                SetStatus(ConnectionStatus.Syncing);
                RequestSnapshot();
            }

            if (message.Sequence <= _sequence) return;
            if (message.Kind == MessageKind.Heartbeat) return;

            // don't step over a gap, the snapshot will close it
            if (message.Sequence == expected) _sequence = message.Sequence;
            _confirmed = message.State;

            var settled = message.Kind == MessageKind.DispatchResult && Settle(message.Key);
            if (message.Chat != null) Settle(message.Key);
            if (message.Node != null) SetNode(message.Node);
            Recompute();
            if (settled && message.Error != DispatchError.None) DispatchFailed?.Invoke(message.Error);
            if (message.Report != null) AddReport(message.Report);
            if (message.Chat == null) return;
            AddChat(message.Chat);
            RecomputeChat();
        }

        private void ApplySnapshot(ServerMessage snapshot)
        {
            if (snapshot.Sequence < _sequence) return;

            _awaitingSnapshot = false;
            _sequence = snapshot.Sequence;
            _confirmed = snapshot.State;

            var timedOut = 0;
            var chatFailed = false;
            for (var i = _inFlight.Count - 1; i >= 0; i--)
            {
                var accepted = Array.IndexOf(snapshot.AcceptedKeys, _inFlight[i].Request.Key) >= 0;
                if (!accepted && (!_inFlight[i].Abandoned || _inFlight[i].Failed)) continue;
                if (!accepted && _inFlight[i].Draft != null)
                {
                    _inFlight[i].Failed = true;
                    chatFailed = true;
                    continue;
                }
                if (!accepted) timedOut++;
                _inFlight.RemoveAt(i);
            }

            for (var i = 0; i < snapshot.Nodes.Length; i++) SetNode(snapshot.Nodes[i]);
            Recompute();
            SetStatus(ConnectionStatus.Online);
            for (var i = 0; i < snapshot.Reports.Length; i++) AddReport(snapshot.Reports[i]);
            for (var i = 0; i < snapshot.ChatHistory.Length; i++) AddChat(snapshot.ChatHistory[i]);
            RecomputeChat();
            if (timedOut > 0) DispatchFailed?.Invoke(DispatchError.TimedOut);
            if (chatFailed) ChatFailed?.Invoke();

            // includes everything queued while offline
            for (var i = 0; i < _inFlight.Count; i++)
            {
                if (_inFlight[i].Failed) continue;
                _inFlight[i].Attempts = 0;
                Transmit(_inFlight[i]);
            }
        }

        private bool Settle(long key)
        {
            for (var i = 0; i < _inFlight.Count; i++)
            {
                if (_inFlight[i].Request.Key != key) continue;
                _inFlight.RemoveAt(i);
                return true;
            }
            return false;
        }

        private void SetNode(MapNode node)
        {
            if (ReferenceEquals(_nodes[node.Id], node)) return;
            _nodes[node.Id] = node;
            NodeChanged?.Invoke(node);
        }

        private void AddReport(BattleReport report)
        {
            for (var i = 0; i < _reports.Count; i++)
            {
                if (_reports[i].Id == report.Id) return;
            }
            _reports.Add(report);
            ReportReceived?.Invoke(report);
        }

        private void AddChat(ChatMessage message)
        {
            var index = _chatLog.Count;
            while (index > 0 && _chatLog[index - 1].Id > message.Id) index--;
            if (index > 0 && _chatLog[index - 1].Id == message.Id) return;
            _chatLog.Insert(index, message);
        }

        private void RecomputeChat()
        {
            _chat.Clear();
            FailedChatCount = 0;
            for (var i = 0; i < _chatLog.Count; i++) _chat.Add(new ChatEntry(_chatLog[i], ChatState.Delivered));
            for (var i = 0; i < _inFlight.Count; i++)
            {
                if (_inFlight[i].Draft == null) continue;
                if (_inFlight[i].Failed) FailedChatCount++;
                _chat.Add(new ChatEntry(_inFlight[i].Draft, _inFlight[i].Failed ? ChatState.Failed : ChatState.Pending));
            }
            ChatChanged?.Invoke();
        }

        private void Recompute()
        {
            var army = _confirmed.Army;
            _marches.Clear();
            for (var i = 0; i < _confirmed.Marches.Length; i++)
            {
                // the answer may have been lost, but the march is already there
                Settle(_confirmed.Marches[i].Key);
                _marches.Add(_confirmed.Marches[i]);
            }
            for (var i = 0; i < _inFlight.Count; i++)
            {
                if (_inFlight[i].Preview == null) continue;
                army -= _inFlight[i].Request.Army;
                _marches.Add(_inFlight[i].Preview);
            }
            AvailableArmy = army;
            PlayerChanged?.Invoke();
        }

        private void SetStatus(ConnectionStatus status)
        {
            if (Status == status) return;
            Status = status;
            StatusChanged?.Invoke(status);
        }
    }
}
