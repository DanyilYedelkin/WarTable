using System;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    /// <summary>A short animation at a place on the map.</summary>
    public abstract class MapEffect : MonoBehaviour, ITweenValue
    {
        internal Action Finished { get; set; }
        public Float2 Position { get; private set; }

        protected void Play(Float2 position, float duration, Ease ease)
        {
            Position = position;
            UiTween.Value(this, 0, 1, duration, 0, ease, Finished);
        }

        public abstract void SetTweenValue(float value);

        /// <summary>The part of the animation between two moments, from 0 to 1.</summary>
        protected static float Part(float value, float from, float to) => Mathf.Clamp01((value - from) / (to - from));
    }
}
