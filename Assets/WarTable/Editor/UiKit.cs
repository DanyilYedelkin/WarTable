using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WarTable.UI;

namespace WarTable.EditorTools
{
    internal sealed class UiKit
    {
        public const float ShortSide = 1080f;

        private readonly ArtBuilder _art;

        public UiKit(ArtBuilder art, UiTheme theme)
        {
            _art = art;
            Theme = theme;
        }

        public UiTheme Theme { get; }

        public Sprite Sprite(string name) => _art.Icon(name);

        public static RectTransform Node(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = LayerMask.NameToLayer("UI");
            if (parent != null) rect.SetParent(parent, false);
            return rect;
        }

        public Image Image(Transform parent, string name, string sprite, Color color)
        {
            var image = Node(parent, name).gameObject.AddComponent<Image>();
            image.sprite = _art.Icon(sprite);
            image.type = image.sprite != null && image.sprite.border.x > 0 ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public RectTransform Panel(Transform parent, string name)
        {
            var panel = Node(parent, name).Fill();
            Blocker(panel);
            Image(panel, "Shadow", "shadow", new Color(0, 0, 0, 0.55f)).rectTransform.Fill(-30, -42, -30, -18);
            Image(panel, "Fill", "window", Theme.Panel).rectTransform.Fill();
            Image(panel, "Outline", "panelline", Theme.Outline).rectTransform.Fill();
            return panel;
        }

        public static RaycastArea Blocker(Transform parent)
        {
            var node = Node(parent, "Touch").Fill();
            node.gameObject.AddComponent<CanvasRenderer>();
            return node.gameObject.AddComponent<RaycastArea>();
        }

        public TMP_Text Text(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment, bool bold = false)
        {
            var text = Node(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = string.Empty;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>For titles with a name of a player: a smaller text is better than one without its end.</summary>
        public TMP_Text Title(Transform parent, float size, TextAlignmentOptions alignment)
        {
            var text = Text(parent, "Title", size, Theme.Text, alignment, true);
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.65f;
            text.fontSizeMax = size;
            return text;
        }

        public TMP_Text Label(Transform parent, string key, float size, Color color, TextAlignmentOptions alignment, bool bold = false)
        {
            var text = Text(parent, "Label", size, color, alignment, bold);
            text.gameObject.AddComponent<LocalizedText>()._key = key;
            return text;
        }

        public Button IconButton(Transform parent, string name, string icon, float iconSize = 60)
        {
            var button = Button(parent, name, Theme.Button);
            Image(button.transform, "Icon", icon, Theme.Text).rectTransform.Center(iconSize, iconSize);
            return button;
        }

        public Button TextButton(Transform parent, string name, string key, bool primary = false)
        {
            var button = Button(parent, name, primary ? Theme.Accent : Theme.Button);
            var color = primary ? Theme.TextOnAccent : Theme.Text;
            Label(button.transform, key, primary ? 42 : 34, color, TextAlignmentOptions.Center, true).rectTransform.Fill(16, 0, 16, 0);
            return button;
        }

        public Button Button(Transform parent, string name, Color color)
        {
            var background = Image(parent, name, "button", color);
            background.raycastTarget = true;
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.colors = Tint(button.colors);
            background.gameObject.AddComponent<PressFeedback>();
            return button;
        }

        public BarView Bar(Transform parent, string name, Color track, Color fill, bool fromRight = false)
        {
            var background = Image(parent, name, "bar", track);
            background.enabled = track.a > 0;
            var area = Node(background.transform, "Area").Fill();
            var foreground = Image(area, "Fill", "bar", fill);
            foreground.rectTransform.Fill();
            var bar = background.gameObject.AddComponent<BarView>();
            bar._fill = foreground.rectTransform;
            bar._fillGraphic = foreground;
            bar._fromRight = fromRight;
            return bar;
        }

        public Slider Slider(Transform parent, string name, float min, float max)
        {
            const float handle = 60;
            var root = Node(parent, name);
            Blocker(root);

            Image(root, "Track", "bar", Theme.Track).rectTransform.StretchMiddle(0, 0, 16);
            var fillArea = Node(root, "FillArea").StretchMiddle(0, 0, 16);
            var fill = Image(fillArea, "Fill", "bar", Theme.Accent);
            fill.rectTransform.Fill();
            var handleArea = Node(root, "HandleArea").StretchMiddle(handle / 2, handle / 2, handle);
            var knob = Image(handleArea, "Handle", "hex", Theme.Text);
            knob.rectTransform.sizeDelta = new Vector2(handle, 0);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            slider.colors = Tint(slider.colors);
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = true;
            slider.value = min;
            return slider;
        }

        public Toggle Toggle(Transform parent, string name)
        {
            const float width = 108, height = 56, knobSize = 52;
            var root = Node(parent, name);
            Blocker(root);
            Image(root, "Track", "panel", Theme.Track).rectTransform.Center(width, height);
            var on = Image(root, "On", "panel", Theme.Player);
            on.rectTransform.Center(width, height);
            Image(root, "Outline", "panelline", Theme.Outline).rectTransform.Center(width, height);
            var knob = Image(root, "Knob", "hex", Theme.Text);
            knob.rectTransform.Center(knobSize, knobSize);

            var toggle = root.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = knob;
            toggle.colors = Tint(toggle.colors);
            toggle.graphic = on;
            toggle.isOn = false;
            var view = root.gameObject.AddComponent<SwitchView>();
            view._toggle = toggle;
            view._knob = knob.rectTransform;
            view._travel = (width - knobSize) / 2;
            return toggle;
        }

        public VirtualList List(Transform parent, string name, VirtualRow rowPrefab, float rowHeight)
        {
            var root = Node(parent, name);
            Blocker(root);
            var viewport = Node(root, "Viewport").Fill();
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Node(viewport, "Content").Top(0, 0, 0, 0);

            var scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.scrollSensitivity = 30;

            var list = root.gameObject.AddComponent<VirtualList>();
            list._scroll = scroll;
            list._rowPrefab = rowPrefab;
            list._rowHeight = rowHeight;
            return list;
        }

        public TextField InputField(Transform parent, string name, string placeholderKey, int maxLength)
        {
            var background = Image(parent, name, "panel", Theme.Track);
            background.raycastTarget = true;
            var viewport = Node(background.transform, "TextArea").Fill(28, 10, 28, 10);
            viewport.gameObject.AddComponent<RectMask2D>();
            var placeholder = Label(viewport, placeholderKey, 34, Theme.TextMuted, TextAlignmentOptions.Left);
            placeholder.rectTransform.Fill();
            var text = Text(viewport, "Text", 34, Theme.Text, TextAlignmentOptions.Left);
            text.rectTransform.Fill();
            text.overflowMode = TextOverflowModes.Overflow;

            var input = background.gameObject.AddComponent<TextField>();
            input.targetGraphic = background;
            input.colors = Tint(input.colors);
            input.textViewport = viewport;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.pointSize = text.fontSize;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = maxLength;
            input.richText = false;
            input.customCaretColor = true;
            input.caretColor = Theme.Accent;
            input.caretWidth = 3;
            input.selectionColor = new Color(Theme.Player.r, Theme.Player.g, Theme.Player.b, 0.45f);
            text.text = string.Empty; // TMP leaves a zero-width space here
            return input;
        }

        public StatCell StatCell(Transform parent, string name)
        {
            var background = Image(parent, name, "panel", Theme.PanelRaised);
            var cell = background.gameObject.AddComponent<StatCell>();
            cell._group = background.gameObject.AddComponent<CanvasGroup>();
            cell._icon = Image(background.transform, "Icon", "disc", Theme.TextMuted);
            cell._icon.rectTransform.Left(18, 48, 48);
            cell._value = Text(background.transform, "Value", 34, Theme.Text, TextAlignmentOptions.Left, true);
            cell._value.rectTransform.Fill(78, 0, 8, 0);
            return cell;
        }

        public StatCell[] StatRow(Transform parent, string name, float top, float inset, int count)
        {
            var row = Node(parent, name).Top(inset, inset, top, 84);
            var cells = new StatCell[count];
            for (var i = 0; i < count; i++)
            {
                cells[i] = StatCell(row, "Cell" + i);
                cells[i].Rect().Column(i, count, 12);
            }
            return cells;
        }

        private static ColorBlock Tint(ColorBlock colors)
        {
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1);
            colors.selectedColor = new Color(1.12f, 1.12f, 1.12f, 1);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1);
            colors.disabledColor = new Color(0.62f, 0.62f, 0.66f, 0.55f);
            colors.fadeDuration = 0.08f;
            return colors;
        }
    }

