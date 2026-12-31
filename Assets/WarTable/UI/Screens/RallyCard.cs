using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class RallyCard : MonoBehaviour
    {
        internal const float ActiveHeight = 200;
        internal const float FinishedHeight = 88;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal Button _openButton;
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal TMP_Text _members;
        [SerializeField] internal GameObject _power;
        [SerializeField] internal TMP_Text _ourPower;
        [SerializeField] internal TMP_Text _theirPower;
        [SerializeField] internal BarView _balance;
        [SerializeField] internal Button _actionButton;
        [SerializeField] internal TMP_Text _actionLabel;

        private readonly TextBuffer _text = new TextBuffer(32);
        private Rally _rally;
        private long _shownSeconds;

        public event Action<Rally> Opened;
        public event Action<Rally> ActionClicked;

        private void Awake()
        {
            _openButton.onClick.AddListener(() => Opened?.Invoke(_rally));
            _actionButton.onClick.AddListener(() => ActionClicked?.Invoke(_rally));
        }

        /// <param name="rally">Null if the server has already dropped it from the history.</param>
        public void Set(Rally rally, MapNode target, bool isSending)
        {
            _rally = rally;
            _shownSeconds = -1;
            _openButton.interactable = rally != null;
            _title.text = rally != null ? Loc.Format("rally.title", Loc.NodeTitle(target)) : Loc.Get("rally.over");
            _members.text = rally != null ? Loc.Format("rally.members", rally.Members.Length) : string.Empty;
            _status.text = rally != null ? Loc.RallyState(rally.State) : string.Empty;
            _status.color = rally != null ? _theme.RallyColor(rally.State) : _theme.TextMuted;

            var action = rally != null ? rally.PlayerAction : RallyAction.None;
            _actionButton.gameObject.SetActive(action != RallyAction.None);
            _actionButton.interactable = !isSending;
            if (action != RallyAction.None) _actionLabel.text = isSending ? Loc.Get("rally.pending") : Loc.RallyAction(action);

            var isActive = rally != null && rally.IsActive;
            _power.SetActive(isActive);
            if (!isActive) return;
            var ours = rally.Army.Power;
            var theirs = target.Garrison.Power;
            _ourPower.SetText(_text.Clear().AppendInt(ours));
            _theirPower.SetText(_text.Clear().AppendInt(theirs));
            _balance.Set(ours / (float)Mathf.Max(1, ours + theirs));
            _balance.SetColor(_theme.ForecastColor(Combat.Predict(rally.Army, target.Garrison)));
        }

        public void Tick(double now)
        {
            if (_rally == null || _rally.State != RallyState.Gathering && _rally.State != RallyState.Marching) return;
            var end = _rally.March != null ? _rally.March.EndAt : _rally.DepartAt;
            var seconds = (long)Math.Ceiling(Math.Max(0, end - now));
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _status.SetText(_text.Clear().Append(Loc.RallyState(_rally.State)).Append(' ').AppendDuration(seconds));
        }
    }
}
