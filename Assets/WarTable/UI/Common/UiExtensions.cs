using TMPro;
using UnityEngine;
using WarTable.Core;

namespace WarTable.UI
{
    internal static class UiExtensions
    {
        public static void SetText(this TMP_Text label, TextBuffer text) => label.SetCharArray(text.Chars, 0, text.Length);

        public static void Release(Object created)
        {
            if (Application.isPlaying) Object.Destroy(created);
            else Object.DestroyImmediate(created); // in the UI Preview window
        }

        public static Vector2 ToVector2(this Float2 v) => new Vector2(v.X, v.Y);
        public static Float2 ToFloat2(this Vector2 v) => new Float2(v.x, v.y);
    }
}
