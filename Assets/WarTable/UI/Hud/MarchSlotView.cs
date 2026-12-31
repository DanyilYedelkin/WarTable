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
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal BarView _progress;

        private readonly TextBuffer _text = new TextBuffer(16);
        private object _shown;
        private double _startAt;
        private double _endAt;
        private bool _isPending;
        private long _shownSeconds;

        public event Action<MarchSlotView> Clicked;

        /// <summary>Null while a rally is gathering.</summary>
        public March March { get; private set; }
        public int TargetId { get; private set; }

        private void Awake() => _button.onClick.AddListener(() => Clicked?.Invoke(this));

        public void Clear()
        {
            _shown = null;
            gameObject.SetActive(false);
        }

        public void SetMarch(March march, MapNode target)
        {
            if (ReferenceEquals(_shown, march)) return;
            March = march;
            _icon.sprite = _theme.NodeIcons[(int)target.Kind];
            Show(march, target, _theme.MarchColor(march.Phase), march.StartAt, march.EndAt, march.Phase == MarchPhase.Pending);
        }

        public void SetRally(Rally rally, MapNode target)
        {
            if (ReferenceEquals(_shown, rally)) return;
            March = rally.March;
            var startAt = March != null ? March.StartAt : rally.StartedAt;
            var endAt = March != null ? March.EndAt : rally.DepartAt;
            _icon.sprite = _theme.RallyIcon;
            Show(rally, target, _theme.Ally, startAt, endAt, rally.State == RallyState.Pending);
        }

        private void Show(object source, MapNode target, Color color, double startAt, double endAt, bool isPending)
        {
            _shown = source;
            TargetId = target.Id;
            _startAt = startAt;
            _endAt = endAt;
            _isPending = isPending;
            _shownSeconds = -1;
            gameObject.SetActive(true);
            _title.text = Loc.NodeTitle(target);
            _progress.SetColor(color);
            if (!isPending) return;
            _status.text = Loc.Get("march.sending");
            _progress.Set(0);
        }

        public void Tick(double now)
        {
            if (_shown == null || _isPending) return;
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
