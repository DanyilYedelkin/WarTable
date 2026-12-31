using TMPro;
using UnityEngine;

namespace WarTable.UI
{
    /// <summary>Static label. Text that changes at runtime is left empty in the prefab and set by its view.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] internal string _key;

        private void OnEnable()
        {
            Loc.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => Loc.Changed -= Refresh;

        private void Refresh() => GetComponent<TMP_Text>().text = Loc.Get(_key);
    }
}
