using System;

namespace WarTable.Core
{
    public enum DispatchError
    {
        None,
        EmptyArmy,
        NotEnoughTroops,
        NoFreeSlot,
        InvalidTarget,
        TimedOut
    }

    public enum RequestKind
    {
        Dispatch,
        Snapshot
    }

    public readonly struct ClientRequest
    {
        public readonly RequestKind Kind;
        public readonly long Key;
        public readonly int NodeId;
        public readonly Army Army;

        private ClientRequest(RequestKind kind, long key, int nodeId, Army army)
        {
            Kind = kind;
            Key = key;
            NodeId = nodeId;
            Army = army;
        }

        public static ClientRequest Dispatch(long key, int nodeId, Army army) =>
            new ClientRequest(RequestKind.Dispatch, key, nodeId, army);

        public static ClientRequest Snapshot() => new ClientRequest(RequestKind.Snapshot, 0, 0, default);
    }

    /// <summary>
    /// The complete player state. Small enough to travel with every message,
    /// which removes a whole class of "missed one delta" bugs.
    /// </summary>
    public sealed class PlayerState
    {
        public readonly Army Army;
        public readonly ResourceBundle Resources;
        public readonly March[] Marches;
        public readonly int MarchSlots;

        public PlayerState(Army army, ResourceBundle resources, March[] marches, int marchSlots)
        {
            Army = army;
            Resources = resources;
            Marches = marches;
            MarchSlots = marchSlots;
        }
    }

    public enum MessageKind
    {
        /// <summary>Repeats the latest sequence number, so a lost final message is noticed too.</summary>
        Heartbeat,
        DispatchResult,
        BattleFinished,
        MarchReturned,
        Snapshot
    }

    public sealed class ServerMessage
    {
        public MessageKind Kind;
        public long Sequence;
        public PlayerState State;

        // DispatchResult
        public long Key;
        public DispatchError Error;

        // BattleFinished
        public MapNode Node;
        public BattleReport Report;

        // Snapshot
        public MapNode[] Nodes = Array.Empty<MapNode>();
        public BattleReport[] Reports = Array.Empty<BattleReport>();
        public long[] AcceptedKeys = Array.Empty<long>();
    }

    /// <summary>The only thing the client knows about the network. Replace FakeServer with a socket and nothing above changes.</summary>
    public interface IGameTransport
    {
        bool IsConnected { get; }
        event Action<bool> ConnectionChanged;
        event Action<ServerMessage> MessageReceived;
        void Send(in ClientRequest request);
    }
}
