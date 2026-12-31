using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class TargetSheet : UiScreen
    {
        [SerializeField] internal Image _rim;
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal TMP_Text _owner;
        [SerializeField] internal StatCell[] _garrison;
        [SerializeField] internal StatCell[] _loot;
        [SerializeField] internal Button _attackButton;
        [SerializeField] internal TMP_Text _attackLabel;
        [SerializeField] internal Button _rallyButton;
        [SerializeField] internal TMP_Text _rallyLabel;

        public event Action AttackClicked;
        public event Action RallyClicked;

        protected override void Awake()
        {
            base.Awake();
            _attackButton.onClick.AddListener(() => AttackClicked?.Invoke());
            _rallyButton.onClick.AddListener(() => RallyClicked?.Invoke());
        }

        /// <param name="blocker">Reason why the army can't be sent, or null.</param>
        public void SetNode(MapNode node, float distance, string blocker)
        {
            var color = _theme.OwnerColor(node.Owner);
            _rim.color = color;
            _icon.color = color;
            _icon.sprite = _theme.NodeIcons[(int)node.Kind];
            _title.text = Loc.NodeTitle(node);
            _owner.color = color;
            _owner.text = node.IsFriendly
                ? Loc.Get(node.Owner == NodeOwner.Player ? "owner.player" : "owner.ally")
                : Loc.Format(node.Owner == NodeOwner.Enemy ? "owner.enemy" : "owner.neutral", distance.ToString("0"));

            for (var i = 0; i < _garrison.Length; i++) _garrison[i].Set(_theme.TroopIcons[i], node.Garrison[(TroopType)i]);
            for (var i = 0; i < _loot.Length; i++) _loot[i].Set(_theme.ResourceIcons[i], node.Loot[(ResourceType)i]);

            _attackButton.interactable = blocker == null;
            _attackLabel.text = blocker ?? Loc.Get("target.attack");
        }

        /// <param name="label">Null hides the button and gives its place to the attack.</param>
        public void SetRally(string label, bool isEnabled)
        {
            _rallyButton.gameObject.SetActive(label != null);
            ((RectTransform)_attackButton.transform).anchorMax = new Vector2(label != null ? 0.5f : 1, 1);
            if (label == null) return;
            _rallyButton.interactable = isEnabled;
            _rallyLabel.text = label;
        }
    }
}
