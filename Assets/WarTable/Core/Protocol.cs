using System;

namespace WarTable.Core
{
    public enum OrderError
    {
        None,
        EmptyArmy,
        NotEnoughTroops,
        NoFreeSlot,
        InvalidTarget,
        TimedOut,
        TooLate,
        InProgress,
        Shielded,
        CannotRecall
    }

    public enum RequestKind
    {
        Dispatch,
        StartRally,
        JoinRally,
        LeaveRally,
        Recall,
        Chat,
        Snapshot
    }

    public readonly struct ClientRequest
    {
        public readonly RequestKind Kind;
        public readonly long Key;
        public readonly int NodeId;
        public readonly Army Army;
        public readonly string Text;
        public readonly long RallyId;
        public readonly int GatherSeconds;
        public readonly long MarchKey;

        private ClientRequest(RequestKind kind, long key = 0, int nodeId = 0, Army army = default, string text = null,
            long rallyId = 0, int gatherSeconds = 0, long marchKey = 0)
        {
            Kind = kind;
            Key = key;
            NodeId = nodeId;
            Army = army;
            Text = text;
            RallyId = rallyId;
            GatherSeconds = gatherSeconds;
            MarchKey = marchKey;
        }

        public static ClientRequest Dispatch(long key, int nodeId, Army army) =>
            new ClientRequest(RequestKind.Dispatch, key, nodeId, army);

        /// <summary>The key becomes the id of the rally.</summary>
        public static ClientRequest StartRally(long key, int nodeId, Army army, int gatherSeconds) =>
            new ClientRequest(RequestKind.StartRally, key, nodeId, army, rallyId: key, gatherSeconds: gatherSeconds);

        public static ClientRequest JoinRally(long key, long rallyId, Army army) =>
            new ClientRequest(RequestKind.JoinRally, key, army: army, rallyId: rallyId);

        /// <summary>Cancels the rally if the leader leaves.</summary>
        public static ClientRequest LeaveRally(long key, long rallyId) =>
            new ClientRequest(RequestKind.LeaveRally, key, rallyId: rallyId);

        public static ClientRequest Recall(long key, long marchKey) =>
            new ClientRequest(RequestKind.Recall, key, marchKey: marchKey);

        public static ClientRequest Chat(long key, string text) => new ClientRequest(RequestKind.Chat, key, text: text);

        public static ClientRequest Snapshot() => new ClientRequest(RequestKind.Snapshot);
    }

    public sealed class PlayerState
    {
        public readonly Army Army;
        public readonly ResourceBundle Resources;
        public readonly March[] Marches;
        public readonly Rally[] Rallies;
        public readonly int MarchSlots;
        /// <summary>Armies of other players.</summary>
        public readonly March[] Traffic;

        public PlayerState(Army army, ResourceBundle resources, March[] marches, Rally[] rallies, int marchSlots, March[] traffic)
        {
            Army = army;
            Resources = resources;
            Marches = marches;
            Rallies = rallies;
            MarchSlots = marchSlots;
            Traffic = traffic;
        }
    }

    public enum MessageKind
    {
        /// <summary>Carries the latest sequence number, so losing the last message is noticed too.</summary>
        Heartbeat,
        OrderResult,
        BattleFinished,
        MarchReturned,
        MarchArrived,
        RallyChanged,
        /// <summary>Something that other players did.</summary>
        WorldChanged,
        ChatPosted,
        Snapshot
    }

    public sealed class ServerMessage
    {
        public MessageKind Kind;
        public long Sequence;
        public PlayerState State;

        // OrderResult, ChatPosted
        public long Key;
        public OrderError Error;

        // BattleFinished, WorldChanged
        public MapNode Node;
        public BattleReport Report;

        // ChatPosted
        public ChatMessage Chat;

        // Snapshot
        public MapNode[] Nodes = Array.Empty<MapNode>();
        public BattleReport[] Reports = Array.Empty<BattleReport>();
        public ChatMessage[] ChatHistory = Array.Empty<ChatMessage>();
        public long[] AcceptedKeys = Array.Empty<long>();
    }

    public interface IGameTransport
    {
        bool IsConnected { get; }
        event Action<bool> ConnectionChanged;
        event Action<ServerMessage> MessageReceived;
        void Send(in ClientRequest request);
    }
}
