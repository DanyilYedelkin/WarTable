using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Ways to move around the map without dragging it.</summary>
    public sealed class NavigationPresenter
    {
        private const float ZoomStep = 1.5f;
        private const float HomeMargin = 40f;

        private readonly HudView _hud;
        private readonly GameClient _client;
        private readonly MapViewport _viewport;
        private int _seenVersion = -1;

        public NavigationPresenter(HudView hud, GameClient client, MapViewport viewport, Material miniMap, float worldSize)
        {
            _hud = hud;
            _client = client;
            _viewport = viewport;

            hud._homeButton.onClick.AddListener(GoHome);
            hud._homeArrow._button.onClick.AddListener(GoHome);
            hud._zoomInButton.onClick.AddListener(() => viewport.FocusOn(viewport.Center, viewport.Zoom * ZoomStep));
            hud._zoomOutButton.onClick.AddListener(() => viewport.FocusOn(viewport.Center, viewport.Zoom / ZoomStep));
            hud._miniMap.Bind(miniMap, worldSize, Home);
            hud._miniMap.Picked += position => viewport.FocusOn(position, viewport.Zoom);
            hud._miniMap.Dragged += position => viewport.JumpTo(position, viewport.Zoom);
            client.PlayerChanged += ShowAttack;
        }

        private Float2 Home => _client.Nodes[_client.HomeId].Position;

        public void Tick()
        {
            if (_seenVersion == _viewport.Version) return;
            _seenVersion = _viewport.Version;
            _hud._miniMap.ShowView(_viewport);
            PointHome();
        }

        private void GoHome() => _viewport.FocusOn(Home, MapPresenter.CloseZoom);

        private void ShowAttack()
        {
            var attack = AttackRules.FindFirst(_client.Traffic, _client.Nodes);
            _hud._miniMap.SetAttack(attack != null ? _client.Nodes[attack.TargetId] : null);
        }

        private void PointHome()
        {
            var view = _viewport.WorldToView(Home);
            var isVisible = Mathf.Abs(view.X) < _viewport.ViewSize.X / 2 + HomeMargin && Mathf.Abs(view.Y) < _viewport.ViewSize.Y / 2 + HomeMargin;
            if (isVisible) _hud._homeArrow.Hide();
            else _hud._homeArrow.Point(_hud.transform.TransformPoint(view.ToVector2()), Mathf.RoundToInt(Float2.Distance(_viewport.Center, Home)));
        }
    }
}
