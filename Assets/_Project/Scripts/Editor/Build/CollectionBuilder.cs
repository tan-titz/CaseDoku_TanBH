using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S16 suspect collection and S22 new-suspect popup (step 10c).
public static class CollectionBuilder
{
    // S16 (Skin A "S16 Bộ sưu tập nghi phạm"): full screen on the popup layer, so it can open over Solved from S22.
    public static CollectionWindow BuildCollection()
    {
        RectTransform root = WindowRoot("CollectionWindow", out CanvasGroup group);
        var window = root.gameObject.AddComponent<CollectionWindow>();

        Button back = AddButton(root, "Back", 40, 90, 240, 96, "card");
        Icon(back.transform, "back", 26, 26, 44, T.colors.ink);
        TextMeshProUGUI backLabel = AddText("Label", back.transform, FontRole.BodyBold, 32, T.colors.ink, TextAlignmentOptions.MidlineLeft, "collection.back");
        Place(backLabel, 86, 0, 150, 96);

        // The suspect in focus, in a ringed circle.
        Image circle = AddImage("Featured", root, T.colors.surface, T.Ui("circle_white"));
        Place(circle, 425, 190, 230, 230);
        Image ring = AddImage("Ring", circle.transform, T.colors.ink, T.Ui("ring_white"));
        Stretch(ring.rectTransform);
        Image featured = AddImage("Portrait", circle.transform, Color.white);
        featured.preserveAspect = true;
        Stretch(featured.rectTransform, 20, 8, 20, 20);
        CenterPivot(featured.rectTransform);

        TextMeshProUGUI title = AddText("Title", root, FontRole.Title, 64, T.colors.ink, TextAlignmentOptions.Center, "collection.title");
        AutoSize(title, 36, 64);
        Place(title, 40, 440, 1000, 80);
        TextMeshProUGUI count = AddText("Count", root, FontRole.Title, 40, T.colors.muted, TextAlignmentOptions.Center);
        Place(count, 40, 520, 1000, 56);

        // Story filters, centred in one row; made at runtime from the template.
        RectTransform filters = AddRect("Filters", root);
        Place(filters, 40, 596, 1000, 76);
        var row = filters.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = 16;
        row.childControlWidth = row.childControlHeight = false;
        Button chip = AddButton(filters, "FilterTemplate", 0, 0, 230, 70, "card");
        TextMeshProUGUI chipLabel = AddText("Label", chip.transform, FontRole.BodyBold, 28, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(chipLabel, 16, 28);
        Stretch(chipLabel.rectTransform, 12, 6, 12, 0);

        // Card grid, three to a row.
        ScrollRect scroll = AddScrollView("Cards", root);
        Stretch((RectTransform)scroll.transform, 0, 0, 0, 700);
        Object.DestroyImmediate(scroll.content.GetComponent<VerticalLayoutGroup>());
        var grid = scroll.content.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(300, 346);
        grid.spacing = new Vector2(30, 30);
        grid.padding = new RectOffset(60, 60, 10, 80);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 3;
        SuspectCardView card = BuildCard(scroll.content);

        WireWindow(window, UiName.Collection, UiLayer.Popup, group, null, UiAnimationType.Fade);
        Wire(window, "_back", back);
        Wire(window, "_featured", featured);
        Wire(window, "_count", count);
        Wire(window, "_filterRoot", filters);
        Wire(window, "_filterTemplate", chip);
        Wire(window, "_scroll", scroll);
        Wire(window, "_cardTemplate", card);
        return SavePrefab<CollectionWindow>(root.gameObject, "CollectionWindow");
    }

    // A collection card: mugshot with height lines, portrait, name; lock for a card not unlocked yet.
    private static SuspectCardView BuildCard(Transform parent)
    {
        Image root = AddImage("CardTemplate", parent, Color.white, T.Ui("card"));
        root.rectTransform.sizeDelta = new Vector2(300, 346);
        Button button = MakeButton(root);
        var view = root.gameObject.AddComponent<SuspectCardView>();

        Image mugshot = Mugshot(root.transform, 16, 16, 268, 214, false);
        Image portrait = AddImage("Portrait", mugshot.transform, Color.white);
        portrait.preserveAspect = true;
        Frac(portrait, 0.15f, 0.08f, 0.7f, 0.92f);
        CenterPivot(portrait.rectTransform);
        Image lockCircle = AddImage("Lock", mugshot.transform, T.colors.ink, T.Ui("circle_white"));
        Place(lockCircle, 104, 77, 60, 60);
        Icon(lockCircle.transform, "lock", 14, 12, 32, Color.white);

        TextMeshProUGUI name = AddText("Name", root.transform, FontRole.BodyBold, 28, T.colors.ink, TextAlignmentOptions.Center);
        name.textWrappingMode = TextWrappingModes.Normal;
        AutoSize(name, 18, 28);
        Place(name, 12, 236, 276, 92);

        Wire(view, "_button", button);
        Wire(view, "_mugshot", mugshot);
        Wire(view, "_portrait", portrait);
        Wire(view, "_name", name);
        Wire(view, "_lock", lockCircle.gameObject);
        return view;
    }

    // S22 (Skin A "S22 Popup thẻ nhân vật mới"): a mugshot card over the dimmed Solved screen.
    public static NewSuspectWindow BuildNewSuspect()
    {
        RectTransform root = AddRect("NewSuspectWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<NewSuspectWindow>();
        Color c = T.colors.ink;
        c.a = 0.78f;
        Image dim = AddImage("Dim", root, c);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform);

        TextMeshProUGUI title = AddText("Title", root, FontRole.Title, 80, T.colors.surface, TextAlignmentOptions.Center, "newsuspect.title");
        AutoSize(title, 40, 80);
        Place(title, 40, 250, 1000, 110);
        CenterPivot(title.rectTransform);

        Image card = AddImage("Card", root, Color.white, T.Ui("card_flat"));
        Place(card, 240, 400, 600, 760);
        CenterPivot(card.rectTransform);
        Transform p = card.transform;
        Image mugshot = Mugshot(p, 30, 30, 540, 500, true);
        Image portrait = AddImage("Portrait", mugshot.transform, Color.white);
        portrait.preserveAspect = true;
        Frac(portrait, 0.14f, 0.12f, 0.72f, 0.88f);
        Image plaque = AddImage("Plaque", mugshot.transform, T.colors.ink, T.Ui("round_white"));
        Place(plaque, 170, 430, 200, 50);
        TextMeshProUGUI number = AddText("Number", plaque.transform, FontRole.Label, 24, T.colors.surface, TextAlignmentOptions.Center);
        Stretch(number.rectTransform, 6, 2, 6, 0);
        TextMeshProUGUI name = AddText("Name", p, FontRole.Title, 52, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(name, 28, 52);
        Place(name, 20, 560, 560, 80);
        TextMeshProUGUI story = AddText("Story", p, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.Center);
        Place(story, 20, 646, 560, 44);

        Button collection = AddButton(root, "Collection", 150, 1210, 370, 110, "btn_secondary");
        TextMeshProUGUI collectionLabel = AddText("Label", collection.transform, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.Center, "newsuspect.collection");
        AutoSize(collectionLabel, 22, 40);
        Stretch(collectionLabel.rectTransform, 10, 6, 10, 0);
        Button ok = AddButton(root, "Ok", 560, 1210, 370, 110, "btn_primary");
        TextMeshProUGUI okLabel = AddText("Label", ok.transform, FontRole.Title, 48, T.colors.surface, TextAlignmentOptions.Center, "newsuspect.ok");
        Stretch(okLabel.rectTransform, 10, 6, 10, 0);

        BurstView burst = AddBurst(root);

        WireWindow(window, UiName.NewSuspect, UiLayer.Popup, group, null, UiAnimationType.Fade);
        Wire(window, "_title", title);
        Wire(window, "_card", card.rectTransform);
        Wire(window, "_portrait", portrait);
        Wire(window, "_number", number);
        Wire(window, "_name", name);
        Wire(window, "_story", story);
        Wire(window, "_collection", collection);
        Wire(window, "_ok", ok);
        Wire(window, "_burst", burst);
        return SavePrefab<NewSuspectWindow>(root.gameObject, "NewSuspectWindow");
    }

    // Police mugshot backdrop: paper with height lines; with marks, the heights are printed at the left.
    private static Image Mugshot(Transform parent, float x, float y, float w, float h, bool marks)
    {
        Image back = AddImage("Mugshot", parent, Color.white, null);
        back.color = T.colors.paper2;
        Place(back, x, y, w, h);
        Color line = T.colors.line;
        string[] heights = { "6'6", "6'", "5'6", "5'", "4'6", "4'" };
        int lines = marks ? heights.Length : 4;
        for (int i = 0; i < lines; i++)
        {
            float ly = h * (i + 1) / (lines + 1);
            Image l = AddImage("Line", back.transform, line);
            Place(l, 0, ly, w, 2);
            if (!marks) continue;
            TextMeshProUGUI mark = AddText("Mark", back.transform, FontRole.Label, 16, T.colors.muted, TextAlignmentOptions.BottomLeft);
            mark.text = heights[i];
            Place(mark, 8, ly - 24, 60, 22);
        }
        return back;
    }
}
