using TMPro;
using UnityEngine;

namespace WarTable.UI
{
    public sealed class BadgeView : MonoBehaviour
    {
        [SerializeField] internal TMP_Text _count;

        private int _shown;

        public void Set(int count)
        {
            gameObject.SetActive(count > 0);
            if (count > _shown) UiTween.Scale(transform, 1.4f, 1, 0.35f, 0, Ease.Back);
            _shown = count;
            _count.text = count.ToString();
        }
    }
}
