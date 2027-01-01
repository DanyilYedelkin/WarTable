using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class ToastView : MonoBehaviour
    {
        private const float Lifetime = 2.6f;
        private const int MaxQueued = 3;

        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal RectTransform _mapPlace;
        [Tooltip("The strip that modal screens leave free.")]
        [SerializeField] internal RectTransform _modalPlace;
        [SerializeField] internal RectTransform _body;
        [SerializeField] internal Image _stripe;
        [SerializeField] internal TMP_Text _text;

        private readonly Queue<(string text, Color color)> _queue = new Queue<(string, Color)>();
        private float _timeLeft;

        private void Awake() => _group.alpha = 0;

        public void Show(string text, Color color)
        {
            if (_queue.Count >= MaxQueued) _queue.Dequeue();
            _queue.Enqueue((text, color));
        }

        /// <summary>Returns false if there is no error.</summary>
        public bool ShowError(OrderError error, UiTheme theme)
        {
            if (error == OrderError.None) return false;
            Show(Loc.Error(error), theme.Enemy);
            return true;
        }

        public void Tick(float deltaTime, bool isCovered)
        {
            var place = isCovered ? _modalPlace : _mapPlace;
            if (_body.parent != place) _body.SetParent(place, false);

            _timeLeft -= deltaTime;
            if (_timeLeft > 0 || _queue.Count == 0) return;

            var (text, color) = _queue.Dequeue();
            _text.text = text;
            _stripe.color = color;
            _timeLeft = Lifetime;
            UiTween.Position(_body, new Vector2(0, 40), Vector2.zero, 0.22f);
            UiTween.Alpha(_group, 0, 1, 0.16f, 0, FadeOutLater);
        }

        private void FadeOutLater() => UiTween.Alpha(_group, 1, 0, 0.25f, Lifetime - 0.55f);
    }
}
