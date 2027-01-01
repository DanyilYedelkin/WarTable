using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class OrderTests : ClientServerTest
    {
        private readonly List<MarkerInfo> _markers = new List<MarkerInfo>();
        private readonly OrderAim _aim = new OrderAim();
        private MapViewport _viewport;
        private MapNode _camp;
        private MapNode _ally;

        [SetUp]
        public void ShowTheMap()
        {
            _camp = Nearest(node => node.Kind == NodeKind.Camp);
            _ally = Nearest(node => node.IsAllyBase);
            _viewport = new MapViewport(_world.Size, 14, 120);
            _viewport.SetViewSize(1080, 1920);
            _viewport.JumpTo(_camp.Position, 78);
            _markers.Clear();
            _markers.AddRange(_world.Nodes.Select(node => new MarkerInfo { Key = node.Id, NodeId = node.Id, Position = node.Position, Count = 1 }));
            _aim.Reset();
        }

        [Test]
        public void Aim_SnapsToATargetAndLetsGoFurtherAway()
        {
            Assert.That(Move(_camp, 200), Is.False);
            Assert.That(Move(_camp, 90), Is.True);
            Assert.That(_aim.TargetId, Is.EqualTo(_camp.Id));
            Assert.That(Move(_camp, 110), Is.False, "the arrow holds on to the target");
            Assert.That(_aim.TargetId, Is.EqualTo(_camp.Id));
            Assert.That(Move(_camp, 140), Is.True);
            Assert.That(_aim.TargetId, Is.EqualTo(OrderAim.NoTarget));
        }

        [Test]
        public void Aim_IgnoresTheOwnBaseAndClusters()
        {
            var home = _world.Nodes[_world.HomeId];
            _viewport.JumpTo(home.Position, 78);
            Assert.That(Move(home, 0), Is.False);

            _viewport.JumpTo(_camp.Position, 78);
            _markers.Clear();
            _markers.Add(new MarkerInfo { Key = 1, NodeId = _camp.Id, Position = _camp.Position, Count = 3 });
            Assert.That(Move(_camp, 0), Is.False);
        }

        [Test]
        public void Aim_TakesTheNearestOfTwoTargets()
        {
            var nodes = new[]
            {
                new MapNode(0, NodeKind.Camp, NodeOwner.Enemy, new Float2(60, 60), 1, default, default),
                new MapNode(1, NodeKind.Camp, NodeOwner.Enemy, new Float2(61.5f, 60), 1, default, default)
            };
            _markers.Clear();
            foreach (var node in nodes) _markers.Add(new MarkerInfo { Key = node.Id, NodeId = node.Id, Position = node.Position, Count = 1 });
            _viewport.JumpTo(new Float2(60, 60), 78);
            _aim.Move(new Float2(40, 0), _markers, nodes, _viewport);
            Assert.That(_aim.TargetId, Is.EqualTo(0));
            _aim.Move(new Float2(70, 0), _markers, nodes, _viewport);
            Assert.That(_aim.TargetId, Is.EqualTo(1));
        }

        [Test]
        public void Plan_IsAcceptedByTheServer([Values] bool isReinforcement)
        {
            var target = isReinforcement ? _ally : _camp;
            var plan = OrderPlan.Create(_client, target.Id, _now);
            Assert.That(plan.Error, Is.EqualTo(OrderError.None));
            Assert.That(plan.TravelSeconds, Is.GreaterThan(0));
            Assert.That(plan.Forecast, isReinforcement ? Is.EqualTo(Forecast.None) : Is.GreaterThanOrEqualTo(Forecast.Favourable));
            Assert.That(_client.Dispatch(target.Id, plan.Army), Is.EqualTo(OrderError.None));
            Advance(1);
            Assert.That(_client.Marches.Single().Phase, Is.EqualTo(MarchPhase.Outbound));
            Assert.That(_client.Marches.Single().EndAt - _client.Marches.Single().StartAt, Is.EqualTo(plan.TravelSeconds).Within(0.01));
        }

        [Test]
        public void Plan_SaysWhyAnOrderIsImpossible()
        {
            Assert.That(OrderPlan.Create(_client, _world.HomeId, _now).Error, Is.EqualTo(OrderError.InvalidTarget));
            for (var i = 0; i < _client.MarchSlots; i++) _client.Dispatch(_ally.Id, new Army(1, 0, 0, 0));
            Assert.That(OrderPlan.Create(_client, _camp.Id, _now).Error, Is.EqualTo(OrderError.NoFreeSlot));
        }

        [Test]
        public void TableBlend_FollowsTheZoom()
        {
            _viewport.SetViewSize(1000, 1000);
            _viewport.JumpTo(_camp.Position, 40);
            Assert.That(_viewport.TableBlend, Is.Zero);
            _viewport.JumpTo(_camp.Position, 26);
            Assert.That(_viewport.TableBlend, Is.EqualTo(0.5f).Within(0.01f));
            _viewport.JumpTo(_camp.Position, 14);
            Assert.That(_viewport.TableBlend, Is.EqualTo(1));
        }

        [Test]
        public void Territory_SurroundsBasesAndHasBorders()
        {
            var field = new TerritoryField(256, _world.Size);
            field.Update(_world.Nodes);
            foreach (var node in _world.Nodes.Where(node => node.Kind == NodeKind.Base))
            {
                var side = field.Sides[CellOf(field, node.Position)];
                Assert.That(side, Is.Not.EqualTo(TerritoryField.NoSide));
                Assert.That(_world.Nodes[side].IsFriendly, Is.EqualTo(node.IsFriendly), node.Resident.Name);
            }

            var left = new MapNode(0, NodeKind.Stronghold, NodeOwner.Enemy, new Float2(60, 60), 1, default, default);
            var right = new MapNode(1, NodeKind.Stronghold, NodeOwner.Ally, new Float2(64, 60), 1, default, default);
            field.Update(new[] { left, right });
            Assert.That(field.Strength[CellOf(field, new Float2(62, 60))], Is.LessThan(0.25f), "the border is between them");
            Assert.That(field.Strength[CellOf(field, left.Position)], Is.GreaterThan(0.8f));
            Assert.That(field.Sides[CellOf(field, new Float2(10, 10))], Is.EqualTo(TerritoryField.NoSide));
        }

        [Test]
        public void ClanBanner_HidesNoBase()
        {
            var pieces = new List<MarkerInfo>();
            foreach (var node in _world.Nodes.Where(node => node.Kind == NodeKind.Base)) pieces.Add(new MarkerInfo { Position = node.Position, NodeId = node.Id, Count = 1 });

            for (var clan = 0; clan < Clans.All.Length; clan++)
            {
                var place = ClanLand.FindBannerPlace(_world.Nodes, pieces, clan);
                Assert.That(place.HasValue);
                Assert.That(pieces.Min(piece => Float2.Distance(piece.Position, place.Value)), Is.GreaterThan(2), Clans.All[clan].Name);
            }
            Assert.That(ClanLand.FindBannerPlace(new MapNode[0], pieces, Clans.Own), Is.Null);
        }

        private bool Move(MapNode node, float distance) =>
            _aim.Move(_viewport.WorldToView(node.Position) + new Float2(0, -distance), OnlyFor(node), _world.Nodes, _viewport);

        private List<MarkerInfo> OnlyFor(MapNode node) => _markers.FindAll(marker => marker.NodeId == node.Id);

        private int CellOf(TerritoryField field, Float2 position) =>
            (int)(position.Y / _world.Size * field.Size) * field.Size + (int)(position.X / _world.Size * field.Size);
    }
}
