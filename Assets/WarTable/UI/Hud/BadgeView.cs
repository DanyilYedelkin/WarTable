using TMPro;
using UnityEngine;

namespace WarTable.UI
{
    public sealed class BadgeView : MonoBehaviour
    {
        [SerializeField] internal TMP_Text _count;

        public void Set(int count)
        {
            gameObject.SetActive(count > 0);
            _count.text = count.ToString();
        }
    }
}
