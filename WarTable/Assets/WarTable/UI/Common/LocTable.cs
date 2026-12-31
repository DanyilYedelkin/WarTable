using System;
using UnityEngine;

namespace WarTable.UI
{
    [CreateAssetMenu(menuName = "War Table/Loc Table")]
    public sealed class LocTable : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string Key;
            [TextArea] public string Text;
        }

        public Entry[] Entries = Array.Empty<Entry>();
    }
}
