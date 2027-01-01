using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>How busy the other players are. Everything is off by default.</summary>
    public sealed class WorldActivity
    {
        /// <summary>Seconds between rallies started by members.</summary>
        public double RallyInterval;
        /// <summary>Seconds between attacks of rivals on members.</summary>
        public double AttackInterval;
        /// <summary>Armies that gather resources at the same time.</summary>
        public int Gatherers;
    }

    /// <summary>Armies of other players.</summary>
    internal sealed class Traffic
    {
        private const double GathererDelay = 4;
        private const int GatherTargets = 6;
        private const int VictimsNearPlayer = 8;
        private const int WeakestVictim = 600;
        private const int StrongestVictim = 4_000;
        private const double WarningSeconds = 45;
        private const double TimeToReact = 25;

        private static readonly Army[] GathererArmies =
        {
            new Army(160, 20, 0, 0), new Army(20, 140, 0, 0), new Army(0, 10, 90, 0), new Army(60, 0, 0, 12)
        };

        private readonly WorldActivity _activity;
        private readonly Random _random;
        private readonly MapNode[] _nodes;
        private readonly Float2 _home;
        private readonly List<MapNode> _bases = new List<MapNode>();
        private readonly List<MapNode> _resources = new List<MapNode>();
        private readonly List<March> _marches = new List<March>();
        private double _nextGathererAt;
        private double? _nextAttackAt;
        private long _lastKey;

        public Traffic(WorldData world, WorldActivity activity, int seed)
        {
            _activity = activity;
            _random = new Random(seed);
            _nodes = world.Nodes;
            _home = world.Nodes[world.HomeId].Position;
            foreach (var node in world.Nodes)
            {
                if (node.IsAllyBase || node.IsRivalBase) _bases.Add(node);
                else if (node.Owner == NodeOwner.Neutral) _resources.Add(node);
            }
        }

        public March[] Capture() => _marches.ToArray();

        /// <summary>Returns true if something has to be sent to the player.</summary>
        public bool MoveGatherers(double now)
        {
            var hasChanged = false;
            var gatherers = 0;
            for (var i = _marches.Count - 1; i >= 0; i--)
            {
                var march = _marches[i];
                var isAttack = IsAttack(march);
                if (!isAttack) gatherers++;
                if (isAttack || march.EndAt > now) continue;

                hasChanged = true;
                if (march.Phase == MarchPhase.Returning) _marches.RemoveAt(i);
                else _marches[i] = march.Return(march.Army, default, now);
            }

            if (gatherers >= _activity.Gatherers || now < _nextGathererAt) return hasChanged;
            _nextGathererAt = now + GathererDelay;
            _marches.Add(CreateGatherer(now));
            return true;
        }

        private March CreateGatherer(double now)
        {
            var from = _bases[_random.Next(_bases.Count)];
            var target = PickNear(_resources, from.Position, GatherTargets);
            var army = GathererArmies[_random.Next(GathererArmies.Length)];
            return Send(from, target, army, now, now + March.TravelSeconds(from.Position, target.Position, army));
        }

        /// <summary>Null if it is not the time yet. One attack at a time.</summary>
        public March TryStartAttack(double now, Battlefield field)
        {
            if (_activity.AttackInterval <= 0) return null;
            _nextAttackAt ??= now + _activity.AttackInterval / 4;
            if (FindAttack() != null) _nextAttackAt = now + _activity.AttackInterval;
            if (now < _nextAttackAt) return null;
            _nextAttackAt = now + _activity.AttackInterval;
            return StartAttack(now, field);
        }

        private March StartAttack(double now, Battlefield field)
        {
            var victims = _bases.FindAll(node => node.IsAllyBase && IsWorthAttacking(field[node.Id], now));
            if (victims.Count == 0) return null;
            var victim = PickNear(victims, _home, VictimsNearPlayer);
            var attacker = PickNear(_bases.FindAll(node => node.IsRivalBase), victim.Position, 1);

            // enough to win against the garrison, but not against the garrison with help
            var army = ArmyPlanner.Share(victim.Garrison, _random.Next(115, 135), 100);
            var help = March.TravelSeconds(_home, victim.Position, new Army(1, 0, 0, 0)) + TimeToReact;
            var march = Send(attacker, victim, army, now, now + Math.Max(WarningSeconds, help));
            _marches.Add(march);
            return march;
        }

        private bool IsAttack(March march) => AttackRules.IsAttack(march, _nodes);

        private static bool IsWorthAttacking(MapNode node, double now)
        {
            var power = node.Garrison.Power;
            return !node.IsShielded(now) && power >= WeakestVictim && power <= StrongestVictim;
        }

        public March FindArrivedAttack(double now)
        {
            var attack = FindAttack();
            return attack != null && attack.EndAt <= now ? attack : null;
        }

        private March FindAttack()
        {
            for (var i = 0; i < _marches.Count; i++)
            {
                if (IsAttack(_marches[i])) return _marches[i];
            }
            return null;
        }

        public void FinishAttack(March attack, Army survivors, ResourceBundle loot)
        {
            _marches.Remove(attack);
            if (!survivors.IsEmpty) _marches.Add(attack.Return(survivors, loot, attack.EndAt));
        }

        private March Send(MapNode from, MapNode to, Army army, double now, double arriveAt) =>
            new March(--_lastKey, to.Id, from.Position, to.Position, army, default, MarchPhase.Outbound, now, arriveAt, from.Owner);

        private MapNode PickNear(List<MapNode> nodes, Float2 position, int choices)
        {
            nodes.Sort((a, b) => Float2.Distance(a.Position, position).CompareTo(Float2.Distance(b.Position, position)));
            return nodes[_random.Next(Math.Min(choices, nodes.Count))];
        }
    }

    public static class AttackRules
    {
        public static bool IsAttack(March march, IReadOnlyList<MapNode> nodes) =>
            march.Owner == NodeOwner.Enemy && march.Phase == MarchPhase.Outbound && nodes[march.TargetId].IsAllyBase;

        /// <summary>Null if nobody attacks the alliance.</summary>
        public static March FindFirst(IReadOnlyList<March> traffic, IReadOnlyList<MapNode> nodes)
        {
            for (var i = 0; i < traffic.Count; i++)
            {
                if (IsAttack(traffic[i], nodes)) return traffic[i];
            }
            return null;
        }

        /// <summary>Null if nobody attacks this base.</summary>
        public static March Find(IReadOnlyList<March> traffic, IReadOnlyList<MapNode> nodes, int baseId)
        {
            for (var i = 0; i < traffic.Count; i++)
            {
                if (traffic[i].TargetId == baseId && IsAttack(traffic[i], nodes)) return traffic[i];
            }
            return null;
        }
    }
}
