using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>What only bases have: name plate, shield with a timer and the crown of the player.</summary>
    public sealed class BaseTagView : MonoBehaviour
    {
        private const float PlatePadding = 54f;
        private const float CharacterWidth = 16.5f;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal RectTransform _plate;
        [SerializeField] internal Image _emblem;
        [SerializeField] internal TMP_Text _name;
        [SerializeField] internal GameObject _crown;
        [SerializeField] internal GameObject _shield;
        [SerializeField] internal TMP_Text _timer;

        private readonly TextBuffer _text = new TextBuffer(24);
        private double _shieldedUntil;
        private long _shownSeconds;

        public void Set(MapNode node)
        {
            var clan = node.Resident.Clan;
            _emblem.sprite = _theme.ClanEmblems[node.Resident.ClanId];
            _emblem.color = _theme.SideColor(node);
            _text.Clear().Append('[').Append(clan.Tag).Append("] ")
                .Append(node.Owner == NodeOwner.Player ? Loc.Get("alliance.you") : node.Resident.Name);
            _name.SetText(_text);
            // measuring the text would allocate
            _plate.sizeDelta = new Vector2(PlatePadding + _text.Length * CharacterWidth, _plate.sizeDelta.y);
            _crown.SetActive(node.Owner == NodeOwner.Player);
            _shieldedUntil = node.ShieldedUntil;
            _shownSeconds = -1;
        }

        public void ShowName(bool isVisible)
        {
            if (_plate.gameObject.activeSelf != isVisible) _plate.gameObject.SetActive(isVisible);
        }

        public void Tick(double now)
        {
            var seconds = (long)Math.Ceiling(Math.Max(0, _shieldedUntil - now));
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _shield.SetActive(seconds > 0);
            if (seconds > 0) _timer.SetText(_text.Clear().AppendDuration(seconds));
        }
    }
}
