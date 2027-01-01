using System;
using System.Collections.Generic;

namespace WarTable.EditorTools
{
    /// <summary>Icons as signed distance functions. Coordinates are -1..1, Y up, negative is inside.</summary>
    public static class IconPainter
    {
        private delegate float Shape(float x, float y);

        private static readonly Dictionary<string, Shape> Shapes = new Dictionary<string, Shape>
        {
            ["farm"] = Wheat,
            ["wood"] = (x, y) => Union(
                Triangle(x, y, 0, 0.92f, -0.44f, 0.3f, 0.44f, 0.3f),
                Triangle(x, y, 0, 0.6f, -0.58f, -0.12f, 0.58f, -0.12f),
                Triangle(x, y, 0, 0.2f, -0.72f, -0.58f, 0.72f, -0.58f),
                Box(x, y, 0, -0.72f, 0.12f, 0.18f)),
            ["stone"] = (x, y) => Union(
                Box(x, y, -0.42f, -0.42f, 0.36f, 0.3f) - 0.04f,
                Box(x, y, 0.42f, -0.42f, 0.36f, 0.3f) - 0.04f,
                Box(x, y, 0, 0.34f, 0.36f, 0.3f) - 0.04f),
            ["gold"] = (x, y) => Cut(Circle(x, y, 0, 0, 0.84f),
                Math.Min(Math.Abs(Circle(x, y, 0, 0, 0.62f)) - 0.045f, Math.Abs(x) * 1.25f + Math.Abs(y) - 0.38f)),
            ["camp"] = (x, y) => Union(
                Cut(Triangle(x, y, 0, 0.62f, -0.88f, -0.68f, 0.88f, -0.68f), Triangle(x, y, 0, 0.12f, -0.3f, -0.8f, 0.3f, -0.8f)),
                Line(x, y, 0, 0.6f, -0.2f, 0.88f, 0.07f), Line(x, y, 0, 0.6f, 0.2f, 0.88f, 0.07f)),
            ["stronghold"] = (x, y) => Cut(Union(
                    Box(x, y, 0, -0.3f, 0.5f, 0.52f), Box(x, y, 0, 0.32f, 0.66f, 0.16f),
                    Box(x, y, -0.51f, 0.62f, 0.15f, 0.2f), Box(x, y, 0, 0.62f, 0.15f, 0.2f), Box(x, y, 0.51f, 0.62f, 0.15f, 0.2f)),
                Math.Min(Box(x, y, 0, -0.66f, 0.17f, 0.22f), Circle(x, y, 0, -0.44f, 0.17f))),
            ["infantry"] = (x, y) => Union(
                Polygon(x, y, 0.82f, 0.82f, 0.46f, 0.76f, -0.38f, -0.1f, -0.1f, -0.38f, 0.76f, 0.46f),
                Line(x, y, -0.6f, 0.02f, 0.02f, -0.6f, 0.09f), Line(x, y, -0.3f, -0.3f, -0.72f, -0.72f, 0.1f)),
            ["archer"] = (x, y) => Union(
                Arc(x, y, -0.3f, 0, 0.82f, 0.09f, 1.15f), Line(x, y, 0.04f, 0.74f, 0.04f, -0.74f, 0.035f),
                Line(x, y, -0.78f, 0, 0.6f, 0, 0.055f), Triangle(x, y, 0.92f, 0, 0.58f, 0.2f, 0.58f, -0.2f)),
            ["cavalry"] = (x, y) => Cut(Union(
                    Math.Max(Math.Abs(Circle(x, y, 0, 0.12f, 0.58f)) - 0.17f, -(y - 0.0f)),
                    Line(x, y, -0.58f, 0.02f, -0.44f, -0.7f, 0.17f), Line(x, y, 0.58f, 0.02f, 0.44f, -0.7f, 0.17f)),
                Union(Circle(x, y, -0.41f, 0.53f, 0.06f), Circle(x, y, 0.41f, 0.53f, 0.06f),
                    Circle(x, y, -0.55f, -0.12f, 0.06f), Circle(x, y, 0.55f, -0.12f, 0.06f))),
            ["siege"] = (x, y) => Union(
                Math.Abs(Circle(x, y, 0, 0, 0.7f)) - 0.13f, Circle(x, y, 0, 0, 0.2f),
                Line(x, y, 0, -0.7f, 0, 0.7f, 0.06f), Line(x, y, -0.61f, -0.35f, 0.61f, 0.35f, 0.06f),
                Line(x, y, -0.61f, 0.35f, 0.61f, -0.35f, 0.06f)),
            ["home"] = (x, y) => Cut(Union(Triangle(x, y, 0, 0.82f, -0.86f, 0.02f, 0.86f, 0.02f), Box(x, y, 0, -0.32f, 0.58f, 0.42f)),
                Box(x, y, 0, -0.5f, 0.17f, 0.28f)),
            ["plus"] = (x, y) => Union(Box(x, y, 0, 0, 0.62f, 0.12f), Box(x, y, 0, 0, 0.12f, 0.62f)),
            ["minus"] = (x, y) => Box(x, y, 0, 0, 0.62f, 0.12f),
            ["close"] = (x, y) => Union(Line(x, y, -0.5f, -0.5f, 0.5f, 0.5f, 0.11f), Line(x, y, -0.5f, 0.5f, 0.5f, -0.5f, 0.11f)),
            ["left"] = (x, y) => Union(Line(x, y, 0.26f, 0.56f, -0.3f, 0, 0.11f), Line(x, y, -0.3f, 0, 0.26f, -0.56f, 0.11f)),
            ["right"] = (x, y) => Union(Line(x, y, -0.26f, 0.56f, 0.3f, 0, 0.11f), Line(x, y, 0.3f, 0, -0.26f, -0.56f, 0.11f)),
            ["report"] = (x, y) => Cut(Box(x, y, 0, 0, 0.8f, 0.56f) - 0.04f,
                Union(Line(x, y, -0.8f, 0.5f, 0, -0.08f, 0.05f), Line(x, y, 0, -0.08f, 0.8f, 0.5f, 0.05f))),
            ["alliance"] = (x, y) => Union(Person(x, y, 0, 0.42f, 1f),
                Cut(Union(Person(x, y, -0.58f, 0.24f, 0.76f), Person(x, y, 0.58f, 0.24f, 0.76f)), Person(x, y, 0, 0.42f, 1f) - 0.09f)),
            ["network"] = (x, y) => Union(Circle(x, y, 0, -0.56f, 0.14f),
                Math.Max(Math.Min(Math.Abs(Circle(x, y, 0, -0.56f, 0.5f)) - 0.09f, Math.Abs(Circle(x, y, 0, -0.56f, 0.92f)) - 0.09f),
                    Math.Abs(x) * 0.8f - (y + 0.5f))),
            ["clock"] = (x, y) => Union(Math.Abs(Circle(x, y, 0, 0, 0.7f)) - 0.1f,
                Line(x, y, 0, 0, 0, 0.42f, 0.08f), Line(x, y, 0, 0, 0.28f, -0.14f, 0.08f)),
            ["sack"] = (x, y) => Union(Ellipse(x, y, 0, -0.26f, 0.64f, 0.56f), Box(x, y, 0, 0.34f, 0.24f, 0.07f) - 0.03f,
                Triangle(x, y, 0, 0.36f, -0.36f, 0.82f, 0.36f, 0.82f)),
            ["castle"] = (x, y) => Cut(Union(
                    Box(x, y, 0, -0.34f, 0.5f, 0.42f), Box(x, y, -0.54f, -0.16f, 0.22f, 0.6f), Box(x, y, 0.54f, -0.16f, 0.22f, 0.6f),
                    Triangle(x, y, -0.54f, 0.92f, -0.86f, 0.4f, -0.22f, 0.4f), Triangle(x, y, 0.54f, 0.92f, 0.22f, 0.4f, 0.86f, 0.4f),
                    Box(x, y, 0, 0.16f, 0.1f, 0.14f)),
                Union(Box(x, y, 0, -0.62f, 0.16f, 0.2f), Circle(x, y, 0, -0.42f, 0.16f))),
            ["crown"] = (x, y) => Union(
                Polygon(x, y, -0.66f, -0.34f, -0.84f, 0.46f, -0.38f, 0.06f, 0, 0.7f, 0.38f, 0.06f, 0.84f, 0.46f, 0.66f, -0.34f),
                Box(x, y, 0, -0.56f, 0.66f, 0.1f)),
            ["pin"] = (x, y) => Cut(Union(Circle(x, y, 0, 0.32f, 0.54f), Triangle(x, y, 0, -0.92f, -0.47f, 0.06f, 0.47f, 0.06f)),
                Circle(x, y, 0, 0.32f, 0.22f)),
            ["recall"] = (x, y) => Union(Line(x, y, -0.4f, 0.4f, 0.3f, 0.4f, 0.11f), Line(x, y, -0.4f, -0.4f, 0.3f, -0.4f, 0.11f),
                Arc(x, y, 0.3f, 0, 0.4f, 0.11f, 1.57f), Triangle(x, y, -0.9f, 0.4f, -0.36f, 0.78f, -0.36f, 0.02f)),
            ["alert"] = (x, y) => Cut(Triangle(x, y, 0, 0.86f, -0.94f, -0.74f, 0.94f, -0.74f),
                Union(Line(x, y, 0, 0.32f, 0, -0.16f, 0.09f), Circle(x, y, 0, -0.48f, 0.1f))),
            ["chat"] = (x, y) => Cut(Union(Box(x, y, 0, 0.14f, 0.74f, 0.46f) - 0.08f, Triangle(x, y, -0.5f, -0.9f, -0.56f, -0.2f, 0.06f, -0.3f)),
                Union(Circle(x, y, -0.4f, 0.14f, 0.11f), Circle(x, y, 0, 0.14f, 0.11f), Circle(x, y, 0.4f, 0.14f, 0.11f))),
            ["pointer"] = (x, y) => Triangle(x, y, 0.8f, 0, -0.5f, 0.8f, -0.5f, -0.8f),
            ["info"] = (x, y) => Union(Circle(x, y, 0, 0.6f, 0.17f), Box(x, y, 0, -0.24f, 0.13f, 0.5f) - 0.02f),
            ["tower"] = (x, y) => Union(Box(x, y, 0, -0.78f, 0.56f, 0.16f), Polygon(x, y, -0.42f, -0.7f, -0.3f, 0.4f, 0.3f, 0.4f, 0.42f, -0.7f),
                Box(x, y, 0, 0.46f, 0.46f, 0.12f), Box(x, y, -0.35f, 0.72f, 0.11f, 0.18f), Box(x, y, 0, 0.72f, 0.11f, 0.18f), Box(x, y, 0.35f, 0.72f, 0.11f, 0.18f)),
            ["fort"] = (x, y) => Union(Box(x, y, 0, -0.78f, 0.9f, 0.16f), Box(x, y, 0, -0.3f, 0.5f, 0.5f),
                Box(x, y, -0.62f, -0.1f, 0.22f, 0.62f), Box(x, y, 0.62f, -0.1f, 0.22f, 0.62f),
                Triangle(x, y, -0.62f, 0.94f, -0.94f, 0.46f, -0.3f, 0.46f), Triangle(x, y, 0.62f, 0.94f, 0.3f, 0.46f, 0.94f, 0.46f)),
            ["figure"] = (x, y) => Union(Ellipse(x, y, 0, -0.8f, 0.56f, 0.16f), Polygon(x, y, -0.4f, -0.74f, -0.14f, 0.16f, 0.14f, 0.16f, 0.4f, -0.74f),
                Ellipse(x, y, 0, 0.14f, 0.34f, 0.1f), Circle(x, y, 0, 0.52f, 0.34f)),
            ["cloth"] = (x, y) => Polygon(x, y, -0.8f, 0.94f, 0.8f, 0.94f, 0.8f, -0.92f, 0, -0.5f, -0.8f, -0.92f),
            ["wax"] = (x, y) => (float)(Circle(x, y, 0, 0, 0.84f) + 0.055f * Math.Sin(Math.Atan2(y, x) * 7 + 0.6f) + 0.03f * Math.Sin(Math.Atan2(y, x) * 3)),
            ["octagon"] = (x, y) => Octagon(x, y, 0.92f),
            ["octagonline"] = (x, y) => Math.Abs(Octagon(x, y, 0.87f)) - 0.05f,
            ["spikes"] = (x, y) => Spikes(x, y, 0.7f),
            ["spikesline"] = (x, y) => Math.Abs(Spikes(x, y, 0.65f)) - 0.05f,
            ["sun"] = (x, y) => Union(Math.Max(Circle(x, y, 0, -0.34f, 0.46f), -0.34f - y), Line(x, y, -0.84f, -0.56f, 0.84f, -0.56f, 0.09f),
                Line(x, y, 0, 0.36f, 0, 0.78f, 0.09f), Line(x, y, -0.5f, 0.16f, -0.78f, 0.44f, 0.09f), Line(x, y, 0.5f, 0.16f, 0.78f, 0.44f, 0.09f)),
            ["wave"] = (x, y) => Union(Wave(x, y, 0.5f), Wave(x, y, 0), Wave(x, y, -0.5f)),
            ["flame"] = (x, y) => Cut(Union(Circle(x, y, 0, -0.34f, 0.52f), Triangle(x, y, 0.1f, 0.94f, -0.47f, -0.1f, 0.47f, -0.1f)),
                Union(Circle(x, y, 0, -0.5f, 0.2f), Triangle(x, y, 0, 0.06f, -0.17f, -0.4f, 0.17f, -0.4f))),
            ["fangs"] = (x, y) => Union(Line(x, y, -0.76f, 0.66f, 0.76f, 0.66f, 0.13f),
                Triangle(x, y, -0.42f, -0.86f, -0.78f, 0.6f, -0.1f, 0.6f), Triangle(x, y, 0.42f, -0.86f, 0.1f, 0.6f, 0.78f, 0.6f)),
            ["hex"] = (x, y) => Hexagon(x, y, 0.92f),
            ["hexline"] = (x, y) => Math.Abs(Hexagon(x, y, 0.88f)) - 0.05f,
            ["shield"] = (x, y) => Shield(x, y, 1),
            ["shieldline"] = (x, y) => Math.Abs(Shield(x, y, 0.94f)) - 0.05f,
            ["ring"] = (x, y) => Math.Abs(Circle(x, y, 0, 0, 0.86f)) - 0.07f,
            ["disc"] = (x, y) => Circle(x, y, 0, 0, 0.94f),
            ["selection"] = Selection,
            ["reticle"] = (x, y) => Union(Math.Abs(Circle(x, y, 0, 0, 0.6f)) - 0.04f, Circle(x, y, 0, 0, 0.07f),
                Line(x, y, 0, 0.5f, 0, 0.9f, 0.04f), Line(x, y, 0, -0.5f, 0, -0.9f, 0.04f),
                Line(x, y, 0.5f, 0, 0.9f, 0, 0.04f), Line(x, y, -0.5f, 0, -0.9f, 0, 0.04f))
        };

