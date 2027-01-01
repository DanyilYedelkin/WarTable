using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>The drawn arrow and the forecast next to its tip. Positions are in view units.</summary>
    public sealed class OrderOverlay : MonoBehaviour
    {
        private const float HintDistance = 132f; // a finger must not cover it
        private const float HintPadding = 44f;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal OrderArrow _arrow;
        [SerializeField] internal RectTransform _hint;
        [SerializeField] internal Image _hintEdge;
        [SerializeField] internal TMP_Text _text;

        private Action _hidden;

        private void Awake()
        {
            _hidden = () => gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        public void Show(Vector2 from)
        {
            gameObject.SetActive(true);
            _arrow.Begin(from);
            UiTween.Alpha(_group, 0, 1, 0.1f);
        }

        public void Hide()
        {
            if (gameObject.activeSelf) UiTween.Alpha(_group, _group.alpha, 0, _theme.HideDuration, 0, _hidden);
        }

        public void SetPlan(in OrderPlan plan)
        {
            var color = _theme.PlanColor(plan);
            _arrow.color = color;
            _hintEdge.color = color;
            _text.color = color;
            _text.text = Loc.PlanWithTime(plan);
            _hint.sizeDelta = new Vector2(_text.GetPreferredValues().x + HintPadding, _hint.sizeDelta.y);
            _hint.gameObject.SetActive(true);
        }

        public void ClearPlan()
        {
            _arrow.color = _theme.Neutral;
            _hint.gameObject.SetActive(false);
        }

        public void Follow(Vector2 from, Vector2 tip, float deltaTime)
        {
            _arrow.Follow(from, tip, UiTween.IsMotionReduced ? 0 : _theme.ArrowLag, deltaTime);
            if (!_hint.gameObject.activeSelf) return;
            var limits = ((RectTransform)transform).rect.size / 2 - _hint.sizeDelta / 2 - new Vector2(20, 20);
            var isBelow = tip.y + HintDistance > limits.y;
            var position = tip + new Vector2(0, isBelow ? -HintDistance : HintDistance);
            _hint.anchoredPosition = new Vector2(Mathf.Clamp(position.x, -limits.x, limits.x), Mathf.Clamp(position.y, -limits.y, limits.y));
        }
    }
}
