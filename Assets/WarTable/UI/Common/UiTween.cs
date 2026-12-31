using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarTable.UI
{
    public interface ITweenValue
    {
        void SetTweenValue(float value);
    }

    /// <summary>
    /// Small tween runner covering what this UI needs. Entries are structs in one list, so starting a tween
    /// allocates nothing. A new tween on the same target and channel replaces the old one.
    /// </summary>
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
            public Vector2 From;
            public Vector2 To;
            public float Duration;
            public float Elapsed; // negative while waiting for the delay
            public Action Done;
        }

        private static readonly List<Entry> Entries = new List<Entry>(64);

        public static void Alpha(CanvasGroup target, float from, float to, float duration, float delay = 0, Action done = null) =>
            Add(target, Channel.Alpha, new Vector2(from, 0), new Vector2(to, 0), duration, delay, done);

        public static void Position(RectTransform target, Vector2 from, Vector2 to, float duration, float delay = 0) =>
            Add(target, Channel.Position, from, to, duration, delay, null);

        public static void Scale(Transform target, float from, float to, float duration, float delay = 0) =>
            Add(target, Channel.Scale, new Vector2(from, 0), new Vector2(to, 0), duration, delay, null);

        public static void Value<T>(T target, float from, float to, float duration, float delay = 0)
            where T : MonoBehaviour, ITweenValue =>
            Add(target, Channel.Value, new Vector2(from, 0), new Vector2(to, 0), duration, delay, null);

        public static void Tick(float deltaTime)
        {
            // Backwards, because a finished entry is removed and its callback may add new ones at the end.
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
                Apply(entry, EaseOut(t));
                if (t < 1f)
                {
                    Entries[i] = entry;
                    continue;
                }

                Entries.RemoveAt(i);
                entry.Done?.Invoke();
            }
        }

        private static void Add(UnityEngine.Object target, Channel channel, Vector2 from, Vector2 to, float duration, float delay, Action done)
        {
            for (var i = Entries.Count - 1; i >= 0; i--)
            {
                if (Entries[i].Channel == channel && ReferenceEquals(Entries[i].Target, target)) Entries.RemoveAt(i);
            }

            var entry = new Entry
            {
                Target = target, Channel = channel, From = from, To = to,
                Duration = duration, Elapsed = -delay, Done = done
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

        private static float EaseOut(float t)
        {
            var inverse = 1 - t;
            return 1 - inverse * inverse * inverse;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Entries.Clear();
    }
}
