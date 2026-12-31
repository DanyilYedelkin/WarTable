using TMPro;
using UnityEngine.EventSystems;

namespace WarTable.UI
{
    /// <summary>
    /// TMP_InputField starts typing on Cancel and submits on the first press even when it is not focused.
    /// With a gamepad both are wrong.
    /// </summary>
    public sealed class TextField : TMP_InputField
    {
        public override void OnCancel(BaseEventData eventData)
        {
            if (isFocused) base.OnCancel(eventData);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (isFocused) base.OnSubmit(eventData);
            else ActivateInputField();
        }
    }
}
