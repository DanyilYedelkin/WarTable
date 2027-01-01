using UnityEngine;
using UnityEngine.EventSystems;

namespace WarTable.UI
{
    public sealed class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private const float PressedScale = 0.95f;

        public void OnPointerDown(PointerEventData eventData) =>
            UiTween.Scale(transform, transform.localScale.x, PressedScale, 0.06f);

        public void OnPointerUp(PointerEventData eventData) =>
            UiTween.Scale(transform, transform.localScale.x, 1f, 0.28f, 0, Ease.Back);
    }
}
