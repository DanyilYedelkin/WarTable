using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using WarTable.Core;
using WarTable.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace WarTable.Tests
{
    /// <summary>
    /// Labels don't change here: in the editor TextMeshPro creates a string for every new text, in a player it doesn't.
    /// Every movement runs once before the check, because pools may grow the first time.
    /// </summary>
    public sealed class AllocationTests
    {
        private const string Folder = "Assets/WarTable/Generated/Prefabs/";

        private GameObject _canvas;

        [SetUp]
        public void CreateCanvas()
        {
            _canvas = new GameObject("Canvas", typeof(Canvas));
            _canvas.GetComponent<RectTransform>().sizeDelta = new Vector2(1080, 1920);
        }

        [TearDown]
        public void DestroyCanvas() => Object.DestroyImmediate(_canvas);

        [Test]
        public void PanningTheMap_DoesNotAllocate([Values(60, 14)] float zoom)
        {
            var world = WorldGenerator.Generate(roster: AllianceRoster.Generate(5000));
            var viewport = new MapViewport(world.Size, 14, 120);
            var map = Place<MapView>("Map");
            map.Bind(viewport, world.Nodes, world.Size, world.HomeId);
            viewport.JumpTo(new Float2(64, 64), zoom);
            var marches = new March[0];

            void Pan()
            {
                for (var i = 0; i < 200; i++)
                {
                    viewport.Pan(new Float2(i % 20 < 10 ? 3 : -3, 0));
                    map.Tick(marches, 0);
                    UiTween.Tick(0.02f);
                }
            }

            Pan();
            Assert.That(Pan, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void PullingTheArrow_DoesNotAllocate()
        {
            var overlay = Place<MapView>("Map").Order;
            overlay.ClearPlan();

            void Pull()
            {
                for (var i = 0; i < 100; i++)
                {
                    overlay.Follow(Vector2.zero, new Vector2(i * 4, i % 20 * 10), 0.02f);
                    Canvas.ForceUpdateCanvases();
                }
            }

            Pull();
            Assert.That(Pull, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void ScrollingTheRanking_DoesNotAllocate()
        {
            var list = Place<AllianceScreen>("AllianceScreen").GetComponentInChildren<VirtualList>();
            list.Setup(AllianceRoster.DefaultCount, (row, index) => { });

            void Scroll()
            {
                list.ScrollToStart();
                for (var i = 0; i < 300; i++) list.ScrollBy(40);
            }

            Scroll();
            Assert.That(Scroll, Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void WaitingServer_DoesNotAllocate()
        {
            var world = WorldGenerator.Generate(roster: AllianceRoster.Generate(5000));
            var server = new FakeServer(world, new Army(100, 0, 0, 0), default, new NetworkConditions(),
                activity: new WorldActivity { RallyInterval = 90, AttackInterval = 150, Gatherers = 3 });
            for (var second = 0; second < 30; second++) server.Tick(second);

            Assert.That(() => server.Tick(29), Is.Not.AllocatingGCMemory());
        }

        [Test]
        public void WritingAndReadingTheNetworkLog_DoesNotAllocate()
        {
            var log = new NetworkLog(20);
            var world = new ServerMessage { Kind = MessageKind.WorldChanged };
            var chat = new ServerMessage { Kind = MessageKind.ChatPosted };
            var events = new List<NetworkEvent>(log.Capacity);

            Assert.That(() =>
            {
                for (var i = 0; i < 100; i++)
                {
                    log.MessageReceived(world, i);
                    log.MessageLost(chat, i);
                    log.CopyTo(events, onlyProblems: i % 2 == 0);
                }
            }, Is.Not.AllocatingGCMemory());
        }

        private T Place<T>(string prefab) where T : Component
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + prefab + ".prefab");
            if (asset == null) Assert.Ignore("Run War Table / Build Project first.");
            var view = Object.Instantiate(asset, _canvas.transform).GetComponent<T>();
            var rect = (RectTransform)view.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return view;
        }
    }
}
