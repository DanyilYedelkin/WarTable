using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>The places on the map and what battles do to them.</summary>
    internal sealed class Battlefield
    {
        private readonly MapNode[] _original;
        private readonly MapNode[] _nodes;
        private readonly Dictionary<int, double> _recoverAt = new Dictionary<int, double>();
        private readonly Random _random;

        public Battlefield(MapNode[] nodes, int seed)
        {
            _original = nodes;
            _nodes = (MapNode[])nodes.Clone();
            _random = new Random(seed);
        }

        public MapNode this[int id] => _nodes[id];
        public IReadOnlyList<MapNode> Nodes => _nodes;

        public MapNode[] Capture() => (MapNode[])_nodes.Clone();

        /// <param name="winner">Who gets the place if the garrison loses. A base keeps its owner.</param>
        public BattleOutcome Attack(Army attacker, int nodeId, NodeOwner winner, double now, out ResourceBundle loot)
        {
            var node = _nodes[nodeId];
            return node.Kind == NodeKind.Base ? Raid(attacker, nodeId, default, now, out loot) : Capture(attacker, node, winner, out loot);
        }

        /// <param name="helpers">Troops of others that fight for the base. Their losses are not applied here.</param>
        public BattleOutcome Raid(Army attacker, int nodeId, Army helpers, double now, out ResourceBundle loot)
        {
            var node = _nodes[nodeId];
            var defenders = node.Garrison + helpers;
            var outcome = Combat.Resolve(attacker, defenders, _random.Next());
            loot = outcome.AttackerWon ? BaseRules.ExpectedLoot(node, attacker - outcome.AttackerLosses) : default;

            var garrison = node.Garrison - RallyRules.ShareLosses(outcome.DefenderLosses, node.Garrison, defenders);
            node = node.With(node.Owner, garrison, node.Loot - loot);
            var recoverAt = now + BaseRules.RecoverySeconds;
            _nodes[nodeId] = outcome.AttackerWon ? node.Shield(recoverAt) : node;
            _recoverAt[nodeId] = recoverAt;
            return outcome;
        }

        private BattleOutcome Capture(Army attacker, MapNode node, NodeOwner winner, out ResourceBundle loot)
        {
            var outcome = Combat.Resolve(attacker, node.Garrison, _random.Next());
            loot = outcome.AttackerWon ? BaseRules.ExpectedLoot(node, attacker - outcome.AttackerLosses) : default;
            _nodes[node.Id] = outcome.AttackerWon
                ? node.With(winner, default, default)
                : node.With(node.Owner, node.Garrison - outcome.DefenderLosses, node.Loot);
            return outcome;
        }

        /// <summary>Returns one base at a time, call it until it returns null.</summary>
        public MapNode Recover(double now)
        {
            foreach (var pair in _recoverAt)
            {
                if (pair.Value > now) continue;
                _recoverAt.Remove(pair.Key);
                return _nodes[pair.Key] = _original[pair.Key];
            }
            return null;
        }
    }
}
