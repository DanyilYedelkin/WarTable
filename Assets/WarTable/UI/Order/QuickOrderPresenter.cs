using System;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>
    /// An order with the recommended army. The player holds their base and pulls an arrow to a target, or picks it in the menu of a place.
    /// With a gamepad the arrow ends in the middle of the screen and the map moves under it.
    /// </summary>
    public sealed class QuickOrderPresenter
    {
        private enum Stage
        {
            Idle,
            Drawing,
            Confirming
        }

        private const float GrabRadius = 80f;
        private const float HomeRadius = 56f;
        private const float TargetRadius = 58f;
        private const float EdgeSize = 120f;
        private const float EdgeSpeed = 1100f;

        private readonly GameClient _client;
        private readonly MapPresenter _map;
        private readonly MapView _view;
        private readonly MapViewport _viewport;
        private readonly ScreenStack _screens;
        private readonly OrderCard _card;
        private readonly ToastView _toast;
        private readonly OrderAim _aim = new OrderAim();

        private Stage _stage;
        private int _targetId = OrderAim.NoTarget;
        private OrderPlan _plan;
        private Vector2 _pointer;
        private bool _isPointer;
        private double _now;

        public QuickOrderPresenter(GameClient client, MapPresenter map, MapView view, MapViewport viewport, ScreenStack screens,
            OrderCard card, ToastView toast)
        {
            _client = client;
            _map = map;
            _view = view;
            _viewport = viewport;
            _screens = screens;
            _card = card;
            _toast = toast;

            view.Surface.CanGrab = IsOnHome;
            view.Surface.Grabbed += position => Draw(position, isPointer: true);
            view.Surface.GrabMoved += position => _pointer = position;
            view.Surface.GrabEnded += Release;
            map.EmptyPicked += () => screens.Close(card);
            screens.Register(card);
            card.Closed += End;
            card.SendClicked += Send;
            card.ChangeClicked += Change;
            client.PlayerChanged += Refresh;
            client.NodeChanged += (before, after) => Refresh();
        }

        public event Action<MapNode> Sent;
        /// <summary>The player wants to choose the troops.</summary>
        public event Action<MapNode> ChangeRequested;

        private Vector2 Home => ViewPosition(_client.HomeId);

        public void Tick(double now, float deltaTime, bool acceptGamepad)
        {
            _now = now;
            if (_stage == Stage.Drawing && GameInput.BackPressed) End();
            if (acceptGamepad) ReadGamepad();
            if (_stage == Stage.Drawing) Aim(deltaTime);
            if (_stage != Stage.Idle) FollowTarget(deltaTime);
        }

        /// <summary>Asks for a confirmation without drawing. The arrow grows to the target by itself.</summary>
        public void Confirm(MapNode target)
        {
            _view.Order.Show(Home);
            SetTarget(target.Id);
            OpenCard();
        }

        private bool IsOnHome(Vector2 position) => !_screens.HasModal && Vector2.Distance(position, Home) < GrabRadius;

        private void ReadGamepad()
        {
            if (_stage == Stage.Drawing && !_isPointer)
            {
                if (GameInput.MapSelectPressed || GameInput.MapOrderPressed) Release(isFinished: true);
            }
            else if (_stage == Stage.Idle && GameInput.MapOrderPressed)
            {
                Draw(Vector2.zero, isPointer: false);
            }
        }

        private void Draw(Vector2 position, bool isPointer)
        {
            _screens.CloseAll();
            _stage = Stage.Drawing;
            _pointer = position;
            _isPointer = isPointer;
            _map.IsPickingEnabled = false;
            _aim.Reset();
            _view.Order.Show(Home);
            SetTarget(OrderAim.NoTarget);
            _view.PopMarker(_client.HomeId);
        }

        private void Aim(float deltaTime)
        {
            if (_isPointer) ScrollAtEdges(deltaTime);
            if (_aim.Move(_pointer.ToFloat2(), _view.Visible, _client.Nodes, _viewport)) SetTarget(_aim.TargetId);
        }

        private void ScrollAtEdges(float deltaTime)
        {
            var half = _viewport.ViewSize.ToVector2() / 2;
            var push = new Vector2(EdgePush(_pointer.x, half.x), EdgePush(_pointer.y, half.y));
            if (push != Vector2.zero) _viewport.Pan((push * (-EdgeSpeed * deltaTime)).ToFloat2());
        }

        private static float EdgePush(float position, float half) =>
            Mathf.Sign(position) * Mathf.Clamp01((Mathf.Abs(position) - half + EdgeSize) / EdgeSize);

        private void SetTarget(int targetId)
        {
            _targetId = targetId;
            _map.Select(targetId != OrderAim.NoTarget ? _client.Nodes[targetId] : null);
            if (targetId == OrderAim.NoTarget)
            {
                _view.Order.ClearPlan();
                return;
            }
            _plan = OrderPlan.Create(_client, targetId, _now);
            _view.Order.SetPlan(_plan);
        }

        private void Release(bool isFinished)
        {
            if (_stage != Stage.Drawing) return;
            if (!isFinished || _targetId == OrderAim.NoTarget) End();
            else if (_plan.Error != OrderError.None) Refuse();
            else OpenCard();
        }

        private void OpenCard()
        {
            _stage = Stage.Confirming;
            ShowCard();
            _screens.Open(_card);
            _map.Reveal(_client.Nodes[_targetId], MapPresenter.CardInset);
        }

        private void ShowCard()
        {
            var target = _client.Nodes[_targetId];
            var key = target.IsAllyBase ? "dispatch.reinforce" : target.IsRivalBase ? "dispatch.raid" : "dispatch.title";
            _card.Set(Loc.Format(key, Loc.NodeTitle(target)), _plan, Loc.Plan(_plan));
        }

        /// <summary>The world keeps moving while the card is open.</summary>
        private void Refresh()
        {
            if (_stage == Stage.Idle || _targetId == OrderAim.NoTarget) return;
            SetTarget(_targetId);
            if (_stage != Stage.Confirming) return;
            if (_plan.Error != OrderError.None) Refuse();
            else ShowCard();
        }

        private void Refuse()
        {
            _toast.ShowError(_plan.Error, _card._theme);
            End();
        }

        private void Send()
        {
            var target = _client.Nodes[_targetId];
            var army = _plan.Army;
            End(); // before the order, because it raises PlayerChanged
            if (!_toast.ShowError(_client.Dispatch(target.Id, army), _card._theme)) Sent?.Invoke(target);
        }

        private void Change()
        {
            var target = _client.Nodes[_targetId];
            End();
            ChangeRequested?.Invoke(target);
        }

        private void End()
        {
            if (_stage == Stage.Idle) return;
            _stage = Stage.Idle;
            _targetId = OrderAim.NoTarget;
            _map.IsPickingEnabled = true;
            _map.Select(null);
            _view.Order.Hide();
            _screens.Close(_card);
        }

        /// <summary>The arrow goes from edge to edge, so that both places stay visible.</summary>
        private void FollowTarget(float deltaTime)
        {
            var hasTarget = _targetId != OrderAim.NoTarget;
            var tip = hasTarget ? ViewPosition(_targetId) : _pointer;
            var along = (tip - Home).normalized;
            _view.Order.Follow(Home + along * HomeRadius, hasTarget ? tip - along * TargetRadius : tip, deltaTime);
        }

        private Vector2 ViewPosition(int nodeId) => _viewport.WorldToView(_client.Nodes[nodeId].Position).ToVector2();
    }
}
