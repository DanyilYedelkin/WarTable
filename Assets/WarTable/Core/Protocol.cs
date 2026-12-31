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

        private ClientRequest(RequestKind kind, long key, int nodeId, Army army, string text)
        {
            Kind = kind;
            Key = key;
            NodeId = nodeId;
            Army = army;
            Text = text;
        }

        public static ClientRequest Dispatch(long key, int nodeId, Army army) =>
            new ClientRequest(RequestKind.Dispatch, key, nodeId, army, null);

        public static ClientRequest Chat(long key, string text) => new ClientRequest(RequestKind.Chat, key, 0, default, text);

        public static ClientRequest Snapshot() => new ClientRequest(RequestKind.Snapshot, 0, 0, default, null);
    }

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
        /// <summary>Carries the latest sequence number, so losing the last message is noticed too.</summary>
        Heartbeat,
        DispatchResult,
        BattleFinished,
        MarchReturned,
        ChatPosted,
        Snapshot
    }

    public sealed class ServerMessage
    {
        public MessageKind Kind;
        public long Sequence;
        public PlayerState State;

        // DispatchResult, ChatPosted
        public long Key;
        public DispatchError Error;

        // BattleFinished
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
