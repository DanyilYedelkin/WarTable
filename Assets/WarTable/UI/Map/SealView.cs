using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>The wax seal that is pressed on a sent order.</summary>
    public sealed class SealView : MapEffect
    {
        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;

        public void Play(Float2 position) => Play(position, _theme.SealDuration, Ease.Linear);

        public override void SetTweenValue(float value)
        {
            var press = Part(value, 0, 0.28f);
            press *= press; // falls faster and faster
            var squash = Mathf.Sin(Part(value, 0.28f, 0.48f) * Mathf.PI) * 0.09f;
            transform.localScale = new Vector3(1 + squash, 1 - squash, 1) * Mathf.Lerp(2.3f, 1, press);
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(24, -9, press));
            _group.alpha = Mathf.Min(press * 1.5f, 1 - Part(value, 0.72f, 1));
        }
    }
}
