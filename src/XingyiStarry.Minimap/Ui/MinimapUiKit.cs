using ANNW;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace XingyiStarry.Minimap.Ui;

internal static class MinimapUiKit
{
    private static TMP_FontAsset? font;
    private static Sprite? panelSprite;
    private static Color panelColor = new Color(0.18f, 0.1f, 0.055f, 0.98f);

    internal static bool Ensure()
    {
        if (font != null) return true;
        var floater = UI_Floater.self;
        if (floater == null) return false;
        if (floater.pop_general != null)
        {
            font = floater.pop_general.txt_title?.font;
            var panel = floater.pop_general.panel;
            var image = panel != null ? panel.GetComponent<Image>() ?? panel.GetComponentInChildren<Image>(true) : null;
            if (image != null)
            {
                panelSprite = image.sprite;
                panelColor = image.color;
            }
        }
        if (font == null) font = floater.GetComponentInChildren<TextMeshProUGUI>(true)?.font;
        return font != null;
    }

    internal static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    internal static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    internal static Image Panel(RectTransform rect, Color? color = null)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = panelSprite;
        image.type = panelSprite != null && panelSprite.border.sqrMagnitude > 0.01f ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color ?? panelColor;
        return image;
    }

    internal static TextMeshProUGUI Text(Transform parent, string name, string value, float size, TextAlignmentOptions alignment, bool localize = true)
    {
        var rect = Rect(name, parent);
        Stretch(rect);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        if (localize) MinimapLocalizedText.Set(text, value); else text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = new Color(0.96f, 0.84f, 0.62f, 1f);
        text.raycastTarget = false;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }
}
