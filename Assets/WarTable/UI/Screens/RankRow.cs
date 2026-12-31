using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class RankRow : VirtualRow
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal GameObject _highlight;
        [SerializeField] internal TMP_Text _rank;
        [SerializeField] internal TMP_Text _name;
        [SerializeField] internal TMP_Text _role;
        [SerializeField] internal TMP_Text _power;

        private readonly TextBuffer _text = new TextBuffer(16);

        public void Set(int rank, in AllianceMember member)
        {
            var isPlayer = member.Id == AllianceRoster.PlayerId;
            _highlight.SetActive(isPlayer);
            _name.text = isPlayer ? Loc.Get("alliance.you") : member.Name;
            _name.color = isPlayer ? _theme.Accent : _theme.Text;
            _role.text = Loc.Role(member.Role);
            _rank.SetText(_text.Clear().AppendInt(rank));
            _power.SetText(_text.Clear().AppendCompact(member.Power));
        }
    }
}
