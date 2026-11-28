using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ZS
{
    /// <summary>Helpers to build colorful UI from code: gradient text with outline + shadow, rounded panels, buttons, bars.</summary>
    public static class UIKit
    {
        // Palette
        public static readonly Color Yellow = new Color(1f, 0.84f, 0.2f), Orange = new Color(1f, 0.5f, 0.15f),
            Pink = new Color(1f, 0.3f, 0.55f), Cyan = new Color(0.25f, 0.9f, 1f), Green = new Color(0.35f, 1f, 0.5f),
            Purple = new Color(0.7f, 0.45f, 1f), Red = new Color(1f, 0.25f, 0.25f), Ink = new Color(0.05f, 0.04f, 0.1f);

        public static Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return c;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color top, Color bottom,
                                           TextAlignmentOptions align = TextAlignmentOptions.Center, float outline = 0.18f, bool shadow = true, float spacing = 2f)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text; t.fontSize = size; t.fontStyle = FontStyles.Bold;
            t.alignment = align; t.textWrappingMode = TextWrappingModes.NoWrap; t.raycastTarget = false;
            t.characterSpacing = spacing;
            Gradient(t, top, bottom);
            if (outline > 0f) { t.outlineWidth = outline; t.outlineColor = Ink; }
            if (shadow)
            {
                var m = t.fontMaterial;
                m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
                m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, 0.65f));
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.7f);
                m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.7f);
                m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
            }
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = new Vector2(1200, size * 1.4f);
            return t;
        }

        public static void Gradient(TextMeshProUGUI t, Color top, Color bottom)
        {
            t.color = Color.white;
            t.enableVertexGradient = true;
            t.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        public static Image Image(Transform parent, Sprite s, Color c, bool sliced = false)
        {
            var go = new GameObject("Image", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = s; img.color = c; img.raycastTarget = false;
            if (sliced && s != null) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static Image Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c)
        {
            var rt = Rect(parent, "Panel", anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UISkin.I != null ? UISkin.I.panel : null; img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = c; img.raycastTarget = false;
            return img;
        }

        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, UnityAction onClick, float fontSize = 40f)
        {
            var rt = Rect(parent, "Button " + label, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = UISkin.I != null ? UISkin.I.panel : null; img.type = UnityEngine.UI.Image.Type.Sliced;
            img.color = new Color(color.r * 0.35f, color.g * 0.35f, color.b * 0.35f, 0.92f);
            var border = Image(rt, UISkin.I != null ? UISkin.I.panelBorder : null, color, true);
            Fill(border.rectTransform);
            var b = rt.gameObject.AddComponent<Button>();
            var cb = b.colors; cb.highlightedColor = new Color(1.25f, 1.25f, 1.25f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f); cb.selectedColor = Color.white; b.colors = cb;
            b.onClick.AddListener(onClick);
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var t = Text(rt, label, fontSize, Color.white, Color.Lerp(color, Color.white, 0.35f), TextAlignmentOptions.Center, 0.15f, true, 4f);
            Fill(t.rectTransform);
            return b;
        }

        /// <summary>Horizontal bar; returns the fill image (set fillAmount 0..1).</summary>
        public static Image Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color fill, Vector2? pivot = null)
        {
            var rt = Rect(parent, "Bar", anchor, pos, size, pivot);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = UISkin.I != null ? UISkin.I.panel : null; bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = new Color(0, 0, 0, 0.55f); bg.raycastTarget = false;
            var f = Image(rt, UISkin.I != null ? UISkin.I.panel : null, fill, false);
            f.type = UnityEngine.UI.Image.Type.Filled; f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            var frt = f.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(3, 3); frt.offsetMax = new Vector2(-3, -3);
            return f;
        }

        /// <summary>0..1 slider with a colored fill and round handle.</summary>
        public static Slider Slider(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, float value, UnityAction<float> onChange, float max = 1f)
        {
            var rt = Rect(parent, "Slider", anchor, pos, size);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = UISkin.I != null ? UISkin.I.panel : null; bg.type = UnityEngine.UI.Image.Type.Sliced;
            bg.color = new Color(0, 0, 0, 0.6f);
            var border = Image(rt, UISkin.I != null ? UISkin.I.panelBorder : null, new Color(color.r, color.g, color.b, 0.6f), true); Fill(border.rectTransform);

            var fillArea = Stretch(rt, "Fill Area"); fillArea.offsetMin = new Vector2(6, 6); fillArea.offsetMax = new Vector2(-6, -6);
            var fill = Image(fillArea, UISkin.I != null ? UISkin.I.panel : null, color, true);
            var frt = fill.rectTransform; frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0, 1); frt.offsetMin = frt.offsetMax = Vector2.zero;

            var handleArea = Stretch(rt, "Handle Area"); handleArea.offsetMin = new Vector2(size.y * 0.5f, 0); handleArea.offsetMax = new Vector2(-size.y * 0.5f, 0);
            var handle = Image(handleArea, UISkin.I != null ? UISkin.I.circle : null, Color.white);
            var hrt = handle.rectTransform; hrt.anchorMin = new Vector2(0, 0); hrt.anchorMax = new Vector2(0, 1);
            hrt.sizeDelta = new Vector2(size.y * 1.5f, size.y * 0.5f); hrt.anchoredPosition = Vector2.zero;
            var ring = Image(handle.rectTransform, UISkin.I != null ? UISkin.I.ring : null, color); Fill(ring.rectTransform);

            var sl = rt.gameObject.AddComponent<Slider>();
            sl.fillRect = frt; sl.handleRect = hrt; sl.targetGraphic = handle;
            sl.direction = UnityEngine.UI.Slider.Direction.LeftToRight; sl.minValue = 0; sl.maxValue = max;
            var nav = sl.navigation; nav.mode = Navigation.Mode.None; sl.navigation = nav;
            sl.SetValueWithoutNotify(value);
            sl.onValueChanged.AddListener(onChange);
            return sl;
        }

        public static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
