using System;

namespace WarTable.Core
{
    /// <summary>Range of rows to show in a virtualized list. Item i goes into row object i % rows.</summary>
    public sealed class VirtualWindow
    {
        private readonly int _margin;

        /// <param name="margin">Extra rows above and below the view.</param>
        public VirtualWindow(float rowHeight, int margin = 2)
        {
            if (rowHeight <= 0) throw new ArgumentOutOfRangeException(nameof(rowHeight));
            RowHeight = rowHeight;
            _margin = margin;
        }

        public float RowHeight { get; }
        public int Count { get; private set; }
        public float ViewHeight { get; private set; }
        /// <summary>Can be out of range while the list bounces.</summary>
        public float Offset { get; private set; }

        public int First { get; private set; }
        /// <summary>Exclusive.</summary>
        public int End { get; private set; }

        public float ContentHeight => Count * RowHeight;
        public float MaxOffset => Math.Max(0, ContentHeight - ViewHeight);
        public bool IsAtEnd => Offset >= MaxOffset - RowHeight / 2;

        /// <summary>Enough for a partly visible row at both edges.</summary>
        public int Capacity => Math.Min(Count, (int)Math.Ceiling((double)ViewHeight / RowHeight) + 1 + _margin * 2);

        public void Resize(int count, float viewHeight)
        {
            Count = Math.Max(0, count);
            ViewHeight = Math.Max(0, viewHeight);
            ScrollTo(Offset);
        }

        public void ScrollTo(float offset)
        {
            Offset = offset;
            // float is too coarse at large offsets
            var inside = (double)Clamp(offset);
            First = Math.Max(0, (int)Math.Floor(inside / RowHeight) - _margin);
            End = Math.Min(Count, (int)Math.Ceiling((inside + ViewHeight) / RowHeight) + _margin);
        }

        public float TopOf(int index) => index * RowHeight;

        public float OffsetToCenter(int index) => Clamp(TopOf(index) - (ViewHeight - RowHeight) / 2);

        public float Clamp(float offset) => Math.Clamp(offset, 0, MaxOffset);
    }
}
