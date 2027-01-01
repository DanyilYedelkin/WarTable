using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>After a battle the player's piece is put on the place, or falls over.</summary>
    public sealed class PieceEffectView : MapEffect
    {
        private const float DropHeight = 130f;
        private const float FallAngle = -96f;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal RectTransform _shadow;
        [SerializeField] internal Image _piece;

        private bool _isVictory;

        public void Play(Float2 position, bool isVictory)
        {
            _isVictory = isVictory;
            _piece.color = _theme.PieceColor(isVictory ? _theme.Player : _theme.Enemy);
            Play(position, _theme.PieceDuration, Ease.Linear);
        }

        public override void SetTweenValue(float value)
        {
            var height = 0f;
            var angle = 0f;
            if (_isVictory) height = DropHeight * (1 - Bounce(Part(value, 0, 0.45f)));
            else angle = FallAngle * Bounce(Part(value, 0.12f, 0.6f));
            _piece.rectTransform.anchoredPosition = new Vector2(0, height);
            _piece.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            _shadow.localScale = Vector3.one * (1 - height / DropHeight * 0.5f);
            _group.alpha = Mathf.Min(Part(value, 0, 0.1f), 1 - Part(value, 0.82f, 1));
        }

        /// <summary>Hits the table and jumps once.</summary>
        private static float Bounce(float t)
        {
            const float hit = 0.62f;
            if (t < hit) return t * t / (hit * hit);
            var left = Mathf.InverseLerp(hit, 1, t) * 2 - 1;
            return 1 - 0.12f * (1 - left * left);
        }
    }
}
