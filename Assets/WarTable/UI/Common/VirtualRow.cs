using UnityEngine;

namespace WarTable.UI
{
    public abstract class VirtualRow : MonoBehaviour
    {
        /// <summary>-1 if not bound.</summary>
        internal int Index { get; set; } = -1;
    }
}
