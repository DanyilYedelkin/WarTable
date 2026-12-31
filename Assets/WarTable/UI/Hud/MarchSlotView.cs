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

        /// <summary>A free slot takes no space on the map.</summary>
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
            _progress.SetColor(march.Phase == MarchPhase.Returning ? _theme.Player : _theme.Accent);
            if (march.Phase != MarchPhase.Pending) return;
            _status.text = Loc.Get("march.sending");
            _progress.Set(0);
        }

        /// <summary>Called every frame; touches the text once a second.</summary>
        public void Tick(double now)
        {
            if (_march == null || _march.Phase == MarchPhase.Pending) return;
            _progress.Set(_march.Progress(now));

            var seconds = (long)Math.Ceiling(_march.SecondsLeft(now));
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            if (seconds == 0)
            {
                // The timer is over, but only the server knows what happened next.
                _status.text = Loc.Get("march.waiting");
                return;
            }
            _text.Clear().AppendDuration(seconds);
            _status.SetCharArray(_text.Chars, 0, _text.Length);
        }
    }
}
