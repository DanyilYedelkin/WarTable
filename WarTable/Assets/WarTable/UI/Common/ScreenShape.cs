using System;
using UnityEngine;

namespace WarTable.UI
{
    /// <summary>Single watcher for resolution, rotation, folding and safe area. Everyone else listens.</summary>
    public static class ScreenShape
    {
        private static Vector2Int _size;
        private static Rect _safeArea;

        public static event Action Changed;

        public static bool IsLandscape => Screen.width > Screen.height;

        public static void Tick()
        {
            var size = new Vector2Int(Screen.width, Screen.height);
            var safeArea = Screen.safeArea;
            if (size == _size && safeArea == _safeArea) return;
            _size = size;
            _safeArea = safeArea;
            Changed?.Invoke();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Changed = null;
            _size = default;
        }
    }
}
