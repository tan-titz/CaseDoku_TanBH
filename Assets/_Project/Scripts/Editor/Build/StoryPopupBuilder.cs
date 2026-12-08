using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S19 plot and S20 new story popup (step 10d).
public static class StoryPopupBuilder
{
    // S19 (Skin A "S19 Cốt truyện"): full screen on the popup layer. Cover and chapters scroll; CLOSE stays at the bottom.
    public static PlotWindow BuildPlot()
    {
        RectTransform root = WindowRoot("PlotWindow", out CanvasGroup group);
        var window = root.gameObject.AddComponent<PlotWindow>();

        Button back = IconButton(root, "Back", 40, 90, 96, "back");
        TextMeshProUGUI title = AddText("Title", root, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(title, 24, 44);
        Place(title, 160, 90, 760, 96);

        ScrollRect scroll = AddScrollView("Pages", root);
        Stretch((RectTransform)scroll.transform, 0, 180, 0, 210);
        var column = scroll.content.GetComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(60, 60, 10, 40);
        column.spacing = 36;

        // Cover in a paper frame, about 3:2 like the cover art.
        Image frame = AddImage("CoverFrame", scroll.content, Color.white, T.Ui("card_flat"));
        frame.gameObject.AddComponent<LayoutElement>().preferredHeight = 640;
        Image cover = AddImage("Cover", frame.transform, Color.white);
        Stretch(cover.rectTransform, 16, 16, 16, 16);

        TextMeshProUGUI none = AddText("None", scroll.content, FontRole.BodyItalic, 32, T.colors.muted, TextAlignmentOptions.Center, "plot.none");
        none.textWrappingMode = TextWrappingModes.Normal;

        ChapterView chapter = BuildChapter(scroll.content);

        Button close = BottomButton(root, "Close", 40, "btn_primary", "plot.close", T.colors.surface, out _);
        BurstView burst = AddBurst(root);

        WireWindow(window, UiName.Plot, UiLayer.Popup, group, null, UiAnimationType.Fade);
        Wire(window, "_back", back);
        Wire(window, "_title", title);
        Wire(window, "_cover", cover);
        Wire(window, "_scroll", scroll);
        Wire(window, "_chapterTemplate", chapter);
        Wire(window, "_none", none);
        Wire(window, "_close", close);
        Wire(window, "_burst", burst);
        return SavePrefab<PlotWindow>(root.gameObject, "PlotWindow");
    }

    // Chapter template (inactive): title row (lock, title, red underline, NEW stamp), then the text or the unlock note.
    private static ChapterView BuildChapter(Transform parent)
    {
        RectTransform root = AddRect("ChapterTemplate", parent);
        var column = root.gameObject.AddComponent<VerticalLayoutGroup>();
        column.childControlWidth = column.childControlHeight = true;
        column.childForceExpandWidth = true;
        column.childForceExpandHeight = false;
        column.spacing = 12;
        var view = root.gameObject.AddComponent<ChapterView>();

        RectTransform head = AddRect("Head", root);
        head.gameObject.AddComponent<LayoutElement>().preferredHeight = 84;
        Image lockIcon = Icon(head, "lock", 0, 14, 48, T.colors.muted);
        TextMeshProUGUI title = AddText("Title", head, FontRole.Title, 48, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        AutoSize(title, 26, 48);
        Place(title, 0, 0, 760, 76);
        Image underline = AddImage("Underline", head, T.colors.accent);
        Place(underline, 0, 76, 80, 6);
        Image stamp = Stamp(head, "NewStamp", 790, 8, 160, 64, "plot.new", T.colors.accent, 8f);
        CenterPivot(stamp.rectTransform);

        TextMeshProUGUI text = AddText("Text", root, FontRole.Body, 34, T.colors.ink, TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.lineSpacing = 8;
        TextMeshProUGUI note = AddText("Note", root, FontRole.BodyItalic, 28, T.colors.muted, TextAlignmentOptions.TopLeft);
        note.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;

        Wire(view, "_title", title);
        Wire(view, "_underline", underline.gameObject);
        Wire(view, "_lock", lockIcon.gameObject);
        Wire(view, "_text", text);
        Wire(view, "_note", note);
        Wire(view, "_newStamp", stamp.rectTransform);
        return view;
    }

    // S20 (Skin A "S20 Popup story mới mở"): over the dimmed Solved screen.
    public static NewStoryWindow BuildNewStory()
    {
        RectTransform root = AddRect("NewStoryWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<NewStoryWindow>();
        Color c = T.colors.ink;
        c.a = 0.78f;
        Image dim = AddImage("Dim", root, c);
        dim.raycastTarget = true;
        Stretch(dim.rectTransform);

        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Center(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 1100));
        Transform p = panel.transform;
        TextMeshProUGUI title = AddText("Title", p, FontRole.Title, 56, T.colors.ink, TextAlignmentOptions.Center, "newstory.title");
        AutoSize(title, 30, 56);
        Place(title, 20, 50, 920, 80);
        Image underline = AddImage("Underline", p, T.colors.accent);
        Place(underline, 440, 136, 80, 6);

        Image frame = AddImage("CoverFrame", p, T.colors.ink, T.Ui("round_white"));
        Place(frame, 70, 170, 820, 452);
        Image cover = AddImage("Cover", frame.transform, Color.white);
        Stretch(cover.rectTransform, 6, 6, 6, 6);
        CenterPivot(frame.rectTransform);
        Image stamp = Stamp(p, "Stamp", 560, 190, 300, 70, "newstory.stamp", T.colors.accent, 10f);
        CenterPivot(stamp.rectTransform);

        TextMeshProUGUI name = AddText("Name", p, FontRole.Title, 64, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(name, 32, 64);
        Place(name, 40, 650, 880, 84);
        TextMeshProUGUI cases = AddText("Cases", p, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.Center);
        Place(cases, 40, 734, 880, 44);

        Button play = AddButton(p, "Play", 70, 810, 820, 116, "btn_primary");
        TextMeshProUGUI playLabel = AddText("Label", play.transform, FontRole.Title, 52, T.colors.surface, TextAlignmentOptions.Center, "newstory.play");
        Stretch(playLabel.rectTransform, 10, 6, 10, 0);
        Button later = AddButton(p, "Later", 300, 960, 360, 90, "btn_secondary");
        TextMeshProUGUI laterLabel = AddText("Label", later.transform, FontRole.BodyBold, 32, T.colors.ink, TextAlignmentOptions.Center, "newstory.later");
        Stretch(laterLabel.rectTransform, 0, 6, 0, 0);

        BurstView burst = AddBurst(root);

        WireWindow(window, UiName.NewStory, UiLayer.Popup, group, panel.rectTransform, UiAnimationType.Scale);
        Wire(window, "_coverFrame", frame.rectTransform);
        Wire(window, "_cover", cover);
        Wire(window, "_stamp", stamp.rectTransform);
        Wire(window, "_name", name);
        Wire(window, "_cases", cases);
        Wire(window, "_play", play);
        Wire(window, "_later", later);
        Wire(window, "_burst", burst);
        return SavePrefab<NewStoryWindow>(root.gameObject, "NewStoryWindow");
    }
}
