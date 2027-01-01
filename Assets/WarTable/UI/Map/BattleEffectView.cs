using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class BattleEffectView : MapEffect
    {
        private const float Duration = 0.9f;

        [SerializeField] internal Image _flash;
        [SerializeField] internal Image _ring;
        [SerializeField] internal Image[] _sparks;

        public void Play(Float2 position, Color color)
        {
            _ring.color = color;
            foreach (var spark in _sparks) spark.color = color;
            Play(position, Duration, Ease.Out);
        }

        public override void SetTweenValue(float value)
        {
            var left = 1 - value;
            // only the renderer and the transform change, so no mesh is rebuilt
            _flash.canvasRenderer.SetAlpha(left * left);
            _flash.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.8f, value);
            _ring.canvasRenderer.SetAlpha(left);
            _ring.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 3f, value);
            for (var i = 0; i < _sparks.Length; i++)
            {
                var angle = i * 2 * Mathf.PI / _sparks.Length;
                var spark = _sparks[i].rectTransform;
                spark.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Lerp(40, 135, value);
                spark.localScale = Vector3.one * left;
            }
        }
    }
}
