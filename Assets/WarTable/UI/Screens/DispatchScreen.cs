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
        [SerializeField] internal GameObject _lootInfo;
        [SerializeField] internal TMP_Text _loot;
        [SerializeField] internal Button _sendButton;
        [SerializeField] internal TMP_Text _sendLabel;
        [SerializeField] internal GameObject _travelInfo;
        [SerializeField] internal GameObject _gatherPicker;
        [SerializeField] internal Button[] _gatherButtons;
        [SerializeField] internal TMP_Text[] _gatherLabels;
        [SerializeField] internal GameObject[] _gatherMarks;

        private readonly TextBuffer _text = new TextBuffer(24);

        public event Action<TroopType, int> TroopsChanged;
        public event Action RecommendClicked;
        public event Action AllClicked;
        public event Action ClearClicked;
        public event Action SendClicked;

        public int GatherSeconds { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            foreach (var row in _rows) row.CountChanged += (type, count) => TroopsChanged?.Invoke(type, count);
            _recommendButton.onClick.AddListener(() => RecommendClicked?.Invoke());
            _allButton.onClick.AddListener(() => AllClicked?.Invoke());
            _clearButton.onClick.AddListener(() => ClearClicked?.Invoke());
            _sendButton.onClick.AddListener(() => SendClicked?.Invoke());
            for (var i = 0; i < _gatherButtons.Length; i++)
            {
                var option = i;
                _gatherButtons[i].onClick.AddListener(() => PickGatherTime(option));
                _gatherLabels[i].SetText(_text.Clear().AppendDuration(RallyRules.GatherSeconds[i]));
            }
            PickGatherTime(1);
        }

        public void Setup(string title, string sendLabel, bool picksGatherTime)
        {
            _title.text = title;
            _sendLabel.text = sendLabel;
            _gatherPicker.SetActive(picksGatherTime);
            _travelInfo.SetActive(!picksGatherTime);
        }

        public void SetAvailable(Army available)
        {
            for (var i = 0; i < _rows.Length; i++) _rows[i].Setup((TroopType)i, available[(TroopType)i]);
        }

        public void SetArmy(Army army)
        {
            for (var i = 0; i < _rows.Length; i++) _rows[i].SetCount(army[(TroopType)i]);
        }

        /// <param name="power">With everyone who fights on the same side.</param>
        public void SetSummary(Army army, int power, int theirPower, Forecast forecast, double travelSeconds)
        {
            _ourPower.SetText(_text.Clear().AppendInt(power));
            _theirPower.SetText(_text.Clear().AppendInt(theirPower));
            if (army.IsEmpty) _travelTime.SetText(_text.Clear().Append('-'));
            else _travelTime.SetText(_text.Clear().AppendDuration(travelSeconds));

            _balance.Set(power + theirPower > 0 ? power / (float)(power + theirPower) : 0);
            _balance.SetColor(_theme.ForecastColor(forecast));
            SetVerdict(Loc.Forecast(forecast), _theme.ForecastColor(forecast));
            _sendButton.interactable = !army.IsEmpty;
        }

        public void SetVerdict(string text, Color color)
        {
            _forecast.text = text;
            _forecast.color = color;
        }

        public void SetLoot(int expected, int capacity)
        {
            _lootInfo.SetActive(true);
            _loot.SetText(_text.Clear().AppendCompact(expected).Append(" / ").AppendCompact(capacity));
        }

        public void HideLoot() => _lootInfo.SetActive(false);

        private void PickGatherTime(int option)
        {
            GatherSeconds = RallyRules.GatherSeconds[option];
            for (var i = 0; i < _gatherMarks.Length; i++) _gatherMarks[i].SetActive(i == option);
        }
    }
}
