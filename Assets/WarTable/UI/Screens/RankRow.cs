using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class RankRow : VirtualRow
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal GameObject _highlight;
        [SerializeField] internal Image _medal;
        [SerializeField] internal TMP_Text _rank;
        [SerializeField] internal TMP_Text _name;
        [SerializeField] internal TMP_Text _role;
        [SerializeField] internal TMP_Text _power;
        [SerializeField] internal Button _mapButton;

        private int _memberId;

        public event Action<int> MapClicked;

        private void Awake() => _mapButton.onClick.AddListener(() => MapClicked?.Invoke(_memberId));

        private readonly TextBuffer _text = new TextBuffer(16);

        public void Set(int rank, in AllianceMember member, bool isOnMap)
        {
            _memberId = member.Id;
            _mapButton.gameObject.SetActive(isOnMap);
            var isPlayer = member.Id == AllianceRoster.PlayerId;
            _highlight.SetActive(isPlayer);
            _name.text = isPlayer ? Loc.Get("alliance.you") : member.Name;
            _name.color = isPlayer ? _theme.Accent : _theme.Text;
            _role.text = Loc.Role(member.Role);
            var hasMedal = rank <= _theme.Medals.Length;
            _medal.enabled = hasMedal;
            if (hasMedal) _medal.color = _theme.Medals[rank - 1];
            _rank.color = hasMedal ? _theme.TextOnAccent : _theme.TextMuted;
            _rank.SetText(_text.Clear().AppendInt(rank));
            _power.SetText(_text.Clear().AppendCompact(member.Power));
        }
    }
}
