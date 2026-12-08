using System;
using System.Collections.Generic;
using CaseDoku.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Shared building blocks for the screen builders: skin A cards, buttons, texts, icons, layout and wiring.
// Coordinates follow the Figma skin (canvas 1080 x 1920, x/y from the parent's top-left corner).
public static class UiKit
{
    public const string PrefabFolder = "Assets/_Project/Prefabs/UI";

    public static Theme T { get; private set; }

    public static void Begin(Theme theme)
    {
        T = theme;
        T.Activate();
        EnsureFolder(PrefabFolder);
    }

    // ── Skin pieces ──

    public static RectTransform WindowRoot(string name, out CanvasGroup group)
    {
        Image root = AddImage(name, null, T.colors.bg);
        root.raycastTarget = true; // full-screen windows block taps to what is underneath
        root.rectTransform.sizeDelta = new Vector2(1080, 1920);
        group = root.gameObject.AddComponent<CanvasGroup>();
        return root.rectTransform;
    }

    // Shadowed sprites carry their hard shadow below the face, so the rect grows by the shadow height.
    public static float ShadowOf(string key) =>
        key == "popup" ? 10f : key.StartsWith("card") && key != "card_flat" || key.StartsWith("btn_") && key != "btn_disabled" ? 6f : 0f;

    public static Image Card(Transform parent, string name, float x, float y, float w, float h, string key)
    {
        Image image = AddImage(name, parent, Color.white, T.Ui(key));
        Place(image, x, y, w, h + ShadowOf(key));
        return image;
    }

    public static Button AddButton(Transform parent, string name, float x, float y, float w, float h, string key) =>
        MakeButton(Card(parent, name, x, y, w, h, key));

