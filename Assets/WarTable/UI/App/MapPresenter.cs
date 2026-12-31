using System;
using System.Collections.Generic;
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
        private readonly List<March> _marches = new List<March>();

        public MapPresenter(MapView view, GameClient client, MapViewport viewport, float worldSize)
        {
            _view = view;
            _client = client;
            _viewport = viewport;
            view.Bind(viewport, client.Nodes, worldSize, client.HomeId);
            view.Surface.Tapped += Pick;
            client.NodeChanged += _ => view.NodesChanged();
            client.PlayerChanged += ShowMarches;
            viewport.JumpTo(client.Nodes[client.HomeId].Position, CloseZoom);
        }

        public event Action<MapNode> NodePicked;
        public event Action EmptyPicked;

        public void Tick(double now, float deltaTime, bool acceptGamepad)
        {
            if (acceptGamepad) ReadGamepad(deltaTime);
            _viewport.Tick(deltaTime);
            _view.Tick(_marches, now);
        }

        private void ShowMarches()
        {
            _marches.Clear();
            for (var i = 0; i < _client.Marches.Count; i++) _marches.Add(_client.Marches[i]);
            for (var i = 0; i < _client.Rallies.Count; i++)
            {
                if (_client.Rallies[i].March != null) _marches.Add(_client.Rallies[i].March);
            }
            _view.SetMarches(_marches);
        }

        public void Select(MapNode node) => _view.Select(node != null ? node.Id : -1);

        public void Reveal(MapNode node)
        {
            var corner = FreeCorner();
            var position = _viewport.WorldToView(node.Position);
            var hidden = new Float2(Mathf.Max(0, position.X - corner.X), Mathf.Min(0, position.Y - corner.Y));
            if (hidden.Length > 0) _viewport.FocusOn(_viewport.Center + hidden * (1f / _viewport.Zoom), _viewport.Zoom);
        }

        /// <summary>Puts a node in the middle of the area that the target sheet leaves free.</summary>
        public void FocusBesideSheet(MapNode node)
        {
            var corner = FreeCorner();
            var middle = new Float2(corner.X - _viewport.ViewSize.X / 2, corner.Y + _viewport.ViewSize.Y / 2) * 0.5f;
            _viewport.FocusOn(node.Position - middle * (1f / CloseZoom), CloseZoom);
        }

        // bottom right corner of the free area: the sheet is at the bottom in portrait and on the right in landscape
        private Float2 FreeCorner()
        {
            var isWide = _viewport.ViewSize.X > _viewport.ViewSize.Y;
            return new Float2(_viewport.ViewSize.X / 2 - (isWide ? 1200 : 90), -_viewport.ViewSize.Y / 2 + (isWide ? 90 : 770));
        }

        private void ReadGamepad(float deltaTime)
        {
            var pan = GameInput.MapPan;
            if (pan.sqrMagnitude > 0.02f)
            {
                var step = pan * (-StickSpeed * deltaTime);
                _viewport.Pan(step.ToFloat2());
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
