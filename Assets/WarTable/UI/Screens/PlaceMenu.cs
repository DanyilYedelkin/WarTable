using System;
using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Quick actions around a place on the map.</summary>
    public sealed class PlaceMenu : UiScreen
    {
        private const float Radius = 190f;
        private const float AngleStep = 62f;
        private const float ItemDelay = 0.04f;

        [SerializeField] internal RectTransform _center;
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal TMP_Text _detail;
        [SerializeField] internal PlaceMenuItem _main;
        [SerializeField] internal PlaceMenuItem _second;
        [SerializeField] internal PlaceMenuItem _info;
        [SerializeField] internal Sprite _attackIcon;
        [SerializeField] internal Sprite _raidIcon;
        [SerializeField] internal Sprite _guardIcon;
        [SerializeField] internal Sprite _rallyIcon;
        [SerializeField] internal Sprite _recallIcon;
        [SerializeField] internal Sprite _infoIcon;

        private PlaceMenuItem[] _items;

        public event Action MainClicked;
        public event Action SecondClicked;
        public event Action InfoClicked;

        protected override void Awake()
        {
            base.Awake();
            _items = new[] { _main, _second, _info };
            _main._button.onClick.AddListener(() => MainClicked?.Invoke());
            _second._button.onClick.AddListener(() => SecondClicked?.Invoke());
            _info._button.onClick.AddListener(() => InfoClicked?.Invoke());
        }

        /// <param name="view">From the middle of the screen.</param>
        public void Place(Vector2 view) => _center.anchoredPosition = view;

        public void SetTitle(string title, string detail, Color color)
        {
            _title.text = title;
            _detail.text = detail;
            _detail.color = color;
        }

        public void SetActions(MapNode target, PlaceAction main, PlaceAction second)
        {
            _main.Set(main.Label, main.IsEnabled, target.IsAllyBase ? _guardIcon : target.IsRivalBase ? _raidIcon : _attackIcon);
            _second.Set(second.Label, second.IsEnabled, target.IsAllyBase ? _recallIcon : _rallyIcon);
            _info.Set(Loc.Get("menu.info"), true, _infoIcon);
            _firstSelected = main.Label != null ? _main._button : _info._button;
            for (int i = 0, shown = 0; i < _items.Length; i++)
            {
                if (_items[i].gameObject.activeSelf) ((RectTransform)_items[i].transform).anchoredPosition = PositionOf(shown++);
            }
        }

        protected override void Animate(bool isShown)
        {
            if (!isShown) return;
            for (var i = 0; i < _items.Length; i++)
            {
                var item = (RectTransform)_items[i].transform;
                UiTween.Scale(item, 0, 1, _theme.ShowDuration, i * ItemDelay, Ease.Back);
                UiTween.Position(item, item.anchoredPosition * 0.4f, item.anchoredPosition, _theme.ShowDuration, i * ItemDelay);
            }
        }

        private Vector2 PositionOf(int index)
        {
            var count = 0;
            foreach (var item in _items) count += item.gameObject.activeSelf ? 1 : 0;
            var angle = (90 + ((count - 1) / 2f - index) * AngleStep) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius;
        }
    }
}
