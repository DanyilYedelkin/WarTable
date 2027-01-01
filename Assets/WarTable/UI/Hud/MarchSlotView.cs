using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MarchSlotView : MonoBehaviour
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal Button _button;
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal Button _recallButton;
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal BarView _progress;

        private readonly TextBuffer _text = new TextBuffer(16);
        private object _shown;
        private double _startAt;
        private double _endAt;
        private bool _isWaiting;
        private bool _isRecalling;
        private long _shownSeconds;

        public event Action<MarchSlotView> Clicked;
        public event Action<long> RecallClicked;

        /// <summary>Null while a rally is gathering.</summary>
        public March March { get; private set; }
        public int TargetId { get; private set; }

        private void Awake()
        {
            _button.onClick.AddListener(() => Clicked?.Invoke(this));
            _recallButton.onClick.AddListener(() => RecallClicked?.Invoke(March.Key));
        }

        public void Clear()
        {
            _shown = null;
            gameObject.SetActive(false);
        }

        public void SetMarch(March march, MapNode target, bool isRecalling)
        {
            if (ReferenceEquals(_shown, march) && _isRecalling == isRecalling) return;
            March = march;
            _isRecalling = isRecalling;
            _icon.sprite = _theme.NodeIcons[(int)target.Kind];
            var isStationed = march.Phase == MarchPhase.Stationed;
            var waiting = march.Phase == MarchPhase.Pending || isRecalling ? "march.sending" : isStationed ? "march.stationed" : null;
            Show(march, target, _theme.MarchColor(march), march.StartAt, march.EndAt, waiting, isStationed ? 1 : 0);
            _recallButton.gameObject.SetActive(march.CanBeRecalled);
            _recallButton.interactable = !isRecalling;
        }

        public void SetRally(Rally rally, MapNode target)
        {
            if (ReferenceEquals(_shown, rally)) return;
            March = rally.March;
            var startAt = March != null ? March.StartAt : rally.StartedAt;
            var endAt = March != null ? March.EndAt : rally.DepartAt;
            _icon.sprite = _theme.RallyIcon;
            Show(rally, target, _theme.Ally, startAt, endAt, rally.State == RallyState.Pending ? "march.sending" : null, 0);
            _recallButton.gameObject.SetActive(false);
        }

        /// <param name="waiting">Key of the text that replaces the timer, or null.</param>
        private void Show(object source, MapNode target, Color color, double startAt, double endAt, string waiting, float progress)
        {
            _shown = source;
            TargetId = target.Id;
            _startAt = startAt;
            _endAt = endAt;
            _isWaiting = waiting != null;
            _shownSeconds = -1;
            gameObject.SetActive(true);
            _title.text = Loc.NodeName(target);
            _progress.SetColor(color);
            if (!_isWaiting) return;
            _status.text = Loc.Get(waiting);
            _progress.Set(progress);
        }

        public void Tick(double now)
        {
            if (_shown == null || _isWaiting) return;
            _progress.Set((float)((now - _startAt) / Math.Max(0.001, _endAt - _startAt)));

            var seconds = (long)Math.Ceiling(Math.Max(0, _endAt - now));
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            if (seconds == 0)
            {
                // arrived, but the server has not confirmed it yet
                _status.text = Loc.Get("march.waiting");
                return;
            }
            _text.Clear().AppendDuration(seconds);
            _status.SetText(_text);
        }
    }
}
