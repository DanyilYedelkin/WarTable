using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    public enum NetworkState
    {
        Sent,
        Retried,
        Lost,
        /// <summary>The server ran the request.</summary>
        Executed,
        /// <summary>The server already knew the key and only answered again.</summary>
        Repeated,
        Confirmed,
        Rejected,
        NoAnswer,
        /// <summary>A server message that answers no request in flight.</summary>
        Received
    }

    public readonly struct NetworkEvent
    {
        /// <summary>Grows by one with every event.</summary>
        public readonly long Id;
        public readonly double Time;
        /// <summary>Null for server messages.</summary>
        public readonly RequestKind? Request;
        public readonly MessageKind Message;
        /// <summary>Zero if there is no key.</summary>
        public readonly long Key;
        /// <summary>
        /// The number of the transmission of a request, zero if it is unknown: the server doesn't get it.
        /// For messages, how many equal ones came in a row.
        /// </summary>
        public readonly int Repeat;
        public readonly NetworkState State;

        internal NetworkEvent(long id, double time, RequestKind? request, MessageKind message, long key, int repeat, NetworkState state)
        {
            Id = id;
            Time = time;
            Request = request;
            Message = message;
            Key = key;
            Repeat = repeat;
            State = state;
        }

        public bool IsProblem => State == NetworkState.Lost || State == NetworkState.Rejected || State == NetworkState.NoAnswer;
        internal bool IsTransmission => State == NetworkState.Sent || State == NetworkState.Retried;

        internal NetworkEvent With(NetworkState state) => new NetworkEvent(Id, Time, Request, Message, Key, Repeat, state);
    }

    /// <summary>
    /// The latest network events, written by both the client and the simulated server. Heartbeats are left out.
    /// A real client would not know what was lost or what the server did with a repeated request.
    /// </summary>
    public sealed class NetworkLog
    {
        public const int DefaultCapacity = 200;

        private readonly NetworkEvent[] _events;
        private long _total;

        public NetworkLog(int capacity = DefaultCapacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            _events = new NetworkEvent[capacity];
        }

        public int Capacity => _events.Length;
        public int Count => (int)Math.Min(_total, _events.Length);
        /// <summary>Changes with every new event and every change of an old one.</summary>
        public int Version { get; private set; }

        // snapshots are not counted, they have no key and can be repeated safely
        public int Requests { get; private set; }
        public int Transmissions { get; private set; }
        public int Executed { get; private set; }
        public int Repeated { get; private set; }

        /// <summary>Newest first.</summary>
        public void CopyTo(List<NetworkEvent> target, bool onlyProblems)
        {
            target.Clear();
            for (var i = 0; i < Count; i++)
            {
                var entry = _events[SlotOf(_total - i)];
                if (!onlyProblems || entry.IsProblem) target.Add(entry);
            }
        }

        public void RequestSent(in ClientRequest request, int attempt, double now)
        {
            Add(now, request.Kind, default, request.Key, attempt, attempt > 1 ? NetworkState.Retried : NetworkState.Sent);
            if (request.Kind == RequestKind.Snapshot) return;
            Transmissions++;
            if (attempt == 1) Requests++;
        }

        public void RequestSettled(in ClientRequest request, int attempt, NetworkState state, double now) =>
            Add(now, request.Kind, default, request.Key, attempt, state);

        /// <summary>Marks the latest transmission instead of adding an event.</summary>
        public void RequestLost(in ClientRequest request)
        {
            for (var i = 0; i < Count; i++)
            {
                ref var entry = ref _events[SlotOf(_total - i)];
                if (entry.Request != request.Kind || entry.Key != request.Key || !entry.IsTransmission) continue;
                entry = entry.With(NetworkState.Lost);
                Version++;
                return;
            }
        }

        public void RequestHandled(in ClientRequest request, bool isRepeated, double now)
        {
            Add(now, request.Kind, default, request.Key, 0, isRepeated ? NetworkState.Repeated : NetworkState.Executed);
            if (isRepeated) Repeated++;
            else Executed++;
        }

        public void MessageLost(ServerMessage message, double now) => AddMessage(message, NetworkState.Lost, now);
        public void MessageReceived(ServerMessage message, double now) => AddMessage(message, NetworkState.Received, now);

        private void AddMessage(ServerMessage message, NetworkState state, double now)
        {
            if (message.Kind == MessageKind.Heartbeat) return;
            if (_total > 0)
            {
                // other players change the world all the time and would push everything else out
                ref var last = ref _events[SlotOf(_total)];
                if (last.Request == null && last.Message == message.Kind && last.Key == message.Key && last.State == state)
                {
                    last = new NetworkEvent(last.Id, now, null, message.Kind, message.Key, last.Repeat + 1, state);
                    Version++;
                    return;
                }
            }
            Add(now, null, message.Kind, message.Key, 1, state);
        }

        private void Add(double now, RequestKind? request, MessageKind message, long key, int repeat, NetworkState state)
        {
            _total++;
            _events[SlotOf(_total)] = new NetworkEvent(_total, now, request, message, key, repeat, state);
            Version++;
        }

        private int SlotOf(long id) => (int)((id - 1) % _events.Length);
    }
}
