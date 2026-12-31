using System;

namespace WarTable.Core
{
    /// <summary>Range of rows to show in a virtualized list. Item i goes into row object i % rows.</summary>
    public sealed class VirtualWindow
    {
        private readonly int _margin;
        private double[] _tops = new double[1];

        /// <param name="rowHeight">Height of every row, or the smallest one if heights differ.</param>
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

        public float ContentHeight => (float)_tops[Count];
        public float MaxOffset => Math.Max(0, ContentHeight - ViewHeight);
        public bool IsAtEnd => Offset >= MaxOffset - RowHeight / 2;

        /// <summary>Enough for a partly visible row at both edges.</summary>
        public int Capacity => Math.Min(Count, (int)Math.Ceiling((double)ViewHeight / RowHeight) + 1 + _margin * 2);

        public void Resize(int count, float viewHeight, Func<int, float> heightOf = null)
        {
            Count = Math.Max(0, count);
            if (_tops.Length <= Count) _tops = new double[Math.Max(Count + 1, _tops.Length * 2)];
            for (var i = 0; i < Count; i++)
                _tops[i + 1] = _tops[i] + (heightOf != null ? Math.Max(RowHeight, heightOf(i)) : RowHeight);
            ViewHeight = Math.Max(0, viewHeight);
            ScrollTo(Offset);
        }

        public void ScrollTo(float offset)
        {
            Offset = offset;
            // float is too coarse at large offsets
            var top = (double)Clamp(offset);
            First = Math.Max(0, CountTops(top, orEqual: true) - 1 - _margin);
            End = Math.Min(Count, CountTops(top + ViewHeight, orEqual: false) + _margin);
        }

        public float TopOf(int index) => (float)_tops[index];
        public float HeightOf(int index) => (float)(_tops[index + 1] - _tops[index]);

        public float OffsetToCenter(int index) => Clamp(TopOf(index) - (ViewHeight - HeightOf(index)) / 2);

        public float Clamp(float offset) => Math.Clamp(offset, 0, MaxOffset);

        private int CountTops(double limit, bool orEqual)
        {
            var low = 0;
            var high = Count + 1;
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (_tops[middle] < limit || orEqual && _tops[middle] == limit) low = middle + 1;
                else high = middle;
            }
            return low;
        }
    }
}
