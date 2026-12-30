using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ConNuoc.EditorTools
{
    /// <summary>Small helpers for building the uGUI hierarchy from code.</summary>
    static class UiBuilder
    {
        public static TMP_FontAsset Font;
        public static Sprite Rounded;
        public static Sprite Ring;
        public static Sprite Square;
        public static Sprite Star;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>Full width strip glued to the top (positive offset goes down) or bottom.</summary>
        public static RectTransform Strip(RectTransform rect, bool top, float offset, float height)
        {
            float y = top ? 1f : 0f;
            rect.anchorMin = new Vector2(0f, y);
            rect.anchorMax = new Vector2(1f, y);
            rect.pivot = new Vector2(0.5f, y);
            rect.anchoredPosition = new Vector2(0f, top ? -offset : offset);
            rect.sizeDelta = new Vector2(0f, height);
            return rect;
        }

        /// <summary>Fixed-size box centred on a fraction of its parent's width.</summary>
        public static RectTransform Box(RectTransform rect, float anchorX, float anchorY, Vector2 size, Vector2 offset = default)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(anchorX, anchorY);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = offset;
            return rect;
        }

        public static Image Image(RectTransform rect, Color color, bool rounded = false, bool raycast = true)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            if (rounded)
            {
                image.sprite = Rounded;
                image.type = UnityEngine.UI.Image.Type.Sliced;
            }
            return image;
        }

        public static TextMeshProUGUI Text(RectTransform rect, string text, float size,
            TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = color ?? Color.white;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, float size,
            TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null)
        {
            return Text(Stretch(Rect(name, parent)), text, size, align, color);
        }

        public static Button Button(RectTransform rect, Color color, string label, float fontSize)
        {
            var image = Image(rect, color, rounded: true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Label(rect, "Label", label, fontSize);
            return button;
        }
    }
}
