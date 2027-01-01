using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarTable.UI
{
    public interface ITweenValue
    {
        void SetTweenValue(float value);
    }

    public enum Ease
    {
        Out,
        /// <summary>Goes a little too far and returns.</summary>
        Back,
        Linear
    }

    /// <summary>Minimal tweens without allocations. A new tween replaces the running one on the same target and channel.</summary>
    public static class UiTween
    {
        private enum Channel
        {
            Alpha,
            Position,
            Scale,
            Value
        }

        private struct Entry
        {
            public UnityEngine.Object Target;
            public Channel Channel;
            public Ease Ease;
            public Vector2 From;
            public Vector2 To;
            public float Duration;
            public float Elapsed; // negative during the delay
            public Action Done;
        }

        private static readonly List<Entry> Entries = new List<Entry>(64);

        public static bool IsPlaying => Entries.Count > 0;

        /// <summary>Fades stay, everything else jumps to the end.</summary>
        public static bool IsMotionReduced { get; set; }

        public static void Alpha(CanvasGroup target, float from, float to, float duration, float delay = 0, Action done = null) =>
            Add(target, Channel.Alpha, new Vector2(from, 0), new Vector2(to, 0), duration, delay, Ease.Out, done);

        public static void Position(RectTransform target, Vector2 from, Vector2 to, float duration, float delay = 0) =>
            Move(target, Channel.Position, from, to, duration, delay, Ease.Out, null);

        public static void Scale(Transform target, float from, float to, float duration, float delay = 0, Ease ease = Ease.Out) =>
            Move(target, Channel.Scale, new Vector2(from, 0), new Vector2(to, 0), duration, delay, ease, null);

        public static void Value<T>(T target, float from, float to, float duration, float delay = 0, Ease ease = Ease.Out, Action done = null)
            where T : MonoBehaviour, ITweenValue =>
            Move(target, Channel.Value, new Vector2(from, 0), new Vector2(to, 0), duration, delay, ease, done);

        public static void Tick(float deltaTime)
        {
            // backwards: finished entries are removed and Done may add new ones
            for (var i = Entries.Count - 1; i >= 0; i--)
            {
                var entry = Entries[i];
                if (entry.Target == null)
                {
                    Entries.RemoveAt(i);
                    continue;
                }

                entry.Elapsed += deltaTime;
                if (entry.Elapsed < 0)
                {
                    Entries[i] = entry;
                    continue;
                }

                var t = entry.Duration > 0 ? Mathf.Clamp01(entry.Elapsed / entry.Duration) : 1f;
                Apply(entry, Evaluate(entry.Ease, t));
                if (t < 1f)
                {
                    Entries[i] = entry;
                    continue;
                }

                Entries.RemoveAt(i);
                entry.Done?.Invoke();
            }
        }

        /// <summary>Everything inside the object reaches its end on the next tick.</summary>
        public static void Complete(Transform root)
        {
            for (var i = 0; i < Entries.Count; i++)
            {
                var entry = Entries[i];
                if (!(entry.Target is Component component) || component == null || !component.transform.IsChildOf(root)) continue;
                entry.Elapsed = entry.Duration;
                Entries[i] = entry;
            }
        }

        private static void Move(UnityEngine.Object target, Channel channel, Vector2 from, Vector2 to, float duration, float delay,
            Ease ease, Action done)
        {
            if (IsMotionReduced) Add(target, channel, to, to, 0, 0, ease, done);
            else Add(target, channel, from, to, duration, delay, ease, done);
        }

        private static void Add(UnityEngine.Object target, Channel channel, Vector2 from, Vector2 to, float duration, float delay,
            Ease ease, Action done)
        {
            for (var i = Entries.Count - 1; i >= 0; i--)
            {
                if (Entries[i].Channel == channel && ReferenceEquals(Entries[i].Target, target)) Entries.RemoveAt(i);
            }

            var entry = new Entry
            {
                Target = target, Channel = channel, From = from, To = to,
                Duration = duration, Elapsed = -delay, Ease = ease, Done = done
            };
            Apply(entry, 0);
            Entries.Add(entry);
        }

        private static void Apply(in Entry entry, float t)
        {
            var value = Vector2.LerpUnclamped(entry.From, entry.To, t);
            switch (entry.Channel)
            {
                case Channel.Alpha:
                    ((CanvasGroup)entry.Target).alpha = value.x;
                    break;
                case Channel.Position:
                    ((RectTransform)entry.Target).anchoredPosition = value;
                    break;
                case Channel.Scale:
                    ((Transform)entry.Target).localScale = new Vector3(value.x, value.x, 1);
                    break;
                case Channel.Value:
                    ((ITweenValue)entry.Target).SetTweenValue(value.x);
                    break;
            }
        }

        private static float Evaluate(Ease ease, float t)
        {
            const float overshoot = 1.7f;
            var left = 1 - t;
            switch (ease)
            {
                case Ease.Linear: return t;
                case Ease.Back: return 1 + left * left * (overshoot - (overshoot + 1) * left);
                default: return 1 - left * left * left;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Entries.Clear();
            IsMotionReduced = false;
        }
    }
}
