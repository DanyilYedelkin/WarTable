using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>Plays the other members: they join rallies and start their own.</summary>
    internal sealed class RallyScript
    {
        private const int Candidates = 60;
        private const int NearbyTargets = 8;
        private const int MemberGatherSeconds = 45;
        private const float BaseDistance = 8f;

        private readonly AllianceRoster _roster;
        private readonly float _worldSize;
        private readonly double _interval;
        private readonly Random _random;
        private readonly List<(double DueAt, long RallyId, RallyMember Member)> _arrivals =
            new List<(double, long, RallyMember)>();
        private double? _nextStartAt;
        private long _lastId;

        /// <param name="interval">Seconds between rallies started by members. 0 turns them off.</param>
        public RallyScript(AllianceRoster roster, float worldSize, double interval, int seed)
        {
            _roster = roster;
            _worldSize = worldSize;
            _interval = interval;
            _random = new Random(seed);
        }

        public void Invite(Rally rally, Army garrison)
        {
            var taken = new HashSet<int> { AllianceRoster.PlayerId, rally.LeaderId };
            for (var at = rally.StartedAt + 3 + _random.NextDouble() * 4; at < rally.DepartAt - 1; at += 8 + _random.NextDouble() * 6)
            {
                var memberId = PickMember();
                if (taken.Add(memberId)) _arrivals.Add((at, rally.Id, new RallyMember(memberId, Troops(garrison, _random.Next(12, 26)))));
            }
        }

        public bool TryGetArrival(long rallyId, double now, out RallyMember member)
        {
            for (var i = 0; i < _arrivals.Count; i++)
            {
                if (_arrivals[i].RallyId != rallyId || _arrivals[i].DueAt > now) continue;
                member = _arrivals[i].Member;
                _arrivals.RemoveAt(i);
                return true;
            }
            member = default;
            return false;
        }

        public void Forget(long rallyId) => _arrivals.RemoveAll(arrival => arrival.RallyId == rallyId);

        public Rally TryStart(double now, IReadOnlyList<MapNode> nodes, Float2 home, IReadOnlyList<Rally> rallies)
        {
            if (_interval <= 0) return null;
            _nextStartAt ??= now + _interval / 4;
            for (var i = 0; i < rallies.Count; i++)
            {
                if (rallies[i].IsActive && !rallies[i].IsLedByPlayer) _nextStartAt = now + _interval;
            }
            if (now < _nextStartAt) return null;

            _nextStartAt = now + _interval;
            var target = PickTarget(nodes, home, rallies);
            if (target == null) return null;

            var leader = new RallyMember(PickMember(), Troops(target.Garrison, 45));
            return new Rally(--_lastId, leader.MemberId, target.Id, PickBase(target.Position), now, now + MemberGatherSeconds,
                RallyState.Gathering, new[] { leader });
        }

        private MapNode PickTarget(IReadOnlyList<MapNode> nodes, Float2 home, IReadOnlyList<Rally> rallies)
        {
            var targets = new List<MapNode>();
            foreach (var node in nodes)
            {
                if (node.Owner == NodeOwner.Enemy && RallyRules.FindActive(rallies, node.Id) == null) targets.Add(node);
            }
            if (targets.Count == 0) return null;
            targets.Sort((a, b) => Float2.Distance(a.Position, home).CompareTo(Float2.Distance(b.Position, home)));
            return targets[_random.Next(Math.Min(NearbyTargets, targets.Count))];
        }

        private int PickMember()
        {
            var index = _random.Next(Math.Min(Candidates, _roster.Count));
            if (_roster[index].Id == AllianceRoster.PlayerId) index = (index + 1) % _roster.Count;
            return _roster[index].Id;
        }

        private Float2 PickBase(Float2 target)
        {
            var angle = _random.NextDouble() * Math.PI * 2;
            var position = target + new Float2((float)Math.Cos(angle), (float)Math.Sin(angle)) * BaseDistance;
            return new Float2(Math.Clamp(position.X, 3, _worldSize - 3), Math.Clamp(position.Y, 3, _worldSize - 3));
        }

        private static Army Troops(Army garrison, int percent)
        {
            var army = ArmyPlanner.Share(garrison, percent, 100);
            return army.IsEmpty ? new Army(10, 0, 0, 0) : army;
        }
    }
}
