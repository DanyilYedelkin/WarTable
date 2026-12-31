using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace WarTable.UI
{
    /// <summary>Measures messages before there is a row for them.</summary>
    public sealed class ChatRuler : MonoBehaviour
    {
        [SerializeField] internal TMP_Text _text;

        private readonly Dictionary<string, float> _heights = new Dictionary<string, float>();
        private float _width;

        public float HeightOf(string message, float width)
        {
            if (width <= 0) return 0;
            if (!Mathf.Approximately(width, _width))
            {
                _heights.Clear();
                _width = width;
            }
            if (_heights.TryGetValue(message, out var height)) return height;
            height = _text.GetPreferredValues(message, width, 0).y;
            _heights.Add(message, height);
            return height;
        }
    }
}
