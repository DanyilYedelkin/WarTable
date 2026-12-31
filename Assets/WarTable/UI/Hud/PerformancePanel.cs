using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>A dash means that this build doesn't have the counter.</summary>
    public sealed class PerformancePanel : MonoBehaviour
    {
        private const float Interval = 0.5f;
        private const double BytesInMegabyte = 1024 * 1024;

        [SerializeField] internal TMP_Text _fps;
        [SerializeField] internal TMP_Text _frame;
        [SerializeField] internal TMP_Text _garbage;
        [SerializeField] internal TMP_Text _setPass;
        [SerializeField] internal TMP_Text _memory;

        private readonly TextBuffer _text = new TextBuffer(16);
        private ProfilerRecorder _garbageCounter;
        private ProfilerRecorder _setPassCounter;
        private ProfilerRecorder _memoryCounter;
        private float _elapsed;
        private float _worstFrame;
        private long _garbageSum;
        private long _maxSetPass;
        private int _updates;
        private int _rendered;

        private void OnEnable()
        {
            _garbageCounter = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _setPassCounter = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _memoryCounter = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            Restart();
        }

        private void OnDisable()
        {
            _garbageCounter.Dispose();
            _setPassCounter.Dispose();
            _memoryCounter.Dispose();
        }

        public void Tick()
        {
            if (!isActiveAndEnabled) return;
            _elapsed += Time.unscaledDeltaTime;
            _worstFrame = Mathf.Max(_worstFrame, Time.unscaledDeltaTime);
            _garbageSum += _garbageCounter.Valid ? _garbageCounter.LastValue : 0;
            // zero in the frames that are not rendered
            if (_setPassCounter.Valid) _maxSetPass = System.Math.Max(_maxSetPass, _setPassCounter.LastValue);
            _updates++;
            if (OnDemandRendering.willCurrentFrameRender) _rendered++;
            if (_elapsed >= Interval) Show();
        }

        private void Show()
        {
            _fps.SetText(_text.Clear().AppendInt(Mathf.RoundToInt(_rendered / _elapsed)));
            _frame.SetText(_text.Clear().AppendDecimal(_worstFrame * 1000));
            ShowCounter(_garbage, _garbageCounter, _garbageSum / _updates);
            ShowCounter(_setPass, _setPassCounter, _maxSetPass);
            ShowCounter(_memory, _memoryCounter, (long)(_memoryCounter.LastValue / BytesInMegabyte));
            Restart();
        }

        private void ShowCounter(TMP_Text label, ProfilerRecorder counter, long value)
        {
            _text.Clear();
            if (counter.Valid) _text.AppendInt(value);
            else _text.Append('-');
            label.SetText(_text);
        }

        private void Restart()
        {
            _elapsed = 0;
            _worstFrame = 0;
            _garbageSum = 0;
            _maxSetPass = 0;
            _updates = 0;
            _rendered = 0;
        }
    }
}
