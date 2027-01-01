using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class NetworkLogPanel : MonoBehaviour
    {
        [SerializeField] internal Button _closeButton;
        [SerializeField] internal Toggle _onlyProblems;
        [SerializeField] internal TMP_Text _requests;
        [SerializeField] internal TMP_Text _transmissions;
        [SerializeField] internal TMP_Text _executed;
        [SerializeField] internal TMP_Text _repeated;
        [SerializeField] internal VirtualList _list;

        private readonly TextBuffer _text = new TextBuffer(16);

        public void SetCounters(NetworkLog log)
        {
            _requests.SetText(_text.Clear().AppendInt(log.Requests));
            _transmissions.SetText(_text.Clear().AppendInt(log.Transmissions));
            _executed.SetText(_text.Clear().AppendInt(log.Executed));
            _repeated.SetText(_text.Clear().AppendInt(log.Repeated));
        }
    }
}
