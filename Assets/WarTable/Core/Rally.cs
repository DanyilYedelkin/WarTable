using System;

namespace WarTable.Core
{
    public enum RallyState
    {
        Pending,
        Gathering,
        Marching,
        Won,
        Lost,
        Cancelled,
        TargetTaken
    }

    public enum RallyAction
    {
        None,
        Join,
        Leave,
        Cancel
    }

    public readonly struct RallyMember
    {
        public readonly int MemberId;
        public readonly Army Army;

        public RallyMember(int memberId, Army army)
        {
            MemberId = memberId;
            Army = army;
        }
    }

    public sealed class Rally
    {
        public readonly long Id;
        public readonly int LeaderId;
        public readonly int TargetId;
        public readonly Float2 From;
        public readonly double StartedAt;
        public readonly double DepartAt;
        public readonly RallyState State;
        public readonly RallyMember[] Members;
        public readonly Army Army;
        public readonly Army PlayerArmy;
        /// <summary>Only while the state is Marching.</summary>
        public readonly March March;

        public Rally(long id, int leaderId, int targetId, Float2 from, double startedAt, double departAt,
            RallyState state, RallyMember[] members, March march = null)
        {
            Id = id;
            LeaderId = leaderId;
            TargetId = targetId;
            From = from;
            StartedAt = startedAt;
            DepartAt = departAt;
            State = state;
            Members = members;
            March = march;
            foreach (var member in members)
            {
                Army += member.Army;
                if (member.MemberId == AllianceRoster.PlayerId) PlayerArmy = member.Army;
            }
        }

        public bool IsActive => State <= RallyState.Marching;
        public bool IsLedByPlayer => LeaderId == AllianceRoster.PlayerId;
        public bool HasPlayer => !PlayerArmy.IsEmpty;

        public RallyAction PlayerAction
        {
            get
            {
                if (State != RallyState.Gathering) return RallyAction.None;
                if (IsLedByPlayer) return RallyAction.Cancel;
                return HasPlayer ? RallyAction.Leave : RallyAction.Join;
            }
        }

        public Rally Join(RallyMember member)
        {
            var members = new RallyMember[Members.Length + 1];
            Members.CopyTo(members, 0);
            members[Members.Length] = member;
            return With(State, members, null);
        }

        public Rally Leave(int memberId) => With(State, Array.FindAll(Members, member => member.MemberId != memberId), null);

        public Rally Depart(Float2 target)
        {
            var arriveAt = DepartAt + March.TravelSeconds(From, target, Army);
            return With(RallyState.Marching, Members,
                new March(Id, TargetId, From, target, Army, default, MarchPhase.Rally, DepartAt, arriveAt));
        }

        public Rally End(RallyState state) => With(state, Members, null);

        private Rally With(RallyState state, RallyMember[] members, March march) =>
            new Rally(Id, LeaderId, TargetId, From, StartedAt, DepartAt, state, members, march);
    }
}