        public static IEnumerable<string> Names => Shapes.Keys;

        /// <summary>Coverage per pixel, bottom row first.</summary>
        public static float[] Draw(string name, int size)
        {
            var shape = Shapes[name];
            var result = new float[size * size];
            for (var py = 0; py < size; py++)
            for (var px = 0; px < size; px++)
            {
                var distance = shape((px + 0.5f) / size * 2 - 1, (py + 0.5f) / size * 2 - 1);
                result[py * size + px] = Coverage(distance * size / 2);
            }
            return result;
        }

        /// <summary>Zero line width means filled.</summary>
        public static float[] DrawPanel(int size, float cut, float line)
        {
            var result = new float[size * size];
            var half = size / 2f;
            for (var py = 0; py < size; py++)
            for (var px = 0; px < size; px++)
            {
                var x = Math.Abs(px + 0.5f - half);
                var y = Math.Abs(py + 0.5f - half);
                var distance = Math.Max(Math.Max(x, y) - half, (x + y - (size - cut)) * 0.7071f) + 0.5f;
                if (line > 0) distance = Math.Max(distance, -(distance + line));
                result[py * size + px] = Coverage(distance);
            }
            return result;
        }

        /// <summary>A blurred panel. The blur starts at the edge of the sprite.</summary>
        public static float[] DrawShadow(int size, float cut, float blur)
        {
            var result = new float[size * size];
            var half = size / 2f;
            for (var py = 0; py < size; py++)
            for (var px = 0; px < size; px++)
            {
                var x = Math.Abs(px + 0.5f - half);
                var y = Math.Abs(py + 0.5f - half);
                var inside = -Math.Max(Math.Max(x, y) - half, (x + y - (size - cut)) * 0.7071f);
                var t = Math.Max(0, Math.Min(1, inside / blur));
                result[py * size + px] = t * t * (3 - 2 * t);
            }
            return result;
        }

