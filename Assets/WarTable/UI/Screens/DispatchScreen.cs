using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class DispatchScreen : UiScreen
    {
        [SerializeField] internal TMP_Text _title;
        [SerializeField] internal TroopRow[] _rows;
        [SerializeField] internal Button _recommendButton;
        [SerializeField] internal Button _allButton;
        [SerializeField] internal Button _clearButton;
        [SerializeField] internal BarView _balance;
        [SerializeField] internal TMP_Text _ourPower;
        [SerializeField] internal TMP_Text _theirPower;
        [SerializeField] internal TMP_Text _forecast;
        [SerializeField] internal TMP_Text _travelTime;
        [SerializeField] internal TMP_Text _carry;
        [SerializeField] internal Button _sendButton;

        private readonly TextBuffer _text = new TextBuffer(24);

        public event Action<TroopType, int> TroopsChanged;
        public event Action RecommendClicked;
        public event Action AllClicked;
        public event Action ClearClicked;
        public event Action SendClicked;

        protected override void Awake()
        {
            base.Awake();
            foreach (var row in _rows) row.CountChanged += (type, count) => TroopsChanged?.Invoke(type, count);
            _recommendButton.onClick.AddListener(() => RecommendClicked?.Invoke());
            _allButton.onClick.AddListener(() => AllClicked?.Invoke());
            _clearButton.onClick.AddListener(() => ClearClicked?.Invoke());
            _sendButton.onClick.AddListener(() => SendClicked?.Invoke());
        }

        public void Setup(MapNode target, Army available)
        {
            _title.text = Loc.Format("dispatch.title", Loc.NodeTitle(target));
            for (var i = 0; i < _rows.Length; i++) _rows[i].Setup((TroopType)i, available[(TroopType)i]);
        }

        public void SetArmy(Army army)
        {
            for (var i = 0; i < _rows.Length; i++) _rows[i].SetCount(army[(TroopType)i]);
        }

        /// <summary>Runs on every slider step, hence no strings are built here.</summary>
        public void SetSummary(Army army, int garrisonPower, Forecast forecast, double travelSeconds)
        {
            var power = army.Power;
            Write(_ourPower, _text.Clear().AppendInt(power));
            Write(_theirPower, _text.Clear().AppendInt(garrisonPower));
            Write(_carry, _text.Clear().AppendCompact(army.CarryCapacity));
            if (army.IsEmpty) Write(_travelTime, _text.Clear().Append('-'));
            else Write(_travelTime, _text.Clear().AppendDuration(travelSeconds));

            _balance.Set(power + garrisonPower > 0 ? power / (float)(power + garrisonPower) : 0);
            _balance.SetColor(_theme.ForecastColor(forecast));
            _forecast.text = Loc.Forecast(forecast);
            _forecast.color = _theme.ForecastColor(forecast);
            _sendButton.interactable = !army.IsEmpty;
        }

        private static void Write(TMP_Text label, TextBuffer text) => label.SetCharArray(text.Chars, 0, text.Length);
    }
}
