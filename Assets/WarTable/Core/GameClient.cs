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
            public March March;
            public Rally Rally;
            public ChatMessage Draft;
            public double SentAt;
            public int Attempts;
            /// <summary>Unlike Attempts, never starts again.</summary>
            public int Transmissions;
            public bool Abandoned;
            public bool Failed;
        }

        private readonly IGameTransport _transport;
        private readonly MapNode[] _nodes;
        private readonly List<InFlight> _inFlight = new List<InFlight>();
        private readonly List<March> _marches = new List<March>();
        private readonly List<Rally> _rallies = new List<Rally>();
        private readonly List<BattleReport> _reports = new List<BattleReport>();
        private readonly List<ChatMessage> _chatLog = new List<ChatMessage>();
        private readonly List<ChatEntry> _chat = new List<ChatEntry>();
        private readonly double _timeout;
        private readonly int _maxAttempts;
        private readonly NetworkLog _log;

        private PlayerState _confirmed;
        private long _sequence;
        private long _nextKey;
        private double _now;
        private double _snapshotSentAt;
        private bool _awaitingSnapshot;
        private int _snapshotAttempts;

        public GameClient(IGameTransport transport, WorldData world, long firstKey = 1, double timeout = 2, int maxAttempts = 4,
            NetworkLog log = null)
        {
            _transport = transport;
            _nodes = (MapNode[])world.Nodes.Clone();
            _nextKey = firstKey;
            _timeout = timeout;
            _maxAttempts = maxAttempts;
            _log = log;
            HomeId = world.HomeId;
            _confirmed = new PlayerState(default, default, Array.Empty<March>(), Array.Empty<Rally>(), 0, Array.Empty<March>());

            transport.ConnectionChanged += OnConnectionChanged;
            transport.MessageReceived += OnMessage;
        }

        public event Action PlayerChanged;
        /// <summary>The node before and after the change.</summary>
        public event Action<MapNode, MapNode> NodeChanged;
        public event Action<BattleReport> ReportReceived;
        public event Action<ConnectionStatus> StatusChanged;
        public event Action<OrderError> OrderFailed;
        public event Action ChatChanged;
        public event Action ChatFailed;

        public int HomeId { get; }
        public ConnectionStatus Status { get; private set; } = ConnectionStatus.Syncing;
        public Army AvailableArmy { get; private set; }
        /// <summary>At home and on the way.</summary>
        public Army TotalArmy
        {
            get
            {
                var total = AvailableArmy;
                for (var i = 0; i < _marches.Count; i++) total += _marches[i].Army;
                for (var i = 0; i < _rallies.Count; i++)
                {
                    if (_rallies[i].IsActive) total += _rallies[i].PlayerArmy;
                }
                return total;
            }
        }
        public ResourceBundle Resources => _confirmed.Resources;
        public int MarchSlots => _confirmed.MarchSlots;
        public int UsedSlots => DispatchRules.CountUsedSlots(_marches, _rallies);
        public IReadOnlyList<March> Marches => _marches;
        public IReadOnlyList<Rally> Rallies => _rallies;
        /// <summary>Armies of other players.</summary>
        public IReadOnlyList<March> Traffic => _confirmed.Traffic;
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

        public OrderError Dispatch(int nodeId, Army army)
        {
            var error = DispatchRules.Validate(_nodes, nodeId, army, AvailableArmy, UsedSlots, MarchSlots, _now);
            if (error != OrderError.None) return error;

            var key = _nextKey++;
            var from = _nodes[HomeId].Position;
            var to = _nodes[nodeId].Position;
            Submit(new InFlight
            {
                Request = ClientRequest.Dispatch(key, nodeId, army),
                March = new March(key, nodeId, from, to, army, default, MarchPhase.Pending, _now,
                    _now + March.TravelSeconds(from, to, army))
            });
            Recompute();
            return OrderError.None;
        }

        public OrderError Recall(long marchKey)
        {
            if (IsRecalling(marchKey)) return OrderError.InProgress;
            var error = DispatchRules.ValidateRecall(_marches, marchKey);
            if (error != OrderError.None) return error;

            Submit(new InFlight { Request = ClientRequest.Recall(_nextKey++, marchKey) });
            Recompute();
            return OrderError.None;
        }

        public bool IsRecalling(long marchKey) => _inFlight.Exists(order => order.Request.MarchKey == marchKey);

        public OrderError StartRally(int nodeId, Army army, int gatherSeconds)
        {
            var error = RallyRules.ValidateStart(_nodes, nodeId, gatherSeconds, army, AvailableArmy, _rallies, UsedSlots, MarchSlots, _now);
            if (error != OrderError.None) return error;

            var key = _nextKey++;
            Submit(new InFlight
            {
                Request = ClientRequest.StartRally(key, nodeId, army, gatherSeconds),
                Rally = new Rally(key, AllianceRoster.PlayerId, nodeId, _nodes[HomeId].Position, _now, _now + gatherSeconds,
                    RallyState.Pending, new[] { new RallyMember(AllianceRoster.PlayerId, army) })
            });
            Recompute();
            return OrderError.None;
        }

        public OrderError JoinRally(long rallyId, Army army)
        {
            if (IsSendingRallyOrder(rallyId)) return OrderError.InProgress;
            var error = RallyRules.ValidateJoin(FindRally(rallyId), army, AvailableArmy, UsedSlots, MarchSlots);
            if (error != OrderError.None) return error;

            Submit(new InFlight { Request = ClientRequest.JoinRally(_nextKey++, rallyId, army) });
            Recompute();
            return OrderError.None;
        }

        public OrderError LeaveRally(long rallyId)
        {
            if (IsSendingRallyOrder(rallyId)) return OrderError.InProgress;
            var error = RallyRules.ValidateLeave(FindRally(rallyId));
            if (error != OrderError.None) return error;

            Submit(new InFlight { Request = ClientRequest.LeaveRally(_nextKey++, rallyId) });
            Recompute();
            return OrderError.None;
        }

        public Rally FindRally(long id) => RallyRules.Find(_rallies, id);

        /// <summary>One order per rally at a time: with packet loss a leave could overtake the join before it.</summary>
        public bool IsSendingRallyOrder(long rallyId)
        {
            for (var i = 0; i < _inFlight.Count; i++)
            {
                if (_inFlight[i].Request.RallyId == rallyId) return true;
            }
            return false;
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
            order.Transmissions++;
            _log?.RequestSent(order.Request, order.Transmissions, _now);
            _transport.Send(order.Request);
        }

        private void RequestSnapshot()
        {
            _awaitingSnapshot = true;
            _snapshotSentAt = _now;
            var request = ClientRequest.Snapshot();
            _log?.RequestSent(request, ++_snapshotAttempts, _now);
            _transport.Send(request);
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
            if (!_inFlight.Exists(order => order.Request.Key == message.Key)) _log?.MessageReceived(message, _now);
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

            var settled = message.Kind == MessageKind.OrderResult && Settle(message.Key, message.Error);
            if (message.Chat != null) Settle(message.Key);
            if (message.Node != null) SetNode(message.Node);
            Recompute();
            if (settled && message.Error != OrderError.None) OrderFailed?.Invoke(message.Error);
            if (message.Report != null) AddReport(message.Report);
            if (message.Chat == null) return;
            AddChat(message.Chat);
            RecomputeChat();
        }

        private void ApplySnapshot(ServerMessage snapshot)
        {
            if (snapshot.Sequence < _sequence) return;

            _awaitingSnapshot = false;
            _snapshotAttempts = 0;
            _sequence = snapshot.Sequence;
            _confirmed = snapshot.State;

            var timedOut = 0;
            var chatFailed = false;
            for (var i = _inFlight.Count - 1; i >= 0; i--)
            {
                var accepted = Array.IndexOf(snapshot.AcceptedKeys, _inFlight[i].Request.Key) >= 0;
                if (!accepted && (!_inFlight[i].Abandoned || _inFlight[i].Failed)) continue;
                LogSettled(_inFlight[i], accepted ? NetworkState.Confirmed : NetworkState.NoAnswer);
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
            if (timedOut > 0) OrderFailed?.Invoke(OrderError.TimedOut);
            if (chatFailed) ChatFailed?.Invoke();

            // includes everything queued while offline
            for (var i = 0; i < _inFlight.Count; i++)
            {
                if (_inFlight[i].Failed) continue;
                _inFlight[i].Attempts = 0;
                Transmit(_inFlight[i]);
            }
        }

        private bool Settle(long key, OrderError error = OrderError.None)
        {
            for (var i = 0; i < _inFlight.Count; i++)
            {
                if (_inFlight[i].Request.Key != key) continue;
                LogSettled(_inFlight[i], error == OrderError.None ? NetworkState.Confirmed : NetworkState.Rejected);
                _inFlight.RemoveAt(i);
                return true;
            }
            return false;
        }

        private void LogSettled(InFlight order, NetworkState state) =>
            _log?.RequestSettled(order.Request, order.Transmissions, state, _now);

        private void SetNode(MapNode node)
        {
            var before = _nodes[node.Id];
            if (ReferenceEquals(before, node)) return;
            _nodes[node.Id] = node;
            NodeChanged?.Invoke(before, node);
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
            _marches.Clear();
            _rallies.Clear();
            for (var i = 0; i < _confirmed.Marches.Length; i++)
            {
                // the answer may have been lost, but the march is already there
                Settle(_confirmed.Marches[i].Key);
                _marches.Add(_confirmed.Marches[i]);
            }
            for (var i = 0; i < _confirmed.Rallies.Length; i++)
            {
                Settle(_confirmed.Rallies[i].Id);
                _rallies.Add(_confirmed.Rallies[i]);
            }

            AvailableArmy = _confirmed.Army;
            for (var i = 0; i < _inFlight.Count; i++) Preview(_inFlight[i]);
            PlayerChanged?.Invoke();
        }

        private void Preview(InFlight order)
        {
            var request = order.Request;
            switch (request.Kind)
            {
                case RequestKind.Dispatch:
                    AvailableArmy -= request.Army;
                    _marches.Add(order.March);
                    return;
                case RequestKind.StartRally:
                    AvailableArmy -= request.Army;
                    _rallies.Add(order.Rally);
                    return;
                case RequestKind.JoinRally:
                case RequestKind.LeaveRally:
                    PreviewMembership(request);
                    return;
            }
        }

        private void PreviewMembership(in ClientRequest request)
        {
            var index = 0;
            while (index < _rallies.Count && _rallies[index].Id != request.RallyId) index++;
            if (index == _rallies.Count) return;

            // the confirmed state may already include the order if only its answer was lost
            var rally = _rallies[index];
            if (request.Kind == RequestKind.JoinRally)
            {
                if (rally.PlayerAction != RallyAction.Join) return;
                AvailableArmy -= request.Army;
                _rallies[index] = rally.Join(new RallyMember(AllianceRoster.PlayerId, request.Army));
                return;
            }

            if (RallyRules.ValidateLeave(rally) != OrderError.None) return;
            AvailableArmy += rally.PlayerArmy;
            _rallies[index] = rally.IsLedByPlayer ? rally.End(RallyState.Cancelled) : rally.Leave(AllianceRoster.PlayerId);
        }

        private void SetStatus(ConnectionStatus status)
        {
            if (Status == status) return;
            Status = status;
            StatusChanged?.Invoke(status);
        }
    }
}
