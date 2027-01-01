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

        /// <summary>Space that a screen needs around a place. X left, Y bottom, Z right, W top.</summary>
        public static readonly Vector4 MenuInset = new Vector4(290, 330, 290, 360);
        public static readonly Vector4 CardInset = new Vector4(90, 470, 90, 90);
        private static readonly Vector4 PortraitSheetInset = new Vector4(90, 770, 90, 90);
        private static readonly Vector4 LandscapeSheetInset = new Vector4(90, 90, 1060, 90);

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
            client.NodeChanged += OnNodeChanged;
            client.PlayerChanged += ShowMarches;
            viewport.JumpTo(client.Nodes[client.HomeId].Position, CloseZoom);
        }

        /// <summary>Armies that the player follows. Others don't need the full frame rate.</summary>
        public bool HasMarches { get; private set; }

        public event Action<MapNode> NodePicked;
        public event Action EmptyPicked;

        public static Vector4 SheetInset => ScreenShape.IsLandscape ? LandscapeSheetInset : PortraitSheetInset;

        /// <summary>While it is off, a tap anywhere means "not here".</summary>
        public bool IsPickingEnabled { get; set; } = true;

        public void Tick(double now, float deltaTime, bool acceptGamepad)
        {
            if (acceptGamepad) ReadGamepad(deltaTime);
            _viewport.Tick(deltaTime);
            _view.Tick(_marches, now);
        }

        private void OnNodeChanged(MapNode before, MapNode after)
        {
            _view.NodesChanged(before.Owner != after.Owner);
            if (!after.WasAttackedSince(before)) return;
            _view.Effects.Battle(after);
            _view.PopMarker(after.Id);
        }

        private void ShowMarches()
        {
            _marches.Clear();
            HasMarches = false;
            for (var i = 0; i < _client.Marches.Count; i++)
            {
                _marches.Add(_client.Marches[i]);
                HasMarches |= _client.Marches[i].Phase != MarchPhase.Stationed;
            }
            for (var i = 0; i < _client.Rallies.Count; i++)
            {
                if (_client.Rallies[i].March == null) continue;
                _marches.Add(_client.Rallies[i].March);
                HasMarches = true;
            }
            for (var i = 0; i < _client.Traffic.Count; i++)
            {
                _marches.Add(_client.Traffic[i]);
                HasMarches |= AttackRules.IsAttack(_client.Traffic[i], _client.Nodes);
            }
            _view.SetMarches(_marches);
        }

        public void Select(MapNode node) => _view.Select(node != null ? node.Id : -1);

        /// <summary>Moves the map if a screen covers the node.</summary>
        public void Reveal(MapNode node, Vector4 inset)
        {
            var half = _viewport.ViewSize.ToVector2() / 2;
            var position = _viewport.WorldToView(node.Position).ToVector2();
            var free = new Vector2(Mathf.Clamp(position.x, inset.x - half.x, half.x - inset.z), Mathf.Clamp(position.y, inset.y - half.y, half.y - inset.w));
            if (free != position) _viewport.FocusOn(_viewport.Center + (position - free).ToFloat2() * (1f / _viewport.Zoom), _viewport.Zoom);
        }

        /// <summary>Puts a node in the middle of the area that the target sheet leaves free.</summary>
        public void FocusBesideSheet(MapNode node)
        {
            var inset = SheetInset;
            var middle = new Float2(inset.x - inset.z, inset.y - inset.w) * 0.5f;
            _viewport.FocusOn(node.Position - middle * (1f / CloseZoom), CloseZoom);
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
            if (!IsPickingEnabled || !_view.TryPick(view, out var marker))
            {
                EmptyPicked?.Invoke();
                return;
            }
            if (marker.IsCluster) _viewport.FocusOn(marker.Position, _viewport.Zoom * 1.9f);
            else NodePicked?.Invoke(_client.Nodes[marker.NodeId]);
        }
    }
}