    // Turns an image into a button: it takes taps and has no colour transition (the skin sprites carry the look).
    // With press, it also sinks while held (ButtonPress); leave that off for dims, rows and tab slots.
    public static Button MakeButton(Image image, bool press = true)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        if (press) image.gameObject.AddComponent<ButtonPress>();
        return button;
    }

    public static Button IconButton(Transform parent, string name, float x, float y, float s, string icon)
    {
        Button button = AddButton(parent, name, x, y, s, s, "card");
        Icon(button.transform, icon, s * 0.24f, s * 0.24f, s * 0.52f, T.colors.ink);
        return button;
    }

    // A full-width bottom button (Submit, Continue...) with a localized title-font label.
    public static Button BottomButton(Transform parent, string name, float bottom, string key, string labelKey, Color labelColor,
        out TextMeshProUGUI label)
    {
        Button button = AddButton(parent, name, 60, 0, 960, 104, key);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, bottom);
        label = AddText("Label", button.transform, FontRole.Title, 44, labelColor, TextAlignmentOptions.Center, labelKey);
        Stretch(label.rectTransform, 0, 6, 0, 0);
        return button;
    }

    // Menu top bar (skin header()): optional back button, heart pill, optional hint pill, Settings on the right.
    // lead: leaves the back button's slot free for the caller (Shop: Remove ads).
    public static HeaderView Header(Transform parent, bool back, bool hints, bool lead = false)
    {
        RectTransform root = AddRect("Header", parent);
        root.anchorMin = new Vector2(0f, 1f);
        root.anchorMax = new Vector2(1f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(0f, 200f);
        root.anchoredPosition = Vector2.zero;
        var view = root.gameObject.AddComponent<HeaderView>();

        float x = 40;
        if (back)
        {
            Wire(view, "_back", IconButton(root, "Back", 40, 90, 96, "back"));
            x = 152;
        }
        if (lead) x = 152;
        TextMeshProUGUI hearts = Pill(root, "Hearts", x, 200, "heart", T.colors.heart);
        Image infinity = PillInfinity(hearts);
        Button heartButton = MakeButton(hearts.transform.parent.GetComponent<Image>());
        TextMeshProUGUI timer = AddText("HeartTimer", root, FontRole.Body, 27, T.colors.muted, TextAlignmentOptions.Top);
        AutoSize(timer, 18, 27);
        Place(timer, x, 192, 200, 36);
        Wire(view, "_heartsButton", heartButton);
        Wire(view, "_hearts", hearts);
        Wire(view, "_heartsInfinity", infinity.gameObject);
        Wire(view, "_heartTimer", timer);
        if (hints) Wire(view, "_hints", Pill(root, "Hints", x + 216, 200, "bulb", T.colors.bulb));
        Wire(view, "_settings", IconButton(root, "Settings", 944, 90, 96, "gear"));
        return view;
    }

    // Card with an icon and a number (skin pill()).
    public static TextMeshProUGUI Pill(Transform parent, string name, float x, float w, string icon, Color iconColor)
    {
        const float y = 90, h = 96;
        Image card = Card(parent, name, x, y, w, h, "card");
        Icon(card.transform, icon, 22, (h - h * 0.5f) / 2f, h * 0.5f, iconColor);
        // The number is centred in the space right of the icon; it shrinks for "140" hints or "10/10" hearts.
        TextMeshProUGUI value = AddText("Value", card.transform, FontRole.Title, 42, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(value, 24, 42);
        Place(value, 22 + h * 0.5f + 4, 0, w - (22 + h * 0.5f + 4) - 12, h);
        return value;
    }

    // An infinity sign in a pill's number slot, shown instead of the number while hearts are unlimited.
    public static Image PillInfinity(TextMeshProUGUI value)
    {
        Image infinity = AddImage("Infinity", value.transform.parent, T.colors.heart, T.Icon("infinity"));
        infinity.preserveAspect = true;
        RectTransform slot = value.rectTransform;
        Place(infinity, slot.anchoredPosition.x + (slot.sizeDelta.x - 64) / 2f, (slot.sizeDelta.y - 64) / 2f, 64, 64);
        infinity.gameObject.SetActive(false);
        return infinity;
    }

    // Round button with an ink ring and an icon, plus a caption under it (Home side buttons).
    public static Button RoundButton(Transform parent, string name, float cx, float cy, float s, string icon, string captionKey)
    {
        Image circle = AddImage(name, parent, T.colors.surface, T.Ui("circle_white"));
        Place(circle, cx - s / 2, cy - s / 2, s, s);
        Button button = MakeButton(circle);
        Image ring = AddImage("Ring", circle.transform, T.colors.ink, T.Ui("ring_white"));
        Stretch(ring.rectTransform);
        Icon(circle.transform, icon, s * 0.24f, s * 0.24f, s * 0.52f, T.colors.ink);
        TextMeshProUGUI caption = AddText("Caption", parent, FontRole.BodyBold, 28, T.colors.ink, TextAlignmentOptions.Top, captionKey);
        AutoSize(caption, 18, 28);
        Place(caption, cx - 100, cy + s / 2 + 8, 200, 38);
        return button;
    }

    // Full-screen layer for paper-bit bursts (BurstView); add it last so the pieces fly over the screen's content.
    public static BurstView AddBurst(Transform parent)
    {
        RectTransform rect = AddRect("Burst", parent);
        Stretch(rect);
        return rect.gameObject.AddComponent<BurstView>();
    }

    // A dark pill with one line of light text, centred at the top edge of its parent with its bottom `lift` above it.
    // The pill grows with the text (padding 40 x 14); taps go through it. Hidden until ToastView.Show.
    public static ToastView AddToast(Transform parent, float lift)
    {
        Color dark = T.colors.ink;
        dark.a = 0.92f;
        Image pill = AddImage("Toast", parent, dark, T.Ui("pill_white"));
        RectTransform rect = pill.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, lift);
        rect.sizeDelta = new Vector2(400f, 64f);
        var row = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(40, 40, 14, 14);
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        var fit = pill.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var group = pill.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        TextMeshProUGUI text = AddText("Text", pill.transform, FontRole.BodyBold, 30, T.colors.surface, TextAlignmentOptions.Center);
        var textSize = text.gameObject.AddComponent<LayoutElement>(); // ToastView caps a long line's width
        var view = pill.gameObject.AddComponent<ToastView>();
        Wire(view, "_group", group);
        Wire(view, "_text", text);
        Wire(view, "_textSize", textSize);
        pill.gameObject.SetActive(false);
        return view;
    }

    // A rubber-stamp word in an outlined box, slightly rotated (UNSOLVED, CASE CLOSED...).
    public static Image Stamp(Transform parent, string name, float x, float y, float w, float h, string key, Color color, float angle)
    {
        Image frame = AddImage(name, parent, color, T.Ui("frame_white"));
        Place(frame, x, y, w, h);
        frame.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
        TextMeshProUGUI text = AddText("Label", frame.transform, FontRole.Label, 30, color, TextAlignmentOptions.Center, key);
        AutoSize(text, 14, 30);
        Stretch(text.rectTransform, 10, 4, 10, 4);
        return frame;
    }

    public static Image Icon(Transform parent, string key, float x, float y, float s, Color color)
    {
        Image image = AddImage("Icon", parent, color, T.Icon(key));
        image.preserveAspect = true;
        Place(image, x, y, s, s);
        return image;
    }

    // Shrinks a tag to its text: width (and optionally height) from the label plus padding.
    public static void FitWidth(GameObject tag, int pad, bool fitHeight = false)
    {
        var row = tag.AddComponent<HorizontalLayoutGroup>();
        row.padding = new RectOffset(pad, pad, fitHeight ? 2 : 0, fitHeight ? 2 : 0);
        row.childAlignment = TextAnchor.MiddleCenter;
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        var fitter = tag.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        if (fitHeight) fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    public static ScrollRect AddScrollView(string name, Transform parent)
    {
        RectTransform rect = AddRect(name, parent);
        var scroll = rect.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        Image viewport = AddImage("Viewport", rect, Color.clear);
        viewport.raycastTarget = true; // drags on empty space still scroll
        Stretch(viewport.rectTransform);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = AddRect("Content", viewport.transform);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = content.offsetMax = Vector2.zero;
        var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
        column.childControlWidth = column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        return scroll;
    }

    // Fade + bobbing arrow over the bottom of a scroll view while more content is below (ScrollHint).
    public static ScrollHint AddScrollHint(ScrollRect scroll, Color panelColor, float fadeHeight, float arrowSize)
    {
        RectTransform hint = AddRect("MoreBelow", scroll.transform);
        hint.anchorMin = new Vector2(0f, 0f);
        hint.anchorMax = new Vector2(1f, 0f);
        hint.pivot = new Vector2(0.5f, 0f);
        hint.sizeDelta = new Vector2(0f, fadeHeight);
        hint.anchoredPosition = Vector2.zero;

        Image fade = AddImage("Fade", hint, panelColor, T.Ui("fade"));
        Stretch(fade.rectTransform);

        Image circle = AddImage("Arrow", hint, T.colors.ink, T.Ui("circle_white"));
        Center(circle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, arrowSize * 0.5f + 4f), new Vector2(arrowSize, arrowSize));
        Button button = MakeButton(circle, press: false);
        Image chevron = AddImage("Chevron", circle.transform, T.colors.surface, T.Icon("chevR"));
        Center(chevron.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(arrowSize * 0.5f, arrowSize * 0.5f));
        chevron.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f); // point down

        var view = scroll.gameObject.AddComponent<ScrollHint>();
        Wire(view, "_scroll", scroll);
        Wire(view, "_hint", hint.gameObject);
        Wire(view, "_arrow", button);
        Wire(view, "_arrowIcon", circle.rectTransform);
        return view;
    }

    // ── Basic UI ──

    public static RectTransform AddRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rect = (RectTransform)go.transform;
        if (parent != null) rect.SetParent(parent, false);
        return rect;
    }

    // Images are decoration by default: only buttons, cells and dims receive taps.
    public static Image AddImage(string name, Transform parent, Color color, Sprite sprite = null)
    {
        var image = AddRect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        return image;
    }

    // Every text gets a SkinText: the font follows its role and the language; with a key, so does the text.
    // Without a key the text is filled in by code.
    public static TextMeshProUGUI AddText(string name, Transform parent, FontRole role, float size, Color color,
        TextAlignmentOptions alignment, string key = null)
    {
        var tmp = AddRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = T.Font(role, CaseDoku.Core.Lang.En);
        if (font != null) tmp.font = font;
        tmp.text = key != null ? CaseDoku.Core.Strings.Get(key) : "";
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;

        var skin = tmp.gameObject.AddComponent<SkinText>();
        WireInt(skin, "_role", (int)role);
        if (key != null) WireString(skin, "_key", key);
        return tmp;
    }

    public static void AutoSize(TextMeshProUGUI text, float min, float max)
    {
        text.enableAutoSizing = true;
        text.fontSizeMin = min;
        text.fontSizeMax = max;
    }

    // x, y, w, h in parent pixels from its top-left corner (Figma coordinates).
    public static void Place(Component c, float x, float y, float w, float h)
    {
        var rect = (RectTransform)c.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, -y);
    }

    // Fractions of the parent, y from the top.
    public static void Frac(Component c, float x, float y, float w, float h)
    {
        var rect = (RectTransform)c.transform;
        rect.anchorMin = new Vector2(x, 1f - y - h);
        rect.anchorMax = new Vector2(x + w, 1f - y);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // Moves the pivot to the centre without moving the rect, so it scales and turns in place (stamps, pops, presses).
    // Uses the real size, so stretched rects work too.
    public static void CenterPivot(RectTransform rect)
    {
        Vector2 delta = new Vector2(0.5f, 0.5f) - rect.pivot;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition += Vector2.Scale(delta, rect.rect.size);
    }

    public static void Center(RectTransform rect, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = offset;
    }

    public static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    // ── Wiring and assets ──

    public static void WireWindow(UIBaseWindow window, UiName uiName, UiLayer layer, CanvasGroup group,
        RectTransform panel, UiAnimationType animation)
    {
        Wire(window, "_canvasGroup", group);
        Wire(window, "_panel", panel);
        WireInt(window, "_uiName", (int)uiName);
        WireInt(window, "_layer", (int)layer);
        WireInt(window, "_animation", (int)animation);
    }

    public static TComponent SavePrefab<TComponent>(GameObject root, string prefabName) where TComponent : Component
    {
        // Buttons sink into their centre when pressed, whatever corner the builder placed them from.
        foreach (ButtonPress press in root.GetComponentsInChildren<ButtonPress>(true))
            CenterPivot((RectTransform)press.transform);
        string path = PrefabFolder + "/" + prefabName + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        var prefab = AssetDatabase.LoadAssetAtPath<TComponent>(path);
        if (prefab == null) throw new InvalidOperationException("[CaseDoku] Could not save prefab " + path);
        return prefab;
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
    }

    // Serialized fields are private, so they are assigned by name; a renamed field fails loudly here.
    public static SerializedProperty Require(SerializedObject so, string field)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property == null)
            throw new InvalidOperationException($"[CaseDoku] {so.targetObject.GetType().Name} has no serialized field '{field}'.");
        return property;
    }

    public static void Wire(UnityEngine.Object target, string field, UnityEngine.Object value) =>
        Set(target, field, p => p.objectReferenceValue = value);

    public static void WireInt(UnityEngine.Object target, string field, int value) =>
        Set(target, field, p => p.intValue = value);

    public static void WireBool(UnityEngine.Object target, string field, bool value) =>
        Set(target, field, p => p.boolValue = value);

    public static void WireString(UnityEngine.Object target, string field, string value) =>
        Set(target, field, p => p.stringValue = value);

    public static void WireArray(UnityEngine.Object target, string field, IReadOnlyList<UnityEngine.Object> values) =>
        Set(target, field, p =>
        {
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        });

    private static void Set(UnityEngine.Object target, string field, Action<SerializedProperty> assign)
    {
        var so = new SerializedObject(target);
        assign(Require(so, field));
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
