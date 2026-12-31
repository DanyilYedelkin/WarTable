using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>The server's side of the game: troops, marches, battles and rallies. Knows nothing about the network.</summary>
    internal sealed class GameSimulation
    {
        private const int ReportHistory = 20;
        private const int RallyHistory = 20;
        private const int MarchSlots = 3;

        private readonly List<March> _marches = new List<March>();
        private readonly List<Rally> _rallies = new List<Rally>();
        private readonly List<BattleReport> _reports = new List<BattleReport>();
        private readonly MapNode[] _nodes;
        private readonly Float2 _home;
        private readonly RallyScript _script;
        private readonly Random _random;

        private Army _army;
        private ResourceBundle _resources;
        private double _now;
        private int _nextReportId = 1;

        public GameSimulation(WorldData world, Army army, ResourceBundle resources, int seed, RallyScript script)
        {
            _nodes = (MapNode[])world.Nodes.Clone();
            _home = world.Nodes[world.HomeId].Position;
            _army = army;
            _resources = resources;
            _random = new Random(seed);
            _script = script;
        }

        public event Action<ServerMessage> Changed;
        public event Action<Rally> RallyStarted;

        public int AcceptedDispatches { get; private set; }
        public IReadOnlyList<Rally> Rallies => _rallies;

        private int UsedSlots => DispatchRules.CountUsedSlots(_marches, _rallies);

        public PlayerState CaptureState() => new PlayerState(_army, _resources, _marches.ToArray(), _rallies.ToArray(), MarchSlots);
        public MapNode[] CaptureNodes() => (MapNode[])_nodes.Clone();
        public BattleReport[] CaptureReports() => _reports.ToArray();

        public OrderError Execute(in ClientRequest request)
        {
            switch (request.Kind)
            {
                case RequestKind.Dispatch: return Dispatch(request);
                case RequestKind.StartRally: return StartRally(request);
                case RequestKind.JoinRally: return JoinRally(request);
                case RequestKind.LeaveRally: return LeaveRally(request);
                default: throw new ArgumentOutOfRangeException(nameof(request));
            }
        }

        public void Tick(double now)
        {
            _now = now;
            for (var i = 0; i < _rallies.Count; i++)
            {
                if (_rallies[i].IsActive) AdvanceRally(i);
            }
            var started = _script?.TryStart(now, _nodes, _home, _rallies);
            if (started != null) AddRally(started);
            AdvanceMarches();
        }

        private OrderError Dispatch(in ClientRequest request)
        {
            var error = DispatchRules.Validate(_nodes, request.NodeId, request.Army, _army, UsedSlots, MarchSlots);
            if (error != OrderError.None) return error;

            var to = _nodes[request.NodeId].Position;
            _army -= request.Army;
            _marches.Add(new March(request.Key, request.NodeId, _home, to, request.Army, default,
                MarchPhase.Outbound, _now, _now + March.TravelSeconds(_home, to, request.Army)));
            AcceptedDispatches++;
            return OrderError.None;
        }

        private OrderError StartRally(in ClientRequest request)
        {
            var error = RallyRules.ValidateStart(_nodes, request.NodeId, request.GatherSeconds, request.Army, _army, _rallies, UsedSlots, MarchSlots);
            if (error != OrderError.None) return error;

            _army -= request.Army;
            AddRally(new Rally(request.RallyId, AllianceRoster.PlayerId, request.NodeId, _home, _now, _now + request.GatherSeconds,
                RallyState.Gathering, new[] { new RallyMember(AllianceRoster.PlayerId, request.Army) }));
            return OrderError.None;
        }

        private OrderError JoinRally(in ClientRequest request)
        {
            var index = IndexOfRally(request.RallyId);
            var rally = index >= 0 ? _rallies[index] : null;
            var error = RallyRules.ValidateJoin(rally, request.Army, _army, UsedSlots, MarchSlots);
            if (error != OrderError.None) return error;

            _army -= request.Army;
            _rallies[index] = rally.Join(new RallyMember(AllianceRoster.PlayerId, request.Army));
            return OrderError.None;
        }

        private OrderError LeaveRally(in ClientRequest request)
        {
            var index = IndexOfRally(request.RallyId);
            var rally = index >= 0 ? _rallies[index] : null;
            var error = RallyRules.ValidateLeave(rally);
            if (error != OrderError.None) return error;

            if (rally.IsLedByPlayer)
            {
                Disband(index, RallyState.Cancelled);
                return OrderError.None;
            }
            _army += rally.PlayerArmy;
            _rallies[index] = rally.Leave(AllianceRoster.PlayerId);
            return OrderError.None;
        }

        private void AddRally(Rally rally)
        {
            if (_rallies.Count >= RallyHistory)
            {
                var oldest = _rallies.FindIndex(old => !old.IsActive);
                if (oldest >= 0) _rallies.RemoveAt(oldest);
            }
            _rallies.Add(rally);
            _script?.Invite(rally, _nodes[rally.TargetId].Garrison);
            RallyStarted?.Invoke(rally);
        }

        private int IndexOfRally(long id) => _rallies.FindIndex(rally => rally.Id == id);

        private void AdvanceRally(int index)
        {
            var target = _nodes[_rallies[index].TargetId];
            if (_rallies[index].State == RallyState.Gathering)
            {
                while (_script != null && _script.TryGetArrival(_rallies[index].Id, _now, out var member))
                {
                    _rallies[index] = _rallies[index].Join(member);
                    NotifyRallyChanged();
                }

                if (target.IsFriendly)
                {
                    Disband(index, RallyState.TargetTaken);
                    NotifyRallyChanged();
                }
                else if (_rallies[index].DepartAt <= _now)
                {
                    var isHopeless = Combat.Predict(_rallies[index].Army, target.Garrison) == Forecast.Hopeless;
                    if (isHopeless && !_rallies[index].IsLedByPlayer) Disband(index, RallyState.Cancelled);
                    else _rallies[index] = _rallies[index].Depart(target.Position);
                    NotifyRallyChanged();
                }
            }

            if (_rallies[index].State == RallyState.Marching && _rallies[index].March.EndAt <= _now) FinishRally(index, target);
        }

        private void Disband(int index, RallyState state)
        {
            _army += _rallies[index].PlayerArmy;
            _script?.Forget(_rallies[index].Id);
            _rallies[index] = _rallies[index].End(state);
        }

        private void FinishRally(int index, MapNode target)
        {
            var rally = _rallies[index];
            if (target.IsFriendly)
            {
                _rallies[index] = rally.End(RallyState.TargetTaken);
                if (rally.HasPlayer) _marches.Add(ReturnFrom(rally.March, rally.PlayerArmy, default));
                NotifyRallyChanged();
                return;
            }

            var outcome = Fight(rally.Army, target, rally.IsLedByPlayer ? NodeOwner.Player : NodeOwner.Ally, out var loot);
            _rallies[index] = rally.End(outcome.AttackerWon ? RallyState.Won : RallyState.Lost);

            BattleReport report = null;
            if (rally.HasPlayer)
            {
                var losses = RallyRules.ShareLosses(outcome.AttackerLosses, rally.PlayerArmy, rally.Army);
                var survivors = rally.PlayerArmy - losses;
                var capacity = (rally.Army - outcome.AttackerLosses).CarryCapacity;
                var ownLoot = loot.Share(survivors.CarryCapacity, capacity);
                if (!survivors.IsEmpty) _marches.Add(ReturnFrom(rally.March, survivors, ownLoot));
                report = AddReport(target, rally.Army, outcome, ownLoot, rally.PlayerArmy, losses);
            }
            Changed?.Invoke(new ServerMessage { Kind = MessageKind.BattleFinished, Node = _nodes[target.Id], Report = report });
        }

        private void NotifyRallyChanged() => Changed?.Invoke(new ServerMessage { Kind = MessageKind.RallyChanged });

        private void AdvanceMarches()
        {
            for (var i = _marches.Count - 1; i >= 0; i--)
            {
                // after a long pause a march can arrive and return in the same tick
                if (_marches[i].Phase == MarchPhase.Outbound && _marches[i].EndAt <= _now) Arrive(i);
                if (i < _marches.Count && _marches[i].Phase == MarchPhase.Returning && _marches[i].EndAt <= _now) Return(i);
            }
        }

        private void Arrive(int index)
        {
            var march = _marches[index];
            var node = _nodes[march.TargetId];
            if (node.IsFriendly)
            {
                _marches[index] = ReturnFrom(march, march.Army, default);
                Changed?.Invoke(new ServerMessage { Kind = MessageKind.MarchReturned });
                return;
            }

            var outcome = Fight(march.Army, node, NodeOwner.Player, out var loot);
            var survivors = march.Army - outcome.AttackerLosses;
            if (survivors.IsEmpty) _marches.RemoveAt(index);
            else _marches[index] = ReturnFrom(march, survivors, loot);

            var report = AddReport(node, march.Army, outcome, loot, march.Army, outcome.AttackerLosses);
            Changed?.Invoke(new ServerMessage { Kind = MessageKind.BattleFinished, Node = _nodes[node.Id], Report = report });
        }

        private BattleOutcome Fight(Army army, MapNode node, NodeOwner winner, out ResourceBundle loot)
        {
            var outcome = Combat.Resolve(army, node.Garrison, _random.Next());
            loot = outcome.AttackerWon ? node.Loot.LimitTo((army - outcome.AttackerLosses).CarryCapacity) : default;
            _nodes[node.Id] = outcome.AttackerWon
                ? node.With(winner, default, default)
                : node.With(node.Owner, node.Garrison - outcome.DefenderLosses, node.Loot);
            return outcome;
        }

        private BattleReport AddReport(MapNode node, Army attacker, BattleOutcome outcome, ResourceBundle loot, Army ownArmy, Army ownLosses)
        {
            var report = new BattleReport(_nextReportId++, node.Id, attacker, node.Garrison, outcome, loot, ownArmy, ownLosses);
            _reports.Add(report);
            if (_reports.Count > ReportHistory) _reports.RemoveAt(0);
            return report;
        }

        private March ReturnFrom(March march, Army survivors, ResourceBundle loot) =>
            new March(march.Key, march.TargetId, _home, march.To, survivors, loot, MarchPhase.Returning,
                march.EndAt, march.EndAt + March.TravelSeconds(_home, march.To, survivors));

        private void Return(int index)
        {
            var march = _marches[index];
            _marches.RemoveAt(index);
            _army += march.Army;
            _resources += march.Loot;
            Changed?.Invoke(new ServerMessage { Kind = MessageKind.MarchReturned });
        }
    }
}
