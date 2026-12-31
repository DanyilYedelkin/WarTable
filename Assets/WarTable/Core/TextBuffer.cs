using System;

namespace WarTable.Core
{
    /// <summary>Number formatting for TMP_Text without allocating strings.</summary>
    public sealed class TextBuffer
    {
        public TextBuffer(int capacity = 48)
        {
            Chars = new char[capacity];
        }

        public char[] Chars { get; private set; }
        public int Length { get; private set; }

        public TextBuffer Clear()
        {
            Length = 0;
            return this;
        }

        public TextBuffer Append(char c)
        {
            if (Length == Chars.Length)
            {
                var bigger = new char[Chars.Length * 2];
                Array.Copy(Chars, bigger, Length);
                Chars = bigger;
            }
            Chars[Length++] = c;
            return this;
        }

        public TextBuffer Append(string text)
        {
            for (var i = 0; i < text.Length; i++) Append(text[i]);
            return this;
        }

        /// <summary>1234567 -> "1,234,567"</summary>
        public TextBuffer AppendInt(long value)
        {
            if (value < 0)
            {
                Append('-');
                value = -value;
            }

            long divisor = 1;
            var digits = 1;
            while (value / divisor >= 10)
            {
                divisor *= 10;
                digits++;
            }

            for (; divisor > 0; divisor /= 10, digits--)
            {
                Append((char)('0' + value / divisor % 10));
                if (digits > 1 && digits % 3 == 1) Append(',');
            }
            return this;
        }

        /// <summary>12345 -> "12.3K". Rounds down.</summary>
        public TextBuffer AppendCompact(long value)
        {
            if (value < 0)
            {
                Append('-');
                value = -value;
            }
            if (value < 10_000) return AppendInt(value);
            if (value < 1_000_000) return AppendTenths(value / 100, 'K');
            return value < 1_000_000_000 ? AppendTenths(value / 100_000, 'M') : AppendTenths(value / 100_000_000, 'B');
        }

        /// <summary>Rounds up, so a running timer never shows 0:00.</summary>
        public TextBuffer AppendDuration(double seconds)
        {
            var total = (long)Math.Ceiling(Math.Max(0, seconds));
            var hours = total / 3600;
            var minutes = total / 60 % 60;
            if (hours > 0)
            {
                AppendInt(hours).Append(':');
                Append((char)('0' + minutes / 10)).Append((char)('0' + minutes % 10));
            }
            else
            {
                AppendInt(minutes);
            }
            return Append(':').Append((char)('0' + total % 60 / 10)).Append((char)('0' + total % 60 % 10));
        }

        /// <summary>16.68 -> "16.7"</summary>
        public TextBuffer AppendDecimal(double value)
        {
            var tenths = (long)Math.Round(Math.Abs(value) * 10);
            if (value < 0 && tenths > 0) Append('-');
            return AppendInt(tenths / 10).Append('.').Append((char)('0' + tenths % 10));
        }

        public override string ToString() => new string(Chars, 0, Length);

        private TextBuffer AppendTenths(long tenths, char suffix)
        {
            AppendInt(tenths / 10);
            if (tenths < 1000 && tenths % 10 != 0) Append('.').Append((char)('0' + tenths % 10));
            return Append(suffix);
        }
    }
}
