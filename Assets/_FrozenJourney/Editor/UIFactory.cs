using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FrozenJourney.EditorTools
{
    /// <summary>uGUI + TextMeshPro building blocks styled with the design package tokens (FJ_DesignTokens.json).</summary>
    public static class UIFactory
    {
        public static readonly Color Midnight = Hex("#14283F");
        public static readonly Color Glacier = Hex("#73BBD9");
        public static readonly Color Frost = Hex("#9BE7F4");
        public static readonly Color Snow = Hex("#F1F7FA");
        public static readonly Color Mist = Hex("#A9BBCB");
        public static readonly Color Slate = Hex("#30465C");
        public static readonly Color Gold = Hex("#F3C781");
        public static readonly Color Ember = Hex("#E2603F");
        public static readonly Color Ink = Hex("#0F2236");
        public static readonly Color PanelFill = new Color(Midnight.r, Midnight.g, Midnight.b, 0.66f);

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static Color A(Color c, float a) { c.a = a; return c; }

        static TMP_FontAsset _regular, _bold;
        public static TMP_FontAsset Regular => _regular ??= AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FJPaths.FontResources + "/FJ_Plex_Regular SDF.asset");
        public static TMP_FontAsset Bold => _bold ??= AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FJPaths.FontResources + "/FJ_Plex_Bold SDF.asset");
        public static void ResetCache() { _regular = null; _bold = null; }

        public static Sprite S(string file) => AssetDatabase.LoadAssetAtPath<Sprite>(FJPaths.UISprites + "/" + file + ".png");
        public static Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(FJPaths.Icons + "/UI_Icon_" + name + ".png");

        // ------------------------------------------------------------------ structure
        public static Canvas Canvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = order;
            var cs = go.GetComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;
            return c;
        }

        public static EventSystem EventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            return go.GetComponent<EventSystem>();
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name, float inset = 0)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static RectTransform At(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
            => Rect(parent, name, anchor, anchor, pivot ?? new Vector2(0.5f, 0.5f), pos, size);

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 pos, Vector2 size, bool sliced = false, Vector2? pivot = null)
        {
            var rt = At(parent, name, anchor, pos, size, pivot);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
            img.preserveAspect = !sliced && sprite != null;
            return img;
        }

        public static Image FullImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = Stretch(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            return img;
        }

        public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, float alpha = 0.66f, Vector2? pivot = null)
        {
            var img = Img(parent, name, S("UI_Round8"), A(Midnight, Mathf.Clamp01(alpha * 0.92f)), anchor, pos, size, true, pivot);
            var outline = Img(img.transform, "Outline", S("UI_Round8_Outline"), A(Frost, 0.28f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            var ort = outline.rectTransform; ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = Vector2.zero; ort.offsetMax = Vector2.zero;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string keyOrText, float size, Color color, TextAlignmentOptions align,
            Vector2 anchor, Vector2 pos, Vector2 box, bool bold = false, bool localized = true, bool upperEnglish = false, Vector2? pivot = null, bool wrap = true)
        {
            var rt = At(parent, name, anchor, pos, box, pivot);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = bold ? Bold : Regular;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.text = localized ? LocalizationManager.Get(keyOrText) : keyOrText;
            if (localized)
            {
                var lt = rt.gameObject.AddComponent<LocalizedText>();
                lt.key = keyOrText;
                lt.upperEnglish = upperEnglish;
            }
            return t;
        }

        public static TextMeshProUGUI StretchText(Transform parent, string name, string key, float size, Color color, TextAlignmentOptions align, bool bold = false, bool localized = true, float inset = 0)
        {
            var t = Text(parent, name, key, size, color, align, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, bold, localized);
            var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(inset, 0); rt.offsetMax = new Vector2(-inset, 0);
            return t;
        }

        public static Button Button(Transform parent, string name, string key, bool primary, Vector2 anchor, Vector2 pos, Vector2 size, Sprite icon = null, float fontSize = 30)
        {
            var img = Img(parent, name, S(primary ? "UI_Button_Primary" : "UI_Button_Secondary"), primary ? Frost : A(Snow, 0.9f), anchor, pos, size, true);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.45f);
            b.colors = colors;
            var ring = Img(img.transform, "FocusRing", S("UI_Round8_Outline"), Gold, new Vector2(0.5f, 0.5f), Vector2.zero, size + new Vector2(10, 10), true);
            var fx = img.gameObject.AddComponent<UIButtonFX>();
            fx.focusRing = ring;
            ring.enabled = false;
            float iconPad = 0;
            if (icon != null)
            {
                var ic = Img(img.transform, "Icon", icon, primary ? Midnight : Snow, new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(34, 34));
                var m = ic.gameObject.AddComponent<RTLMirror>(); m.reverseLayout = false; m.flipFillOrigin = false;
                iconPad = 44;
            }
            var label = Text(img.transform, "Label", key, fontSize, primary ? Midnight : Snow, icon != null ? TextAlignmentOptions.Left : TextAlignmentOptions.Center,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, primary, true);
            var lrt = label.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(20 + iconPad, 0); lrt.offsetMax = new Vector2(-20, 0);
            if (icon != null) { var m = label.gameObject.AddComponent<RTLMirror>(); m.reverseLayout = false; m.flipFillOrigin = false; }
            return b;
        }

        /// <summary>Two-option segmented control (e.g. English | العربية). Returns both buttons and their selected markers.</summary>
        public static (Button a, Button b, Image selA, Image selB) Segmented(Transform parent, string name, string keyA, string keyB, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var root = Img(parent, name, S("UI_Pill"), A(Ink, 0.75f), anchor, pos, size, true);
            var hl = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(4, 4, 4, 4); hl.spacing = 4; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true; hl.childControlWidth = true; hl.childControlHeight = true;
            var rm = root.gameObject.AddComponent<RTLMirror>(); rm.mirrorAnchors = false;
            (Button, Image) Opt(string n, string key)
            {
                var rt = new GameObject(n, typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(root.transform, false);
                var bg = rt.gameObject.AddComponent<Image>(); bg.sprite = S("UI_Pill"); bg.type = Image.Type.Sliced; bg.color = new Color(1, 1, 1, 0.001f);
                var btn = rt.gameObject.AddComponent<Button>();
                var sel = Img(rt, "Selected", S("UI_Pill"), Frost, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
                var srt = sel.rectTransform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.sizeDelta = Vector2.zero;
                var ring = Img(rt, "FocusRing", S("UI_Round8_Outline"), Gold, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
                var rrt = ring.rectTransform; rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.sizeDelta = new Vector2(6, 6);
                var fx = rt.gameObject.AddComponent<UIButtonFX>(); fx.focusRing = ring; fx.hoverScale = 1.02f; ring.enabled = false;
                var t = StretchText(rt, "Label", key, 24, Snow, TextAlignmentOptions.Center, true);
                return (btn, sel);
            }
            var (ba, sa) = Opt("OptionA", keyA);
            var (bb, sb) = Opt("OptionB", keyB);
            return (ba, bb, sa, sb);
        }

        public static Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = At(parent, name, anchor, pos, size);
            var bg = Img(rt, "Track", S("UI_Pill"), A(Ink, 0.85f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 12), true);
            bg.rectTransform.anchorMin = new Vector2(0, 0.5f); bg.rectTransform.anchorMax = new Vector2(1, 0.5f); bg.rectTransform.sizeDelta = new Vector2(0, 12);
            var fillArea = Rect(rt, "Fill Area", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-16, 12));
            var fill = Img(fillArea, "Fill", S("UI_Pill"), Frost, new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 12), true);
            fill.rectTransform.anchorMin = new Vector2(0, 0); fill.rectTransform.anchorMax = new Vector2(0, 1); fill.rectTransform.sizeDelta = new Vector2(16, 0);
            var handleArea = Rect(rt, "Handle Slide Area", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, 0));
            var handle = Img(handleArea, "Handle", S("UI_Circle"), Snow, new Vector2(0, 0.5f), Vector2.zero, new Vector2(28, 28));
            handle.rectTransform.anchorMin = new Vector2(0, 0); handle.rectTransform.anchorMax = new Vector2(0, 1); handle.rectTransform.sizeDelta = new Vector2(28, 0);
            handle.raycastTarget = true;
            var ring = Img(handle.transform, "FocusRing", S("UI_Ring"), Gold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0; s.maxValue = 1; s.value = 0.8f;
            var fx = rt.gameObject.AddComponent<UIButtonFX>(); fx.focusRing = ring; fx.hoverScale = 1f; fx.silent = true; ring.enabled = false;
            var bgHit = rt.gameObject.AddComponent<Image>(); bgHit.color = new Color(1, 1, 1, 0.001f);
            return s;
        }

        public static Toggle Toggle(Transform parent, string name, Vector2 anchor, Vector2 pos)
        {
            var root = Img(parent, name, S("UI_Pill"), A(Ink, 0.85f), anchor, pos, new Vector2(84, 40), true);
            root.raycastTarget = true;
            var on = Img(root.transform, "OnFill", S("UI_Pill"), Frost, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
            on.rectTransform.anchorMin = Vector2.zero; on.rectTransform.anchorMax = Vector2.one; on.rectTransform.sizeDelta = Vector2.zero;
            var knobOn = Img(on.transform, "Knob", S("UI_Circle"), Midnight, new Vector2(1, 0.5f), new Vector2(-20, 0), new Vector2(30, 30));
            var knobOff = Img(root.transform, "KnobOff", S("UI_Circle"), Mist, new Vector2(0, 0.5f), new Vector2(20, 0), new Vector2(30, 30));
            var ring = Img(root.transform, "FocusRing", S("UI_Round8_Outline"), Gold, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(94, 50), true);
            var t = root.gameObject.AddComponent<Toggle>();
            t.targetGraphic = root;
            t.graphic = on;
            t.isOn = true;
            var fx = root.gameObject.AddComponent<UIButtonFX>(); fx.focusRing = ring; fx.hoverScale = 1.04f; ring.enabled = false;
            return t;
        }

        public static TMP_Dropdown Dropdown(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var res = new TMP_DefaultControls.Resources
            {
                standard = S("UI_Round8"),
                background = S("UI_Round8"),
                inputField = S("UI_Round8"),
                knob = S("UI_Circle"),
                checkmark = S("UI_Circle"),
                dropdown = S("UI_Round8"),
                mask = S("UI_Round8")
            };
            var go = TMP_DefaultControls.CreateDropdown(res);
            go.name = name;
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var dd = go.GetComponent<TMP_Dropdown>();
            go.GetComponent<Image>().color = A(Ink, 0.9f);
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(true)) { t.font = Regular; t.color = Snow; t.fontSize = 24; }
            var template = go.transform.Find("Template");
            if (template != null)
            {
                template.GetComponent<Image>().color = A(Midnight, 0.98f);
                ((RectTransform)template).sizeDelta = new Vector2(0, 300);
                var item = template.GetComponentInChildren<Toggle>(true);
                if (item != null)
                {
                    var bg = item.transform.Find("Item Background")?.GetComponent<Image>();
                    if (bg != null) bg.color = A(Slate, 0.9f);
                    var check = item.transform.Find("Item Checkmark")?.GetComponent<Image>();
                    if (check != null) check.color = Frost;
                    ((RectTransform)item.transform).sizeDelta = new Vector2(0, 40);
                }
            }
            var arrow = go.transform.Find("Arrow")?.GetComponent<Image>();
            if (arrow != null) { arrow.sprite = S("UI_Circle"); arrow.color = Frost; ((RectTransform)arrow.transform).sizeDelta = new Vector2(14, 14); }
            var ring = Img(go.transform, "FocusRing", S("UI_Round8_Outline"), Gold, new Vector2(0.5f, 0.5f), Vector2.zero, size + new Vector2(10, 10), true);
            var fx = go.AddComponent<UIButtonFX>(); fx.focusRing = ring; fx.hoverScale = 1.02f; ring.enabled = false;
            return dd;
        }

        /// <summary>Bar with frame + filled image. Returns the fill (Image.Type.Filled, Horizontal).</summary>
        public static Image Bar(Transform parent, string name, string frame, string fillSprite, Color fillColor, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var f = Img(parent, name, S(frame), Color.white, anchor, pos, size, true, pivot);
            var fill = Img(f.transform, "Fill", S(fillSprite), fillColor, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var rt = fill.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3, 3); rt.offsetMax = new Vector2(-3, -3);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.preserveAspect = false;
            var m = fill.gameObject.AddComponent<RTLMirror>(); m.mirrorAnchors = false; m.reverseLayout = false; m.flipFillOrigin = true;
            return fill;
        }

        public static ConfirmDialog Confirm(Transform parent)
        {
            var root = Stretch(parent, "ConfirmDialog");
            var dim = root.gameObject.AddComponent<Image>(); dim.color = new Color(0.02f, 0.05f, 0.09f, 0.7f); dim.raycastTarget = true;
            var panel = Panel(root, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 330), 0.92f);
            var d = root.gameObject.AddComponent<ConfirmDialog>();
            var title = Text(panel.transform, "Title", "CONFIRM_QUIT_TITLE", 40, Snow, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(680, 60), true);
            var body = Text(panel.transform, "Body", "CONFIRM_QUIT_BODY", 26, Mist, TextAlignmentOptions.Center, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(680, 90));
            var no = Button(panel.transform, "No", "CONFIRM_QUIT_NO", true, new Vector2(0.5f, 0), new Vector2(-160, 70), new Vector2(280, 72));
            var yes = Button(panel.transform, "Yes", "CONFIRM_QUIT_YES", false, new Vector2(0.5f, 0), new Vector2(160, 70), new Vector2(280, 72));
            d.title = title.GetComponent<LocalizedText>();
            d.body = body.GetComponent<LocalizedText>();
            d.yesButton = yes; d.noButton = no;
            d.yesLabel = yes.GetComponentInChildren<LocalizedText>();
            d.noLabel = no.GetComponentInChildren<LocalizedText>();
            root.gameObject.SetActive(false);
            return d;
        }

        public static VerticalLayoutGroup VStack(Transform t, float spacing, RectOffset pad = null, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = t.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = pad ?? new RectOffset(0, 0, 0, 0); v.childAlignment = align;
            v.childControlWidth = true; v.childControlHeight = false; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        /// <summary>One row "[key] action" for the controls tables.</summary>
        public static void ControlRow(Transform parent, string keyLabel, string actionKey, float y, float width = 720)
        {
            var row = At(parent, "Row_" + actionKey, new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(width, 54));
            var keyBox = Img(row, "Key", S("UI_Round8"), A(Frost, 0.18f), new Vector2(0, 0.5f), new Vector2(110, 0), new Vector2(220, 48), true);
            var km = keyBox.gameObject.AddComponent<RTLMirror>(); km.reverseLayout = false; km.flipFillOrigin = false;
            var kt = Text(keyBox.transform, "Text", keyLabel, 24, Frost, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(210, 44), true, false);
            var at = Text(row, "Action", actionKey, 26, Snow, TextAlignmentOptions.Left, new Vector2(0, 0.5f), new Vector2(250, 0), new Vector2(width - 260, 48), false, true, false, new Vector2(0, 0.5f));
            var am = at.gameObject.AddComponent<RTLMirror>(); am.reverseLayout = false; am.flipFillOrigin = false;
        }
    }
}
