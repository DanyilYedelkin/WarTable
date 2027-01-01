using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class TargetSheet : UiScreen
    {
        [SerializeField] internal Image _plate;
        [SerializeField] internal Image _rim;
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal StatCell[] _garrison;
        [SerializeField] internal TMP_Text _secondCaption;
        [SerializeField] internal StatCell[] _secondRow;
        [SerializeField] internal Button _mainButton;
        [SerializeField] internal TMP_Text _mainLabel;
        [SerializeField] internal Button _secondButton;
        [SerializeField] internal TMP_Text _secondLabel;

        private readonly TextBuffer _text = new TextBuffer(64);
        private string _statusPrefix;
        private double _statusEndAt;
        private long _shownSeconds;

        public event Action MainClicked;
        public event Action SecondClicked;

        protected override void Awake()
        {
            base.Awake();
            _mainButton.onClick.AddListener(() => MainClicked?.Invoke());
            _secondButton.onClick.AddListener(() => SecondClicked?.Invoke());
        }

        /// <param name="guards">The player's troops in the base of an ally. Other places show the loot instead.</param>
        public void SetNode(MapNode node, Army guards)
        {
            _plate.sprite = _theme.PlateOf(node);
            _rim.sprite = _theme.RimOf(node);
            _rim.color = _theme.SideColor(node);
            _icon.color = _theme.NodeColor(node);
            _icon.sprite = _theme.NodeIcons[(int)node.Kind];
            _title.text = Loc.NodeTitle(node);
            SetTroops(_garrison, node.Garrison);

            _secondCaption.text = Loc.Get(node.IsAllyBase ? "target.guards" : node.IsRivalBase ? "target.unprotected" : "target.loot");
            if (node.IsAllyBase)
            {
                SetTroops(_secondRow, guards);
                return;
            }
            var loot = BaseRules.Available(node);
            for (var i = 0; i < _secondRow.Length; i++)
                _secondRow[i].Set(_theme.ResourceIcons[i], _theme.ResourceColors[i], loot[(ResourceType)i]);
        }

        private void SetTroops(StatCell[] cells, Army army)
        {
            for (var i = 0; i < cells.Length; i++) cells[i].Set(_theme.TroopIcons[i], _theme.TextMuted, army[(TroopType)i]);
        }

        /// <param name="endAt">Adds a countdown to this moment if it is set.</param>
        public void SetStatus(string text, Color color, double endAt = 0)
        {
            _status.color = color;
            _status.text = text;
            _statusPrefix = text;
            _statusEndAt = endAt;
            _shownSeconds = -1;
        }

        public void Tick(double now)
        {
            if (_statusEndAt <= 0) return;
            var seconds = (long)Math.Ceiling(Math.Max(0, _statusEndAt - now));
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _status.SetText(_text.Clear().Append(_statusPrefix).Append(' ').AppendDuration(seconds));
        }

        public void SetMain(string label, bool isEnabled)
        {
            _mainButton.interactable = isEnabled;
            _mainLabel.text = label;
        }

        /// <param name="label">Null hides the button and gives its place to the main one.</param>
        public void SetSecond(string label, bool isEnabled)
        {
            _secondButton.gameObject.SetActive(label != null);
            ((RectTransform)_mainButton.transform).anchorMax = new Vector2(label != null ? 0.5f : 1, 1);
            if (label == null) return;
            _secondButton.interactable = isEnabled;
            _secondLabel.text = label;
        }
    }
}
