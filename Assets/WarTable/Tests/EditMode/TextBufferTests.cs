using NUnit.Framework;
using WarTable.Core;

namespace WarTable.Tests
{
    public sealed class TextBufferTests
    {
        private readonly TextBuffer _text = new TextBuffer(4); // small to cover growing

        [TestCase(0, "0")]
        [TestCase(999, "999")]
        [TestCase(1000, "1,000")]
        [TestCase(1234567, "1,234,567")]
        [TestCase(-45000, "-45,000")]
        public void Int(long value, string expected) =>
            Assert.That(_text.Clear().AppendInt(value).ToString(), Is.EqualTo(expected));

        [TestCase(9999, "9,999")]
        [TestCase(10000, "10K")]
        [TestCase(12399, "12.3K")]
        [TestCase(999999, "999K")]
        [TestCase(4500000, "4.5M")]
        [TestCase(2100000000, "2.1B")]
        public void Compact(long value, string expected) =>
            Assert.That(_text.Clear().AppendCompact(value).ToString(), Is.EqualTo(expected));

        [TestCase(0, "0.0")]
        [TestCase(16.68, "16.7")]
        [TestCase(1234.96, "1,235.0")]
        [TestCase(-0.31, "-0.3")]
        public void Decimal(double value, string expected) =>
            Assert.That(_text.Clear().AppendDecimal(value).ToString(), Is.EqualTo(expected));

        [TestCase(0, "0:00")]
        [TestCase(0.2, "0:01")]
        [TestCase(59.5, "1:00")]
        [TestCase(125, "2:05")]
        [TestCase(3725, "1:02:05")]
        public void Duration(double seconds, string expected) =>
            Assert.That(_text.Clear().AppendDuration(seconds).ToString(), Is.EqualTo(expected));
    }
}
