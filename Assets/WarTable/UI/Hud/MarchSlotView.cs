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
        private March _march;
        private long _shownSeconds = -1;

        public event Action<March> Clicked;

        private void Awake() => _button.onClick.AddListener(() => Clicked?.Invoke(_march));

        public void Clear()
        {
            _march = null;
            gameObject.SetActive(false);
        }

        public void SetMarch(March march, MapNode target)
        {
            if (ReferenceEquals(_march, march)) return;
            _march = march;
            _shownSeconds = -1;
            gameObject.SetActive(true);
            _icon.sprite = _theme.NodeIcons[(int)target.Kind];
            _title.text = Loc.NodeTitle(target);
            _progress.SetColor(_theme.MarchColor(march.Phase));
            if (march.Phase != MarchPhase.Pending) return;
            _status.text = Loc.Get("march.sending");
            _progress.Set(0);
        }

        public void Tick(double now)
        {
            if (_march == null || _march.Phase == MarchPhase.Pending) return;
            _progress.Set(_march.Progress(now));

            var seconds = (long)Math.Ceiling(_march.SecondsLeft(now));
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
