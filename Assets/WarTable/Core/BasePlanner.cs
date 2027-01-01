using System;
using System.Collections.Generic;

namespace WarTable.Core
{
    /// <summary>Puts members of the alliance around the player and rival clans further out.</summary>
    internal sealed class BasePlanner
    {
        private const int StrongestMembers = 8;
        private const int MembersAroundPlayer = 8;
        private const int OtherMembers = 14;
        private const int RivalsPerClan = 12;
        private const int Attempts = 200;
        private const float Spacing = 4.6f;
        private const float AllyRadius = 22f;
        private const float RivalRadius = 13f;
        private const float RivalDistance = 34f;

        private static readonly string[] RivalStarts = { "Dra", "Kor", "Mor", "Ska", "Tor", "Ulf", "Var", "Zul" };
        private static readonly string[] RivalEnds = { "dor", "gan", "kesh", "mir", "nok", "rak", "vash", "zar" };

        private readonly AllianceRoster _roster;
        private readonly List<MapNode> _nodes;
        private readonly float _size;
        private readonly int _seed;
        private readonly Random _random;

        public BasePlanner(AllianceRoster roster, List<MapNode> nodes, float size, int seed)
        {
            _roster = roster;
            _nodes = nodes;
            _size = size;
            _seed = seed;
            _random = new Random(seed + 1);
        }

        private Float2 Home => _nodes[0].Position;

        public void PlaceAll(Func<Float2, bool> take)
        {
            foreach (var member in PickMembers())
                Place(Home, AllyRadius, NodeOwner.Ally, new Resident(member.Id, member.Name, member.Power, Clans.Own), take);

            var turn = _random.NextDouble() * Math.PI * 2;
            var rivals = Clans.All.Length - 1;
            for (var i = 0; i < rivals * RivalsPerClan; i++)
            {
                var clan = i % rivals;
                var center = FindCenter(turn + Math.PI * 2 * clan / rivals);
                Place(center, RivalRadius, NodeOwner.Enemy, CreateRival(i, clan + 1), take);
            }
        }

        /// <summary>The leaders, the player's neighbours in the ranking and a few from every part of it.</summary>
        private List<AllianceMember> PickMembers()
        {
            var ranks = new SortedSet<int>();
            for (var i = 0; i < StrongestMembers; i++) ranks.Add(i);
            for (var i = 0; i <= MembersAroundPlayer; i++) ranks.Add(_roster.PlayerIndex - MembersAroundPlayer / 2 + i);
            for (var i = 1; i <= OtherMembers; i++) ranks.Add(_roster.Count * i / (OtherMembers + 1));

            var members = new List<AllianceMember>();
            foreach (var rank in ranks)
            {
                if (rank < 0 || rank >= _roster.Count || rank == _roster.PlayerIndex) continue;
                members.Add(_roster[rank]);
            }
            return members;
        }

        private Resident CreateRival(int index, int clanId)
        {
            // 29 has no common divisor with the number of names, so they don't repeat
            var name = index * 29 % (RivalStarts.Length * RivalEnds.Length);
            var luck = _random.NextDouble();
            return new Resident(-1 - index, RivalStarts[name / RivalEnds.Length] + RivalEnds[name % RivalEnds.Length],
                1_500 + (long)(luck * luck * 16_000), clanId);
        }

        /// <summary>Moves along the direction until it finds land.</summary>
        private Float2 FindCenter(double angle)
        {
            var direction = new Float2((float)Math.Cos(angle), (float)Math.Sin(angle));
            for (var step = 0; step < 16; step++)
            {
                var center = Home + direction * (RivalDistance + step);
                if (TerrainField.IsLand(center, _seed)) return center;
            }
            return Home + direction * RivalDistance;
        }

        private void Place(Float2 center, float radius, NodeOwner owner, Resident resident, Func<Float2, bool> take)
        {
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                var angle = _random.NextDouble() * Math.PI * 2;
                var distance = (float)Math.Sqrt(_random.NextDouble()) * radius;
                var position = center + new Float2((float)Math.Cos(angle), (float)Math.Sin(angle)) * distance;
                if (!IsFree(position) || !take(position)) continue;

                var level = BaseRules.LevelOf(resident.Power);
                var stock = 1_500 * level;
                _nodes.Add(new MapNode(_nodes.Count, NodeKind.Base, owner, position, level, CreateGarrison(resident.Power),
                    new ResourceBundle(stock, stock, stock * 3 / 4, stock / 3), resident));
                return;
            }
        }

        private bool IsFree(Float2 position)
        {
            if (Math.Min(position.X, position.Y) < 3 || Math.Max(position.X, position.Y) > _size - 3) return false;
            if (!TerrainField.IsLand(position, _seed)) return false;
            for (var i = 0; i < _nodes.Count; i++)
            {
                if (Float2.Distance(_nodes[i].Position, position) < Spacing) return false;
            }
            return true;
        }

        /// <summary>A bit less than half of the power stays at home.</summary>
        private Army CreateGarrison(long power)
        {
            var budget = (int)(power * 45 / 100);
            var infantry = budget * _random.Next(25, 45) / 100;
            var archers = budget * _random.Next(20, 35) / 100;
            var siege = budget / 20;
            return new Army(
                infantry / Troops.Stats(TroopType.Infantry).Power,
                archers / Troops.Stats(TroopType.Archer).Power,
                (budget - infantry - archers - siege) / Troops.Stats(TroopType.Cavalry).Power,
                siege / Troops.Stats(TroopType.Siege).Power);
        }
    }
}
