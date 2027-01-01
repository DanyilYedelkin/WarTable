using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    public sealed class PlaceMenuItem : MonoBehaviour
    {
        [SerializeField] internal Button _button;
        [SerializeField] internal Image _icon;
        [SerializeField] internal TMP_Text _label;

        /// <param name="label">Null hides the item.</param>
        public void Set(string label, bool isEnabled, Sprite icon)
        {
            gameObject.SetActive(label != null);
            if (label == null) return;
            _label.text = label;
            _icon.sprite = icon;
            _button.interactable = isEnabled;
        }
    }
}
