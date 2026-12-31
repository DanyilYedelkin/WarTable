using UnityEngine;

namespace WarTable.UI
{
    /// <summary>Switches in Net Lab that survive a restart of the scene.</summary>
    public static class DemoSettings
    {
        public static bool HasLargeMap { get; set; }
        public static bool ShowsPerformance { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            HasLargeMap = false;
            ShowsPerformance = false;
        }
    }
}
