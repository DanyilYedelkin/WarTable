using System.Collections.Generic;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class MapTests
    {
        private MapViewport _viewport;

        [SetUp]
        public void SetUp()
        {
            _viewport = new MapViewport(128, 20, 110);
            _viewport.SetViewSize(1080, 2340);
            _viewport.JumpTo(new Float2(64, 64), 60);
        }

        [Test]
        public void ViewAndWorld_AreInverse()
        {
            var world = new Float2(61.5f, 70.25f);
            var back = _viewport.ViewToWorld(_viewport.WorldToView(world));
            Assert.That(Float2.Distance(world, back), Is.LessThan(0.001f));
        }

        [Test]
        public void ZoomAt_KeepsThePointUnderTheFinger()
        {
            var finger = new Float2(200, -300);
            var before = _viewport.ViewToWorld(finger);
            _viewport.ZoomAt(1.4f, finger);
            Assert.That(Float2.Distance(before, _viewport.ViewToWorld(finger)), Is.LessThan(0.001f));
        }

        [Test]
        public void Camera_NeverShowsTheVoid()
        {
            _viewport.Pan(new Float2(100000, -100000));
            _viewport.ZoomAt(0.001f, new Float2(500, 500));

            var min = _viewport.ViewToWorld(_viewport.ViewSize * -0.5f);
            var max = _viewport.ViewToWorld(_viewport.ViewSize * 0.5f);
            Assert.That(min.X, Is.GreaterThanOrEqualTo(-0.01f));
            Assert.That(min.Y, Is.GreaterThanOrEqualTo(-0.01f));
            Assert.That(max.X, Is.LessThanOrEqualTo(128.01f));
            Assert.That(max.Y, Is.LessThanOrEqualTo(128.01f));
        }

        [TestCase(1 / 30f)]
        [TestCase(1 / 120f)]
        public void Focus_ArrivesAtAnyFrameRate(float deltaTime)
        {
            var target = new Float2(40, 90);
            _viewport.FocusOn(target, 80);
            for (float t = 0; t < 1.5f; t += deltaTime) _viewport.Tick(deltaTime);

            Assert.That(_viewport.IsMoving, Is.False);
            Assert.That(Float2.Distance(_viewport.Center, target), Is.LessThan(0.01f));
        }

        [Test]
        public void Fling_ComesToRest()
        {
            _viewport.Fling(new Float2(3000, 0));
            for (var i = 0; i < 180; i++) _viewport.Tick(1 / 60f);
            var version = _viewport.Version;
            _viewport.Tick(1 / 60f);

            Assert.That(_viewport.IsMoving, Is.False);
            Assert.That(_viewport.Version, Is.EqualTo(version), "a resting map must not cause redraws");
        }

        [Test]
        public void Clusters_AccountForEveryNode()
        {
            var nodes = WorldGenerator.Generate().Nodes;
            var clusterer = new MarkerClusterer(120);
            var result = new List<MarkerInfo>();
            _viewport.SetViewSize(128 * 60, 128 * 60);

            clusterer.CollectVisible(nodes, _viewport, 100, result);

            var total = 0;
            var keys = new HashSet<long>();
            foreach (var marker in result)
            {
                total += marker.Count;
                Assert.That(keys.Add(marker.Key), Is.True, "keys are unique");
            }
            Assert.That(total, Is.EqualTo(nodes.Length));
        }

        [Test]
        public void Panning_DoesNotRebuildClusters()
        {
            var nodes = WorldGenerator.Generate().Nodes;
            var clusterer = new MarkerClusterer(120);
            var result = new List<MarkerInfo>();
            for (var i = 0; i < 100; i++)
            {
                _viewport.Pan(new Float2(-15, 7));
                clusterer.CollectVisible(nodes, _viewport, 100, result);
            }
            Assert.That(clusterer.RebuildCount, Is.EqualTo(1));
        }

        [Test]
        public void PinnedNode_IsNeverHiddenInACluster()
        {
            var world = WorldGenerator.Generate();
            var clusterer = new MarkerClusterer(400);
            var result = new List<MarkerInfo>();
            clusterer.SetPinned(world.HomeId, true);
            clusterer.CollectVisible(world.Nodes, _viewport, 100, result);

            Assert.That(result.Exists(m => m.Key == world.HomeId && !m.IsCluster), Is.True);
        }

        [Test]
        public void LargeWorld_HasAllPointsApart()
        {
            var nodes = WorldGenerator.Generate(nodeCount: WorldGenerator.LargeNodeCount).Nodes;
            Assert.That(nodes.Length, Is.EqualTo(WorldGenerator.LargeNodeCount));

            var closest = float.MaxValue;
            for (var i = 0; i < nodes.Length; i++)
            {
                for (var j = i + 1; j < nodes.Length; j++)
                    closest = System.Math.Min(closest, Float2.Distance(nodes[i].Position, nodes[j].Position));
            }
            Assert.That(closest, Is.GreaterThan(1));
        }

        [Test]
        public void World_IsReproducibleAndDry()
        {
            var a = WorldGenerator.Generate(7);
            var b = WorldGenerator.Generate(7);
            Assert.That(a.Nodes.Length, Is.EqualTo(b.Nodes.Length).And.GreaterThan(400));
            for (var i = 1; i < a.Nodes.Length; i++)
            {
                var p = a.Nodes[i].Position;
                Assert.That(p, Is.EqualTo(b.Nodes[i].Position));
                Assert.That(TerrainField.Height(p.X, p.Y, 7), Is.GreaterThan(TerrainField.SeaLevel));
            }
        }
    }
}
