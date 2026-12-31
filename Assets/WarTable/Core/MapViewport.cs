using System;

namespace WarTable.Core
{
    /// <summary>
    /// Camera math of the 2D map: pan, zoom around a point, bounds, inertia. View space is in canvas units
    /// with the origin in the middle of the screen. No Unity types, so every rule here is covered by tests.
    /// </summary>
    public sealed class MapViewport
    {
        private const float FlingDamping = 5f;
        private const float FocusSharpness = 9f;
        private const float RestSpeed = 4f;

        private readonly float _worldSize;
        private Float2 _velocity;
        private Float2 _focusTarget;
        private float _focusZoom;
        private bool _focusing;

        public MapViewport(float worldSize, float minZoom, float maxZoom)
        {
            _worldSize = worldSize;
            MinZoom = minZoom;
            MaxZoom = maxZoom;
            Zoom = minZoom;
            Center = new Float2(worldSize / 2, worldSize / 2);
        }

        /// <summary>World point in the middle of the screen.</summary>
        public Float2 Center { get; private set; }
        /// <summary>Canvas units per world tile.</summary>
        public float Zoom { get; private set; }
        public float MinZoom { get; }
        public float MaxZoom { get; }
        public Float2 ViewSize { get; private set; }
        /// <summary>Grows on every visible change; readers compare it instead of subscribing.</summary>
        public int Version { get; private set; }
        public bool IsMoving => _focusing || _velocity.Length > 0;

        public Float2 WorldToView(Float2 world) => (world - Center) * Zoom;
        public Float2 ViewToWorld(Float2 view) => Center + view * (1f / Zoom);

        public void SetViewSize(float width, float height)
        {
            if (ViewSize.X == width && ViewSize.Y == height) return;
            ViewSize = new Float2(width, height);
            Apply(Center, Zoom);
            Version++;
        }

        public void Pan(Float2 viewDelta)
        {
            Stop();
            Apply(Center - viewDelta * (1f / Zoom), Zoom);
        }

        /// <summary>The world point under <paramref name="pivot"/> stays under it.</summary>
        public void ZoomAt(float factor, Float2 pivot)
        {
            Stop();
            var anchor = ViewToWorld(pivot);
            var zoom = Clamp(Zoom * factor, EffectiveMinZoom, MaxZoom);
            Apply(anchor - pivot * (1f / zoom), zoom);
        }

        public void Fling(Float2 viewVelocity)
        {
            _focusing = false;
            _velocity = viewVelocity;
        }

        public void FocusOn(Float2 world, float zoom)
        {
            _velocity = default;
            _focusing = true;
            _focusZoom = Clamp(zoom, EffectiveMinZoom, MaxZoom);
            _focusTarget = ClampCenter(world, _focusZoom);
        }

        public void JumpTo(Float2 world, float zoom)
        {
            Stop();
            Apply(world, zoom);
        }

        public void Stop()
        {
            _velocity = default;
            _focusing = false;
        }

        public void Tick(float deltaTime)
        {
            if (_focusing)
            {
                var t = 1f - (float)Math.Exp(-FocusSharpness * deltaTime);
                Apply(Float2.Lerp(Center, _focusTarget, t), Zoom + (_focusZoom - Zoom) * t);
                if (Float2.Distance(Center, _focusTarget) * Zoom < 0.5f && Math.Abs(Zoom - _focusZoom) < 0.05f)
                {
                    Apply(_focusTarget, _focusZoom);
                    _focusing = false;
                }
            }
            else if (_velocity.Length > 0)
            {
                Apply(Center - _velocity * (deltaTime / Zoom), Zoom);
                _velocity *= (float)Math.Exp(-FlingDamping * deltaTime);
                if (_velocity.Length < RestSpeed) _velocity = default;
            }
        }

        /// <summary>Never zoom out so far that the void beyond the map becomes visible.</summary>
        private float EffectiveMinZoom => Math.Min(MaxZoom, Math.Max(MinZoom, Math.Max(ViewSize.X, ViewSize.Y) / _worldSize));

        private void Apply(Float2 center, float zoom)
        {
            zoom = Clamp(zoom, EffectiveMinZoom, MaxZoom);
            center = ClampCenter(center, zoom);
            if (center.Equals(Center) && zoom == Zoom) return;
            Center = center;
            Zoom = zoom;
            Version++;
        }

        private Float2 ClampCenter(Float2 center, float zoom)
        {
            var halfX = Math.Min(_worldSize / 2, ViewSize.X / 2 / zoom);
            var halfY = Math.Min(_worldSize / 2, ViewSize.Y / 2 / zoom);
            return new Float2(Clamp(center.X, halfX, _worldSize - halfX), Clamp(center.Y, halfY, _worldSize - halfY));
        }

        private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
    }
}
