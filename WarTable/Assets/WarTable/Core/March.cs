using System;

namespace WarTable.Core
{
    public enum MarchPhase
    {
        /// <summary>Shown optimistically, not confirmed by the server yet.</summary>
        Pending,
        Outbound,
        Returning
    }

    public sealed class March
    {
        /// <summary>Client-generated idempotency key. The same key sent twice is still one march.</summary>
        public readonly long Key;
        public readonly int TargetId;
        public readonly Float2 From;
        public readonly Float2 To;
        public readonly Army Army;
        public readonly ResourceBundle Loot;
        public readonly MarchPhase Phase;
        public readonly double StartAt;
        public readonly double EndAt;

        public March(long key, int targetId, Float2 from, Float2 to, Army army, ResourceBundle loot,
            MarchPhase phase, double startAt, double endAt)
        {
            Key = key;
            TargetId = targetId;
            From = from;
            To = to;
            Army = army;
            Loot = loot;
            Phase = phase;
            StartAt = startAt;
            EndAt = endAt;
        }

        /// <summary>0..1 along the current leg.</summary>
        public float Progress(double now)
        {
            if (Phase == MarchPhase.Pending || EndAt <= StartAt) return 0;
            return (float)Math.Max(0, Math.Min(1, (now - StartAt) / (EndAt - StartAt)));
        }

        public double SecondsLeft(double now) => Math.Max(0, EndAt - now);

        public Float2 PositionAt(double now)
        {
            var t = Progress(now);
            return Phase == MarchPhase.Returning ? Float2.Lerp(To, From, t) : Float2.Lerp(From, To, t);
        }

        public static double TravelSeconds(Float2 from, Float2 to, Army army)
        {
            var speed = army.Speed;
            return speed > 0 ? Math.Max(2, Float2.Distance(from, to) / speed) : 0;
        }
    }

    public sealed class BattleReport
    {
        public readonly int Id;
        public readonly int NodeId;
        public readonly bool Victory;
        public readonly Army Attacker;
        public readonly Army Defender;
        public readonly Army AttackerLosses;
        public readonly Army DefenderLosses;
        public readonly ResourceBundle Loot;

        public BattleReport(int id, int nodeId, Army attacker, Army defender, BattleOutcome outcome, ResourceBundle loot)
        {
            Id = id;
            NodeId = nodeId;
            Victory = outcome.AttackerWon;
            Attacker = attacker;
            Defender = defender;
            AttackerLosses = outcome.AttackerLosses;
            DefenderLosses = outcome.DefenderLosses;
            Loot = loot;
        }
    }
}
