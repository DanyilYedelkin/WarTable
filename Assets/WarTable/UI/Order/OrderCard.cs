using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>The only question before a quick order leaves.</summary>
    public sealed class OrderCard : UiScreen
    {
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal TMP_Text _verdict;
        [SerializeField] internal TMP_Text _time;
        [SerializeField] internal StatCell[] _troops;
        [SerializeField] internal Button _sendButton;
        [SerializeField] internal Button _changeButton;

        private readonly TextBuffer _text = new TextBuffer(16);

        public event Action SendClicked;
        public event Action ChangeClicked;

        protected override void Awake()
        {
            base.Awake();
            _sendButton.onClick.AddListener(() => SendClicked?.Invoke());
            _changeButton.onClick.AddListener(() => ChangeClicked?.Invoke());
        }

        public void Set(string title, in OrderPlan plan, string verdict)
        {
            _title.text = title;
            _verdict.text = verdict;
            _verdict.color = _theme.PlanColor(plan);
            _time.SetText(_text.Clear().AppendDuration((long)Math.Ceiling(plan.TravelSeconds)));
            for (var i = 0; i < _troops.Length; i++) _troops[i].Set(_theme.TroopIcons[i], _theme.TextMuted, plan.Army[(TroopType)i]);
        }
    }
}
