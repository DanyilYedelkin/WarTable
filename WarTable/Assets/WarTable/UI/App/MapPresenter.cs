using System;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MapPresenter
    {
        public const float CloseZoom = 78f;

        private const float StickSpeed = 1500f;

        private readonly MapView _view;
        private readonly GameClient _client;
        private readonly MapViewport _viewport;

        public MapPresenter(MapView view, GameClient client, MapViewport viewport, float worldSize)
        {
            _view = view;
            _client = client;
            _viewport = viewport;
            view.Bind(viewport, client.Nodes, worldSize, client.HomeId);
            view.Surface.Tapped += Pick;
            client.NodeChanged += _ => view.NodesChanged();
            client.PlayerChanged += () => view.SetMarches(client.Marches);
            viewport.JumpTo(client.Nodes[client.HomeId].Position, CloseZoom);
        }

        public event Action<MapNode> NodePicked;
        public event Action EmptyPicked;

        public void Tick(double now, float deltaTime, bool acceptGamepad)
        {
            if (acceptGamepad) ReadGamepad(deltaTime);
            _viewport.Tick(deltaTime);
            _view.Tick(_client.Marches, now);
        }

        public void Select(MapNode node) => _view.Select(node != null ? node.Id : -1);

        /// <summary>Moves the map just enough to show a node that the target sheet would cover.</summary>
        public void Reveal(MapNode node)
        {
            // The sheet takes the bottom of a tall screen and the right side of a wide one.
            var isWide = _viewport.ViewSize.X > _viewport.ViewSize.Y;
            var right = _viewport.ViewSize.X / 2 - (isWide ? 1200 : 90);
            var bottom = -_viewport.ViewSize.Y / 2 + (isWide ? 90 : 770);

            var position = _viewport.WorldToView(node.Position);
            var hidden = new Float2(Mathf.Max(0, position.X - right), Mathf.Min(0, position.Y - bottom));
            if (hidden.Length > 0) _viewport.FocusOn(_viewport.Center + hidden * (1f / _viewport.Zoom), _viewport.Zoom);
        }

        private void ReadGamepad(float deltaTime)
        {
            var pan = GameInput.MapPan;
            if (pan.sqrMagnitude > 0.02f)
            {
                var step = pan * (-StickSpeed * deltaTime);
                _viewport.Pan(new Float2(step.x, step.y));
            }
            if (Mathf.Abs(GameInput.MapZoom) > 0.05f) _viewport.ZoomAt(Mathf.Exp(GameInput.MapZoom * 1.6f * deltaTime), default);
            if (GameInput.MapSelectPressed) Pick(Vector2.zero);
        }

        private void Pick(Vector2 view)
        {
            if (!_view.TryPick(view, out var marker))
            {
                EmptyPicked?.Invoke();
                return;
            }
            if (marker.IsCluster) _viewport.FocusOn(marker.Position, _viewport.Zoom * 1.9f);
            else NodePicked?.Invoke(_client.Nodes[marker.NodeId]);
        }
    }
}
