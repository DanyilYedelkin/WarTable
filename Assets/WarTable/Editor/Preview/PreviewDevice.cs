using UnityEngine;

namespace WarTable.EditorTools
{
    public readonly struct PreviewDevice
    {
        public static readonly PreviewDevice[] All =
        {
            new PreviewDevice("Phone, portrait", 1080, 2340),
            new PreviewDevice("Phone, landscape", 2340, 1080),
            new PreviewDevice("Notched phone, portrait", 1179, 2556, bottom: 102, top: 177),
            new PreviewDevice("Notched phone, landscape", 2556, 1179, left: 177, right: 177, bottom: 63),
            new PreviewDevice("Small phone, portrait", 720, 1280),
            new PreviewDevice("Small phone, landscape", 1280, 720),
            new PreviewDevice("Tablet, portrait", 1536, 2048),
            new PreviewDevice("Tablet, landscape", 2048, 1536)
        };

        public readonly string Name;
        public readonly Vector2Int Size;
        public readonly Rect SafeArea;

        private PreviewDevice(string name, int width, int height, int left = 0, int right = 0, int bottom = 0, int top = 0)
        {
            Name = name;
            Size = new Vector2Int(width, height);
            SafeArea = Rect.MinMaxRect(left, bottom, width - right, height - top);
        }

        /// <summary>The same as CanvasScaler gives: the short side is always 1080.</summary>
        public float CanvasScale => UiKit.ShortSide / Mathf.Min(Size.x, Size.y);
    }
}