    /// <summary>Offsets are positive inwards.</summary>
    internal static class RectExtensions
    {
        public static RectTransform Rect(this Component component) => (RectTransform)component.transform;

        public static RectTransform Fill(this RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        public static RectTransform Top(this RectTransform rect, float left, float right, float top, float height)
        {
            rect.pivot = new Vector2(0.5f, 1);
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        public static RectTransform Bottom(this RectTransform rect, float left, float right, float bottom, float height)
        {
            rect.pivot = new Vector2(0.5f, 0);
            rect.anchorMin = new Vector2(0, 0);
            rect.anchorMax = new Vector2(1, 0);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, bottom + height);
            return rect;
        }

        public static RectTransform StretchMiddle(this RectTransform rect, float left, float right, float height)
        {
            rect.anchorMin = new Vector2(0, 0.5f);
            rect.anchorMax = new Vector2(1, 0.5f);
            rect.offsetMin = new Vector2(left, -height / 2);
            rect.offsetMax = new Vector2(-right, height / 2);
            return rect;
        }

        /// <summary>Fixed size, pivot equals the anchor.</summary>
        public static RectTransform At(this RectTransform rect, float anchorX, float anchorY, float x, float y, float width, float height)
        {
            var anchor = new Vector2(anchorX, anchorY);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        public static RectTransform Center(this RectTransform rect, float width, float height) => rect.At(0.5f, 0.5f, 0, 0, width, height);
        public static RectTransform Left(this RectTransform rect, float x, float width, float height) => rect.At(0, 0.5f, x, 0, width, height);

        public static RectTransform Column(this RectTransform rect, int index, int count, float gap)
        {
            rect.anchorMin = new Vector2(index / (float)count, 0);
            rect.anchorMax = new Vector2((index + 1) / (float)count, 1);
            // split the gaps so that all columns have the same width
            rect.offsetMin = new Vector2(gap * index / count, 0);
            rect.offsetMax = new Vector2(-gap * (count - 1 - index) / count, 0);
            return rect;
        }
    }
}
