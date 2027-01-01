using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class NetLabPanel : MonoBehaviour
    {
        [SerializeField] internal Toggle _offline;
        [SerializeField] internal Slider _latency;
        [SerializeField] internal Slider _loss;
        [SerializeField] internal TMP_Text _latencyValue;
        [SerializeField] internal TMP_Text _lossValue;
        [SerializeField] internal Toggle _performance;
        [SerializeField] internal Toggle _largeMap;
        [SerializeField] internal Button _logButton;

        public void Bind(NetworkConditions network)
        {
            _offline.SetIsOnWithoutNotify(network.Offline);
            _latency.SetValueWithoutNotify((float)network.Latency * 1000);
            _loss.SetValueWithoutNotify((float)network.LossRate * 100);
            ShowValues();

            _offline.onValueChanged.AddListener(value => network.Offline = value);
            _latency.onValueChanged.AddListener(value =>
            {
                network.Latency = value / 1000;
                network.Jitter = network.Latency * 0.3;
                ShowValues();
            });
            _loss.onValueChanged.AddListener(value =>
            {
                network.LossRate = value / 100;
                ShowValues();
            });
        }

        private void ShowValues()
        {
            _latencyValue.text = Loc.Format("net.ms", Mathf.RoundToInt(_latency.value));
            _lossValue.text = Loc.Format("net.percent", Mathf.RoundToInt(_loss.value));
        }
    }
}
