using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public enum ConnectionStatus
    {
        Online,
        Offline,
        /// <summary>Connected, but the state on screen may be stale until a snapshot arrives.</summary>
        Syncing
    }

    /// <summary>
    /// Client-side state. What the UI sees is always "last confirmed server state + orders still in flight",
    /// computed from scratch. There is no undo code: a rollback is just an order leaving the in-flight list.
    /// </summary>
    public sealed class GameClient
    {
        private sealed class InFlight
        {
            public ClientRequest Request;
            public March Preview;
            public double SentAt;
            public int Attempts;
            public bool Abandoned;
        }

        private readonly IGameTransport _transport;
        private readonly MapNode[] _nodes;
        private readonly List<InFlight> _inFlight = new List<InFlight>();
        private readonly List<March> _marches = new List<March>();
        private readonly List<BattleReport> _reports = new List<BattleReport>();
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

        public int HomeId { get; }
        public ConnectionStatus Status { get; private set; } = ConnectionStatus.Syncing;
        public Army AvailableArmy { get; private set; }
        public ResourceBundle Resources => _confirmed.Resources;
        public int MarchSlots => _confirmed.MarchSlots;
        public IReadOnlyList<March> Marches => _marches;
        public IReadOnlyList<MapNode> Nodes => _nodes;
        public IReadOnlyList<BattleReport> Reports => _reports;

        public void Connect(double now)
        {
            _now = now;
            SetStatus(_transport.IsConnected ? ConnectionStatus.Syncing : ConnectionStatus.Offline);
            RequestSnapshot();
        }

        /// <summary>Applies the order at once and sends it in the background. Works offline as well: it goes out on reconnect.</summary>
        public DispatchError Dispatch(int nodeId, Army army)
        {
            var error = DispatchRules.Validate(_nodes, nodeId, army, AvailableArmy, _marches.Count, MarchSlots);
            if (error != DispatchError.None) return error;

            var key = _nextKey++;
            var from = _nodes[HomeId].Position;
            var to = _nodes[nodeId].Position;
            var order = new InFlight
            {
                Request = ClientRequest.Dispatch(key, nodeId, army),
                Preview = new March(key, nodeId, from, to, army, default, MarchPhase.Pending, _now,
                    _now + March.TravelSeconds(from, to, army))
            };
            _inFlight.Add(order);
            Transmit(order);
            Recompute();
            return DispatchError.None;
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

                // Silence is not a "no": the server may have accepted the order and only the answer was lost.
                // Ask for the truth instead of guessing.
                order.Abandoned = true;
                RequestSnapshot();
            }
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

            if (message.Sequence <= _sequence) return; // older than a snapshot we already have
            if (message.Kind == MessageKind.Heartbeat) return;

            // While a gap is open the sequence stays put, so the snapshot remains the only way to close it.
            if (message.Sequence == expected) _sequence = message.Sequence;
            _confirmed = message.State;

            var settled = message.Kind == MessageKind.DispatchResult && Settle(message.Key);
            if (message.Node != null) SetNode(message.Node);
            Recompute();
            if (settled && message.Error != DispatchError.None) DispatchFailed?.Invoke(message.Error);
            if (message.Report != null) AddReport(message.Report);
        }

        private void ApplySnapshot(ServerMessage snapshot)
        {
            if (snapshot.Sequence < _sequence) return;

            _awaitingSnapshot = false;
            _sequence = snapshot.Sequence;
            _confirmed = snapshot.State;

            var timedOut = 0;
            for (var i = _inFlight.Count - 1; i >= 0; i--)
            {
                var accepted = Array.IndexOf(snapshot.AcceptedKeys, _inFlight[i].Request.Key) >= 0;
                if (!accepted && !_inFlight[i].Abandoned) continue;
                if (!accepted) timedOut++;
                _inFlight.RemoveAt(i);
            }

            for (var i = 0; i < snapshot.Nodes.Length; i++) SetNode(snapshot.Nodes[i]);
            Recompute();
            SetStatus(ConnectionStatus.Online);
            for (var i = 0; i < snapshot.Reports.Length; i++) AddReport(snapshot.Reports[i]);
            if (timedOut > 0) DispatchFailed?.Invoke(DispatchError.TimedOut);

            // Orders made while offline go out now, on top of a state we trust.
            for (var i = 0; i < _inFlight.Count; i++)
            {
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

        private void Recompute()
        {
            var army = _confirmed.Army;
            _marches.Clear();
            for (var i = 0; i < _confirmed.Marches.Length; i++)
            {
                // Seeing our key in the server state is as good as the answer itself, which may have been lost.
                Settle(_confirmed.Marches[i].Key);
                _marches.Add(_confirmed.Marches[i]);
            }
            for (var i = 0; i < _inFlight.Count; i++)
            {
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
