using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>Warns about an attack on an ally. A tap shows the place.</summary>
    public sealed class AlertView : MonoBehaviour
    {
        [SerializeField] internal Button _button;
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal TMP_Text _status;
        [SerializeField] internal Transform _icon;

        private readonly TextBuffer _text = new TextBuffer(32);
        private March _attack;
        private string _prefix;
        private long _shownSeconds;

        public event Action<int> Clicked;

        private void Awake() => _button.onClick.AddListener(() => Clicked?.Invoke(_attack.TargetId));

        /// <param name="attack">Null hides the warning.</param>
        public void Set(March attack, MapNode target, bool isHelped)
        {
            if (attack != null && _attack?.Key != attack.Key)
            {
                UiTween.Scale(transform, 0.8f, 1, 0.35f, 0, Ease.Back);
                UiTween.Scale(_icon, 1.6f, 1, 0.6f, 0.1f);
            }
            _attack = attack;
            gameObject.SetActive(attack != null);
            if (attack == null) return;
            _title.text = Loc.Format("alert.title", target.Resident.Name);
            _prefix = Loc.Get(isHelped ? "alert.helped" : "alert.arrives");
            _shownSeconds = -1;
        }

        public void Tick(double now)
        {
            if (_attack == null) return;
            var seconds = (long)Math.Ceiling(Math.Max(0, _attack.EndAt - now));
            if (seconds == _shownSeconds) return;
            _shownSeconds = seconds;
            _status.SetText(_text.Clear().Append(_prefix).Append(' ').AppendDuration(seconds));
        }
    }
}
