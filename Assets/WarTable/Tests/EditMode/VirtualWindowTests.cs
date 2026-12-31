using System;
using System.Collections.Generic;
using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class VirtualWindowTests
    {
        private const int Count = 10_000;
        private const int Margin = 2;

        [Test]
        public void Top_ShowsTheFirstRowsAndTheMarginBelow()
        {
            var window = Create(Count, 960);
            Assert.That(window.First, Is.Zero);
            Assert.That(window.End, Is.EqualTo(10 + Margin));
            Assert.That(window.Capacity, Is.EqualTo(10 + 1 + Margin * 2));
        }

        [Test]
        public void End_StopsAtTheLastRow()
        {
            var window = Create(Count, 960);
            window.ScrollTo(window.MaxOffset);
            Assert.That(window.End, Is.EqualTo(Count));
            Assert.That(window.First, Is.EqualTo(Count - 10 - Margin));
            Assert.That(window.IsAtEnd, Is.True);
        }

        [TestCase(960f)]
        [TestCase(1000.5f)]
        [TestCase(50f)]
        public void AnyOffset_IsCoveredWithoutTwoItemsInOneRow(float viewHeight)
        {
            var window = Create(Count, viewHeight);
            var random = new Random(3);
            var slots = new HashSet<int>();
            for (var step = 0; step < 5000; step++)
            {
                window.ScrollTo((float)random.NextDouble() * window.MaxOffset);
                Assert.That(window.TopOf(window.First), Is.LessThanOrEqualTo(window.Offset));
                Assert.That(window.TopOf(window.End), Is.GreaterThanOrEqualTo(Math.Min(window.Offset + viewHeight, window.ContentHeight)));

                slots.Clear();
                for (var i = window.First; i < window.End; i++) Assert.That(slots.Add(i % window.Capacity), Is.True);
            }
        }

        [Test]
        public void ScrollingByOneRow_BringsInOneRow()
        {
            var window = Create(Count, 960);
            window.ScrollTo(48_000);
            var (first, end) = (window.First, window.End);
            window.ScrollTo(48_096);
            Assert.That(window.First, Is.EqualTo(first + 1));
            Assert.That(window.End, Is.EqualTo(end + 1));
        }

        [Test]
        public void Bounce_KeepsTheEdgeRows()
        {
            var window = Create(Count, 960);
            window.ScrollTo(-300);
            Assert.That(window.First, Is.Zero);
            Assert.That(window.End, Is.EqualTo(10 + Margin));
            window.ScrollTo(window.MaxOffset + 300);
            Assert.That(window.End, Is.EqualTo(Count));
        }

        [Test]
        public void Center_PutsTheRowInTheMiddleUnlessTheListEnds()
        {
            var window = Create(Count, 960);
            var offset = window.OffsetToCenter(5000);
            Assert.That(window.TopOf(5000) + 48 - offset, Is.EqualTo(480).Within(0.1f));
            Assert.That(window.OffsetToCenter(0), Is.Zero);
            Assert.That(window.OffsetToCenter(Count - 1), Is.EqualTo(window.MaxOffset));
        }

        [Test]
        public void ShortList_DoesNotScrollAndNeedsNoSpareRows()
        {
            var window = Create(3, 960);
            Assert.That(window.MaxOffset, Is.Zero);
            Assert.That(window.Capacity, Is.EqualTo(3));
            Assert.That((window.First, window.End), Is.EqualTo((0, 3)));

            window.Resize(0, 960);
            Assert.That((window.First, window.End, window.Capacity), Is.EqualTo((0, 0, 0)));
        }

        [Test]
        public void ShrinkingList_PullsTheWindowBack()
        {
            var window = Create(Count, 960);
            window.ScrollTo(window.MaxOffset);
            window.Resize(20, 960);
            Assert.That((window.First, window.End), Is.EqualTo((20 - 10 - Margin, 20)));
        }

        [Test]
        public void DifferentHeights_CoverTheViewAtAnyOffset()
        {
            var heights = new Random(5);
            var rows = new float[500];
            for (var i = 0; i < rows.Length; i++) rows[i] = heights.Next(96, 300);
            var window = new VirtualWindow(96, Margin);
            window.Resize(rows.Length, 960, i => rows[i]);

            for (var i = 0; i < rows.Length; i++) Assert.That(window.HeightOf(i), Is.EqualTo(rows[i]));
            for (var offset = 0f; offset <= window.MaxOffset; offset += 37.5f)
            {
                window.ScrollTo(offset);
                Assert.That(window.TopOf(window.First), Is.LessThanOrEqualTo(offset));
                Assert.That(window.TopOf(window.End), Is.GreaterThanOrEqualTo(Math.Min(offset + 960, window.ContentHeight)));
                Assert.That(window.End - window.First, Is.LessThanOrEqualTo(window.Capacity));
            }
        }

        [Test]
        public void TooSmallHeight_IsRaisedToTheMinimum()
        {
            var window = new VirtualWindow(96, Margin);
            window.Resize(3, 960, _ => 10);
            Assert.That(window.ContentHeight, Is.EqualTo(288));
        }

        private static VirtualWindow Create(int count, float viewHeight)
        {
            var window = new VirtualWindow(96, Margin);
            window.Resize(count, viewHeight);
            return window;
        }
    }
}
