using System;
using WarTable.Core;

namespace WarTable.EditorTools
{
    /// <summary>Bakes the height field into a map in the style of a field survey: flat tints, contour lines, light from the north-west.</summary>
    public static class TerrainPainter
    {
        private const int Bands = 9;

        // Deep sea, shallow sea, shore, then lowland to peaks.
        private static readonly float[][] Sea = { Rgb(0x3E5F78), Rgb(0x4B7089), Rgb(0x5E859B) };
        private static readonly float[][] Land =
        {
            Rgb(0xC9BE93), Rgb(0xA9B27F), Rgb(0x95A572), Rgb(0x87996B), Rgb(0x9A9A70), Rgb(0xAE9F7B), Rgb(0xBDAC8C), Rgb(0xCFC3AA), Rgb(0xE4DDCD)
        };

        /// <summary>RGB bytes, bottom row first.</summary>
        public static byte[] Paint(int size, float worldSize, int seed)
        {
            var heights = new float[(size + 1) * (size + 1)];
            var scale = worldSize / size;
            for (var y = 0; y <= size; y++)
            for (var x = 0; x <= size; x++)
                heights[y * (size + 1) + x] = TerrainField.Height(x * scale, y * scale, seed);

            var pixels = new byte[size * size * 3];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var i = y * (size + 1) + x;
                var h = heights[i];
                var dx = heights[i + 1] - h;
                var dy = heights[i + size + 1] - h;

                var isLand = h >= TerrainField.SeaLevel;
                var level = isLand
                    ? (h - TerrainField.SeaLevel) / 0.36f * Bands
                    : (h - 0.2f) / (TerrainField.SeaLevel - 0.2f) * Sea.Length;
                var palette = isLand ? Land : Sea;
                var band = Math.Max(0, Math.Min(palette.Length - 1, (int)level));

                // Distance to the next contour in pixels keeps the line width constant on any slope.
                var slope = (float)Math.Sqrt(dx * dx + dy * dy) * (isLand ? Bands / 0.36f : Sea.Length / (TerrainField.SeaLevel - 0.2f));
                var toLine = Math.Abs(level - (float)Math.Round(level)) / Math.Max(slope, 1e-5f);
                var line = Math.Max(0, 1 - toLine / 1.4f) * (isLand ? 0.2f : 0.1f);
                var light = isLand ? 1 + Math.Max(-0.16f, Math.Min(0.14f, (dx - dy) * 34f * size / 2048f)) : 1f;

                for (var c = 0; c < 3; c++)
                    pixels[(y * size + x) * 3 + c] = (byte)(Math.Max(0, Math.Min(1, palette[band][c] * light * (1 - line))) * 255);
            }
            return pixels;
        }

        private static float[] Rgb(int hex) => new[] { (hex >> 16) / 255f, (hex >> 8 & 0xFF) / 255f, (hex & 0xFF) / 255f };
    }
}
