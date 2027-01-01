using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.Core;

namespace WarTable.UI
{
    public sealed class MarkerView : MonoBehaviour, ITweenValue
    {
        private const float HomeScale = 1.35f;
        private const float ClusterScale = 0.8f;

        [SerializeField] internal UiTheme _theme;
        [SerializeField] internal CanvasGroup _group;
        [SerializeField] internal Image _plate;
        [SerializeField] internal Image _rim;
        [SerializeField] internal Image _icon;
        [SerializeField] internal Image _labelPlate;
        [SerializeField] internal TMP_Text _label;
        [SerializeField, Optional] internal BaseTagView _baseTag;
        [SerializeField] internal Sprite _clusterPlate;
        [SerializeField] internal Sprite _clusterRim;

        private readonly TextBuffer _text = new TextBuffer(8);
        private MapNode _node;
        private int _count;
        private float _scale = 1;
        private Float2 _position;
        private Float2 _offset;
        private float _offsetLeft;
        private float _zoom;

        internal int LastSeen { get; set; }
        internal Float2 Position => _position;
        /// <summary>Bases have their own prefab, because moving the unused parts of a hundred markers costs time.</summary>
        internal bool IsBase => _baseTag != null;

        /// <param name="from">Position of the cluster that has just split, or the marker's own.</param>
        public void Appear(Float2 from)
        {
            UiTween.Alpha(_group, 0, 1, 0.18f);
            _offset = from - _position;
            UiTween.Value(this, 1, 0, 0.25f);
        }

        public void Pop() => UiTween.Scale(transform, _scale * 1.5f, _scale, 0.5f, 0, Ease.Back);

        public void Place(Float2 position, float zoom)
        {
            _position = position;
            _zoom = zoom;
            ((RectTransform)transform).anchoredPosition = (_position + _offset * _offsetLeft).ToVector2() * _zoom;
        }

        public void SetTweenValue(float value)
        {
            _offsetLeft = value;
            Place(_position, _zoom);
        }

        public void Bind(MapNode node, int count, bool isHome)
        {
            if (ReferenceEquals(_node, node) && _count == count) return;
            _node = node;
            _count = count;

            var isCluster = count > 1;
            _plate.sprite = isCluster ? _clusterPlate : _theme.PlateOf(node);
            _rim.sprite = isCluster ? _clusterRim : _theme.RimOf(node);
            _rim.color = _theme.SideColor(node);
            _icon.enabled = !isCluster;
            _icon.sprite = _theme.NodeIcons[(int)node.Kind];
            _icon.color = _theme.NodeColor(node);

            // the number is in the middle of a cluster and under a single node
            _labelPlate.enabled = !isCluster;
            _labelPlate.rectTransform.anchoredPosition = new Vector2(0, isCluster ? 32 : -8);
            _label.SetText(_text.Clear().AppendInt(isCluster ? count : node.Level));

            if (IsBase) _baseTag.Set(node);

            _scale = isHome ? HomeScale : isCluster ? ClusterScale : ScaleOf(node.Kind);
            transform.localScale = Vector3.one * _scale;
        }

        /// <param name="showsName">Names don't fit when the map is zoomed out.</param>
        public void Tick(double now, bool showsName)
        {
            if (!IsBase) return;
            _baseTag.ShowName(showsName);
            _baseTag.Tick(now);
        }

        private static float ScaleOf(NodeKind kind)
        {
            switch (kind)
            {
                case NodeKind.Base:
                case NodeKind.Stronghold: return 1.2f;
                case NodeKind.Camp: return 1f;
                default: return 0.9f;
            }
        }
    }
}
