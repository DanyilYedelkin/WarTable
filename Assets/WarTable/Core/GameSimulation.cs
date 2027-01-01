using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    internal readonly struct DefenceResult
    {
        public readonly bool IsHeld;
        public readonly bool HasHelped;

        public DefenceResult(bool isHeld, bool hasHelped)
        {
            IsHeld = isHeld;
            HasHelped = hasHelped;
        }
    }

    /// <summary>The server's side of the game: the player's troops, marches and rallies. Knows nothing about the network.</summary>
    internal sealed class GameSimulation
    {
        private const int ReportHistory = 20;
        private const int RallyHistory = 20;
        private const int MarchSlots = 3;

        private readonly List<March> _marches = new List<March>();
        private readonly List<Rally> _rallies = new List<Rally>();
        private readonly List<BattleReport> _reports = new List<BattleReport>();
        private readonly Battlefield _field;
        private readonly Float2 _home;
        private readonly RallyScript _script;
        private readonly Traffic _traffic;

        private Army _army;
        private ResourceBundle _resources;
        private double _now;
        private int _nextReportId = 1;

        public GameSimulation(WorldData world, Army army, ResourceBundle resources, int seed, RallyScript script, Traffic traffic)
        {
            _field = new Battlefield(world.Nodes, seed);
            _home = world.Nodes[world.HomeId].Position;
            _army = army;
            _resources = resources;
            _script = script;
            _traffic = traffic;
        }

        public event Action<ServerMessage> Changed;
        public event Action<Rally> RallyStarted;
        public event Action<MapNode> AllyAttacked;
        /// <summary>Comes after Changed.</summary>
        public event Action<MapNode, DefenceResult> AllyAttackEnded;

        public int AcceptedDispatches { get; private set; }
        public IReadOnlyList<Rally> Rallies => _rallies;

        private int UsedSlots => DispatchRules.CountUsedSlots(_marches, _rallies);

        public PlayerState CaptureState() => new PlayerState(_army, _resources, _marches.ToArray(), _rallies.ToArray(), MarchSlots,
            _traffic?.Capture() ?? Array.Empty<March>());
        public MapNode[] CaptureNodes() => _field.Capture();
        public BattleReport[] CaptureReports() => _reports.ToArray();

        public OrderError Execute(in ClientRequest request)
        {
            switch (request.Kind)
            {
                case RequestKind.Dispatch: return Dispatch(request);
                case RequestKind.StartRally: return StartRally(request);
                case RequestKind.JoinRally: return JoinRally(request);
                case RequestKind.LeaveRally: return LeaveRally(request);
                case RequestKind.Recall: return Recall(request);
                default: throw new ArgumentOutOfRangeException(nameof(request));
            }
        }

        public void Tick(double now)
        {
            _now = now;
            for (var recovered = _field.Recover(now); recovered != null; recovered = _field.Recover(now)) NotifyWorldChanged(recovered);
            for (var i = 0; i < _rallies.Count; i++)
            {
                if (_rallies[i].IsActive) AdvanceRally(i);
            }
            var started = _script?.TryStart(now, _field.Nodes, _home, _rallies);
            if (started != null) AddRally(started);
            AdvanceMarches();
            AdvanceTraffic(); // after the marches, so that help which arrives at the same moment counts
        }

        private OrderError Dispatch(in ClientRequest request)
        {
            var error = DispatchRules.Validate(_field.Nodes, request.NodeId, request.Army, _army, UsedSlots, MarchSlots, _now);
            if (error != OrderError.None) return error;

            var to = _field[request.NodeId].Position;
            _army -= request.Army;
            _marches.Add(new March(request.Key, request.NodeId, _home, to, request.Army, default,
                MarchPhase.Outbound, _now, _now + March.TravelSeconds(_home, to, request.Army)));
            AcceptedDispatches++;
            return OrderError.None;
        }

        private OrderError Recall(in ClientRequest request)
        {
            var error = DispatchRules.ValidateRecall(_marches, request.MarchKey);
            if (error != OrderError.None) return error;

            var march = DispatchRules.Find(_marches, request.MarchKey);
            _marches[_marches.IndexOf(march)] = march.Return(march.Army, default, _now, TurnBackReason.Recalled);
            return OrderError.None;
        }

        private OrderError StartRally(in ClientRequest request)
        {
            var error = RallyRules.ValidateStart(_field.Nodes, request.NodeId, request.GatherSeconds, request.Army, _army, _rallies, UsedSlots, MarchSlots, _now);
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
            _script?.Invite(rally, _field[rally.TargetId].Garrison);
            RallyStarted?.Invoke(rally);
        }

        private int IndexOfRally(long id) => _rallies.FindIndex(rally => rally.Id == id);

        private void AdvanceRally(int index)
        {
            var target = _field[_rallies[index].TargetId];
            if (_rallies[index].State == RallyState.Gathering)
            {
                while (_script != null && _script.TryGetArrival(_rallies[index].Id, _now, out var member))
                {
                    _rallies[index] = _rallies[index].Join(member);
                    NotifyRallyChanged();
                }

                if (DispatchRules.ValidateAttack(target, _now) != OrderError.None)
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
            if (DispatchRules.ValidateAttack(target, _now) != OrderError.None)
            {
                _rallies[index] = rally.End(RallyState.TargetTaken);
                if (rally.HasPlayer) AddReturning(rally, rally.PlayerArmy, default);
                NotifyRallyChanged();
                return;
            }

            var outcome = _field.Attack(rally.Army, target.Id, rally.IsLedByPlayer ? NodeOwner.Player : NodeOwner.Ally, _now, out var loot);
            _rallies[index] = rally.End(outcome.AttackerWon ? RallyState.Won : RallyState.Lost);

            BattleReport report = null;
            if (rally.HasPlayer)
            {
                var losses = RallyRules.ShareLosses(outcome.AttackerLosses, rally.PlayerArmy, rally.Army);
                var survivors = rally.PlayerArmy - losses;
                var capacity = (rally.Army - outcome.AttackerLosses).CarryCapacity;
                var ownLoot = loot.Share(survivors.CarryCapacity, capacity);
                if (!survivors.IsEmpty) AddReturning(rally, survivors, ownLoot);
                report = AddReport(target.Id, BattleKind.Attack, rally.Army, target.Garrison, outcome, ownLoot, rally.PlayerArmy, losses);
            }
            Changed?.Invoke(new ServerMessage { Kind = MessageKind.BattleFinished, Node = _field[target.Id], Report = report });
        }

        /// <summary>The player's part of a rally goes to their own base, wherever the rally has started.</summary>
        private void AddReturning(Rally rally, Army survivors, ResourceBundle loot)
        {
            var arrivedAt = rally.March.EndAt;
            _marches.Add(new March(rally.Id, rally.TargetId, _home, rally.March.To, survivors, loot, MarchPhase.Returning,
                arrivedAt, arrivedAt + March.TravelSeconds(_home, rally.March.To, survivors)));
        }

        private void NotifyRallyChanged() => Changed?.Invoke(new ServerMessage { Kind = MessageKind.RallyChanged });

        private void NotifyWorldChanged(MapNode node) =>
            Changed?.Invoke(new ServerMessage { Kind = MessageKind.WorldChanged, Node = node });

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
            var node = _field[march.TargetId];
            if (node.IsAllyBase)
            {
                _marches[index] = march.Station();
                Changed?.Invoke(new ServerMessage { Kind = MessageKind.MarchArrived });
                return;
            }

            var obstacle = DispatchRules.ValidateAttack(node, march.EndAt);
            if (obstacle != OrderError.None)
            {
                var reason = obstacle == OrderError.Shielded ? TurnBackReason.Shielded : TurnBackReason.AlreadyTaken;
                _marches[index] = march.Return(march.Army, default, march.EndAt, reason);
                Changed?.Invoke(new ServerMessage { Kind = MessageKind.MarchArrived });
                return;
            }

            var outcome = _field.Attack(march.Army, node.Id, NodeOwner.Player, march.EndAt, out var loot);
            var survivors = march.Army - outcome.AttackerLosses;
            if (survivors.IsEmpty) _marches.RemoveAt(index);
            else _marches[index] = march.Return(survivors, loot, march.EndAt);

            var report = AddReport(node.Id, BattleKind.Attack, march.Army, node.Garrison, outcome, loot, march.Army, outcome.AttackerLosses);
            Changed?.Invoke(new ServerMessage { Kind = MessageKind.BattleFinished, Node = _field[node.Id], Report = report });
        }

        private void AdvanceTraffic()
        {
            if (_traffic == null) return;
            if (_traffic.MoveGatherers(_now)) NotifyWorldChanged(null);

            var attack = _traffic.TryStartAttack(_now, _field);
            if (attack != null)
            {
                NotifyWorldChanged(null);
                AllyAttacked?.Invoke(_field[attack.TargetId]);
            }

            attack = _traffic.FindArrivedAttack(_now);
            if (attack != null) Defend(attack);
        }

        private void Defend(March attack)
        {
            var node = _field[attack.TargetId];
            var help = DispatchRules.CountGuards(_marches, node.Id);
            var outcome = _field.Raid(attack.Army, node.Id, help, attack.EndAt, out var loot);
            _traffic.FinishAttack(attack, attack.Army - outcome.AttackerLosses, loot);

            BattleReport report = null;
            if (!help.IsEmpty)
            {
                var losses = ApplyDefenceLosses(node, outcome.DefenderLosses, node.Garrison + help);
                report = AddReport(node.Id, BattleKind.Defence, attack.Army, node.Garrison + help, outcome, default, help, losses);
            }
            Changed?.Invoke(new ServerMessage { Kind = MessageKind.BattleFinished, Node = _field[node.Id], Report = report });
            AllyAttackEnded?.Invoke(node, new DefenceResult(!outcome.AttackerWon, !help.IsEmpty));
        }

        private Army ApplyDefenceLosses(MapNode node, Army losses, Army defenders)
        {
            Army total = default;
            for (var i = _marches.Count - 1; i >= 0; i--)
            {
                if (!_marches[i].IsGuarding(node.Id)) continue;
                var own = RallyRules.ShareLosses(losses, _marches[i].Army, defenders);
                total += own;
                if (own.Equals(_marches[i].Army)) _marches.RemoveAt(i);
                else _marches[i] = _marches[i].WithArmy(_marches[i].Army - own);
            }
            return total;
        }

        private BattleReport AddReport(int nodeId, BattleKind kind, Army attacker, Army defender, BattleOutcome outcome,
            ResourceBundle loot, Army ownArmy, Army ownLosses)
        {
            var report = new BattleReport(_nextReportId++, nodeId, kind, attacker, defender, outcome, loot, ownArmy, ownLosses);
            _reports.Add(report);
            if (_reports.Count > ReportHistory) _reports.RemoveAt(0);
            return report;
        }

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