        /// <summary>A disc that fades out towards the edge.</summary>
        public static float[] DrawGlow(int size)
        {
            var result = new float[size * size];
            for (var py = 0; py < size; py++)
            for (var px = 0; px < size; px++)
            {
                var t = Math.Max(0, -Circle((px + 0.5f) / size * 2 - 1, (py + 0.5f) / size * 2 - 1, 0, 0, 1));
                result[py * size + px] = t * t * (3 - 2 * t);
            }
            return result;
        }

        private static float Coverage(float pixels) => Math.Max(0, Math.Min(1, 0.5f - pixels));

        private static float Wheat(float x, float y)
        {
            var d = Line(x, y, 0, -0.9f, 0, 0.5f, 0.05f);
            d = Math.Min(d, Ellipse(x, y, 0, 0.7f, 0.14f, 0.24f));
            for (var i = 0; i < 3; i++)
            {
                var cy = 0.34f - i * 0.36f;
                d = Math.Min(d, Leaf(x, y, 0.27f, cy));
                d = Math.Min(d, Leaf(-x, y, 0.27f, cy));
            }
            return d;
        }

        private static float Person(float x, float y, float cx, float headY, float scale) => Math.Min(
            Circle(x, y, cx, headY, 0.25f * scale),
            Math.Max(Ellipse(x, y, cx, headY - 0.98f * scale, 0.44f * scale, 0.62f * scale), -0.62f - y));

