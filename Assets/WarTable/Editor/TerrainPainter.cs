using System;
using WarTable.Core;

namespace WarTable.EditorTools
{
    public static class TerrainPainter
    {
        private const int Bands = 9;

        private static readonly float[][] Sea = { Rgb(0x3E5F78), Rgb(0x4B7089), Rgb(0x5E859B) };
        private static readonly float[][] Land =
        {
            Rgb(0xC9BE93), Rgb(0xA9B27F), Rgb(0x95A572), Rgb(0x87996B), Rgb(0x9A9A70), Rgb(0xAE9F7B), Rgb(0xBDAC8C), Rgb(0xCFC3AA), Rgb(0xE4DDCD)
        };

        private static readonly float[] Forest = Rgb(0x6C8659);
        private static readonly float[] Sand = Rgb(0xE8DDB2);

        /// <summary>RGB, bottom row first.</summary>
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
                var band = Math.Clamp((int)level, 0, palette.Length - 1);

                // distance in pixels, so lines have the same width on any slope
                var slope = (float)Math.Sqrt(dx * dx + dy * dy) * (isLand ? Bands / 0.36f : Sea.Length / (TerrainField.SeaLevel - 0.2f));
                var toLine = Math.Abs(level - (float)Math.Round(level)) / Math.Max(slope, 1e-5f);
                var line = Math.Max(0, 1 - toLine / 1.4f) * (isLand ? 0.2f : 0.1f);
                var light = isLand ? 1 + Math.Clamp((dx - dy) * 34f * size / 2048f, -0.16f, 0.14f) : 1f;

                var forest = isLand && level > 0.7f && level < 6 ? ForestAt(x * scale, y * scale, seed) : 0;
                var shore = isLand ? Math.Max(0, 1 - level / 0.35f) : 0;

                for (var c = 0; c < 3; c++)
                {
                    var color = Mix(Mix(palette[band][c], Forest[c], forest), Sand[c], shore);
                    pixels[(y * size + x) * 3 + c] = (byte)(Math.Clamp(color * light * (1 - line), 0, 1) * 255);
                }
            }
            return pixels;
        }

        private static float ForestAt(float x, float y, int seed) =>
            Math.Clamp((TerrainField.Height(x * 4, y * 4, seed + 900) - 0.53f) * 9, 0, 0.6f);

        private static float Mix(float from, float to, float t) => from + (to - from) * t;

        private static float[] Rgb(int hex) => new[] { (hex >> 16) / 255f, (hex >> 8 & 0xFF) / 255f, (hex & 0xFF) / 255f };
    }
}
