using System;
using UnityEngine;

namespace WarTable.UI
{
    public static class ScreenShape
    {
        public static event Action Changed;

        public static Vector2Int Size { get; private set; }
        public static Rect SafeArea { get; private set; }
        public static bool IsLandscape => Size.x > Size.y;

        public static void Tick() => Set(new Vector2Int(Screen.width, Screen.height), Screen.safeArea);

        internal static void Set(Vector2Int size, Rect safeArea)
        {
            if (size == Size && safeArea == SafeArea) return;
            Size = size;
            SafeArea = safeArea;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            Size = default;
        }
    }
}
