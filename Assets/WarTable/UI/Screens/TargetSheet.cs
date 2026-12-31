using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Details of the tapped node. Not modal: the map behind it can still be moved.</summary>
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

        public event Action AttackClicked;

        protected override void Awake()
        {
            base.Awake();
            _attackButton.onClick.AddListener(() => AttackClicked?.Invoke());
        }

        /// <param name="blocker">Why an army cannot be sent, or null if it can.</param>
        public void SetNode(MapNode node, float distance, string blocker)
        {
            var color = _theme.OwnerColor(node.Owner);
            _rim.color = color;
            _icon.color = color;
            _icon.sprite = _theme.NodeIcons[(int)node.Kind];
            _title.text = Loc.NodeTitle(node);
            _owner.color = color;
            _owner.text = node.Owner == NodeOwner.Player
                ? Loc.Get("owner.player")
                : Loc.Format(node.Owner == NodeOwner.Enemy ? "owner.enemy" : "owner.neutral", distance.ToString("0"));

            for (var i = 0; i < _garrison.Length; i++) _garrison[i].Set(_theme.TroopIcons[i], node.Garrison[(TroopType)i]);
            for (var i = 0; i < _loot.Length; i++) _loot[i].Set(_theme.ResourceIcons[i], node.Loot[(ResourceType)i]);

            _attackButton.interactable = blocker == null;
            _attackLabel.text = blocker ?? Loc.Get("target.attack");
        }
    }
}