        private static float Leaf(float x, float y, float cx, float cy)
        {
            const float cos = 0.766f, sin = 0.643f;
            var dx = x - cx;
            var dy = y - cy;
            return Ellipse(dx * cos - dy * sin, dx * sin + dy * cos, 0, 0, 0.13f, 0.27f);
        }

        private static float Selection(float x, float y)
        {
            var ring = Math.Abs(Hexagon(x, y, 0.86f)) - 0.06f;
            return Math.Max(ring, 0.22f - Math.Abs(x));
        }

        private static float Union(params float[] distances)
        {
            var result = distances[0];
            for (var i = 1; i < distances.Length; i++) result = Math.Min(result, distances[i]);
            return result;
        }

        private static float Cut(float from, float what) => Math.Max(from, -what);

        private static float Circle(float x, float y, float cx, float cy, float r) =>
            (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;

        private static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            var nx = (x - cx) / rx;
            var ny = (y - cy) / ry;
            return ((float)Math.Sqrt(nx * nx + ny * ny) - 1) * Math.Min(rx, ry);
        }

        private static float Box(float x, float y, float cx, float cy, float hx, float hy) =>
            Math.Max(Math.Abs(x - cx) - hx, Math.Abs(y - cy) - hy);

        private static float Line(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float dx = bx - ax, dy = by - ay;
            var t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)));
            return Circle(x, y, ax + dx * t, ay + dy * t, r);
        }

        private static float Arc(float x, float y, float cx, float cy, float r, float width, float halfAngle)
        {
            var angle = Math.Abs(Math.Atan2(y - cy, x - cx));
            if (angle < halfAngle) return Math.Abs(Circle(x, y, cx, cy, r)) - width;
            var ex = cx + r * (float)Math.Cos(halfAngle);
            var ey = r * (float)Math.Sin(halfAngle);
            return Circle(x, Math.Abs(y - cy), ex, ey, width);
        }

        private static float Shield(float x, float y, float scale) => Polygon(x / scale, y / scale,
            -0.8f, 0.82f, 0, 0.94f, 0.8f, 0.82f, 0.8f, -0.2f, 0, -0.94f, -0.8f, -0.2f) * scale;

        private static float Octagon(float x, float y, float r) =>
            Math.Max(Math.Max(Math.Abs(x), Math.Abs(y)), (Math.Abs(x) + Math.Abs(y)) * 0.7071f) - r;

        /// <summary>Two squares, one of them turned.</summary>
        private static float Spikes(float x, float y, float r) =>
            Math.Min(Math.Max(Math.Abs(x), Math.Abs(y)), (Math.Abs(x) + Math.Abs(y)) * 0.7071f) - r;

        private static float Wave(float x, float y, float height) =>
            Math.Max((Math.Abs(y - height - 0.16f * (float)Math.Sin(x * 6)) - 0.12f) * 0.75f, Math.Abs(x) - 0.86f);

        private static float Hexagon(float x, float y, float r) // pointy top
        {
            x = Math.Abs(x);
            y = Math.Abs(y);
            return Math.Max(x, x * 0.5f + y * 0.866f) - r * 0.866f;
        }

        private static float Triangle(float x, float y, float ax, float ay, float bx, float by, float cx, float cy) =>
            Polygon(x, y, ax, ay, bx, by, cx, cy);

        private static float Polygon(float x, float y, params float[] p)
        {
            var count = p.Length / 2;
            var best = float.MaxValue;
            var inside = false;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                float ax = p[i * 2], ay = p[i * 2 + 1], bx = p[j * 2], by = p[j * 2 + 1];
                best = Math.Min(best, Line(x, y, ax, ay, bx, by, 0));
                if (ay > y != by > y && x < (bx - ax) * (y - ay) / (by - ay) + ax) inside = !inside;
            }
            return inside ? -best : best;
        }
    }
}
