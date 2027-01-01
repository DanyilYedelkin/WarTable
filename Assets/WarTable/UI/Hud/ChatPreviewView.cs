using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    /// <summary>The latest message of the chat. A tap opens the whole chat.</summary>
    public sealed class ChatPreviewView : MonoBehaviour
    {
        [SerializeField] internal Button _button;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal TMP_Text _author;
        [SerializeField] internal TMP_Text _message;

        public void Set(string author, Color color, string message)
        {
            _author.text = author;
            _author.color = color;
            _message.text = message;
            UiTween.Alpha(_group, 0.2f, 1, 0.3f);
        }
    }
}
