using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    [RequireComponent(typeof(Toggle))]
    public sealed class SwitchView : MonoBehaviour
    {
        [SerializeField] internal Toggle _toggle;
        [SerializeField] internal RectTransform _knob;
        [SerializeField] internal float _travel;

        private void Awake() => _toggle.onValueChanged.AddListener(_ => UiTween.Position(_knob, _knob.anchoredPosition, KnobPlace, 0.16f));

        private void OnEnable() => _knob.anchoredPosition = KnobPlace;

        private Vector2 KnobPlace => new Vector2(_toggle.isOn ? _travel : -_travel, 0);
    }
}
