using System.Collections.Generic;
using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S04 game screen (Skin A frame "S04 Màn chơi"; top bar, room names and notebook from "S04-T", 2026-11-05) and its
// gear menu S14-G.
public static class GameScreenBuilder
{
    private const float BarHeight = 112f;

    public static GameScreenWindow Build(CellView cell, ChipView chip, ClueRowView clueRow, HintChipView hintChip)
    {
        RectTransform root = WindowRoot("GameScreenWindow", out CanvasGroup group);
        var window = root.gameObject.AddComponent<GameScreenWindow>();

        // Top bar (S04-T, 2026-11-05): Undo, clock, hearts, hints, Settings. Back and Info moved into the gear's menu.
        // The bar's height on screen is set by GameScreenWindow.Layout (lower on taller phones).
        RectTransform topBar = AddRect("TopBar", root);
        topBar.anchorMin = new Vector2(0f, 1f);
        topBar.anchorMax = new Vector2(1f, 1f);
        topBar.pivot = new Vector2(0.5f, 1f);
        topBar.sizeDelta = new Vector2(0f, BarHeight + 6f);
        topBar.anchoredPosition = new Vector2(0f, -128f);
        Button undo = IconButton(topBar, "Undo", 60, 0, BarHeight, "undo");
        TextMeshProUGUI timer = GamePill(topBar, "Timer", 194, 216, "clock", T.colors.ink, out _);
        TextMeshProUGUI hearts = GamePill(topBar, "Hearts", 432, 232, "heart", T.colors.heart, out _);
        Image heartsInfinity = PillInfinity(hearts);
        TextMeshProUGUI hintCount = GamePill(topBar, "Hint", 686, 200, "bulb", T.colors.bulb, out Image hintCard);
        Button hint = MakeButton(hintCard);
        var hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        // No hints in the wallet: an ad sign sits where the number was (an ad gets one, H11).
        Image adBadge = AddImage("AdBadge", hintCard.transform, T.colors.ink, T.Ui("circle_white"));
        RectTransform slot = hintCount.rectTransform;
        Place(adBadge, slot.anchoredPosition.x + (slot.sizeDelta.x - 60) / 2f, (BarHeight - 60) / 2f, 60, 60);
        Icon(adBadge.transform, "play", 16, 15, 30, T.colors.sel);
        Button settings = IconButton(topBar, "Settings", 908, 0, BarHeight, "gear");

        // Revealed hints: chips under the top bar; the board shrinks below them (GameScreenWindow.Layout).
        ScrollRect hintScroll = AddScrollView("Hints", root);
        Place(hintScroll, 60, 268, 960, 0);
        Object.DestroyImmediate(hintScroll.content.GetComponent<ContentSizeFitter>());
        Object.DestroyImmediate(hintScroll.content.GetComponent<VerticalLayoutGroup>());
        var hintStrip = hintScroll.gameObject.AddComponent<HintStripView>();
        Wire(hintStrip, "_scroll", hintScroll);
        Wire(hintStrip, "_chipPrefab", hintChip);

        BoardView board = BoardPrefabBuilder.AddBoard(root, cell, 268, 960);

        // Everything between the board and Submit; its top edge is set per case (smaller board for 7x7).
        RectTransform lower = AddRect("Lower", root);
        Stretch(lower, 0, 148, 0, 1258);

        var tools = new List<Object>();
        string[,] toolDefs = { { "pin", "place" }, { "pencil", "pencil" }, { "xmark", "mark" }, { "eraser", "eraser" } };
        for (int i = 0; i < 4; i++)
        {
            Button tool = AddButton(lower, "Tool_" + toolDefs[i, 1], 60 + i * 244, 0, 228, 84, "card");
            var row = tool.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 12;
            row.padding = new RectOffset(0, 0, 0, 6); // the card's hard shadow
            // The row measures its children, so a longer Vietnamese word still sits centred next to the icon.
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            Image icon = AddImage("Icon", tool.transform, i == 2 ? T.colors.accent : T.colors.ink, T.Icon(toolDefs[i, 0]));
            var iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.preferredWidth = iconSize.preferredHeight = 40;
            TextMeshProUGUI label = AddText("Label", tool.transform, FontRole.BodyBold, 32, T.colors.ink,
                TextAlignmentOptions.MidlineLeft, "game.tool." + toolDefs[i, 1]);
            AutoSize(label, 22, 32);
            var labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.preferredHeight = 50;
            tools.Add(tool);
        }

        RectTransform chips = AddRect("Chips", lower);
        Place(chips, 60, 110, 960, 164);
        var chipRow = chips.gameObject.AddComponent<HorizontalLayoutGroup>();
        chipRow.spacing = 12;
        chipRow.childControlWidth = chipRow.childControlHeight = true;
        chipRow.childForceExpandWidth = chipRow.childForceExpandHeight = true;

        // Clue notebook: index card with a red margin line, scrolling list of clue lines.
        Image notebook = AddImage("Notebook", lower, Color.white, T.Ui("card"));
        Stretch(notebook.rectTransform, 60, 0, 60, 302);
        Color margin = T.colors.accent;
        margin.a = 0.6f;
        Image marginLine = AddImage("Margin", notebook.transform, margin);
        marginLine.rectTransform.anchorMin = new Vector2(0f, 0f);
        marginLine.rectTransform.anchorMax = new Vector2(0f, 1f);
        marginLine.rectTransform.pivot = new Vector2(0f, 0.5f);
        marginLine.rectTransform.sizeDelta = new Vector2(2f, -14f);
        marginLine.rectTransform.anchoredPosition = new Vector2(14f + ClueRowView.MarginX, 3f);
        ScrollRect scroll = AddScrollView("Clues", notebook.transform);
        Stretch((RectTransform)scroll.transform, 14, 14, 14, 10);
        AddScrollHint(scroll, T.colors.surface, 70, 48); // clues hidden below the notebook's edge

        // Short notes on the board, just above its bottom edge and the tools ("Eraser is on" when the Eraser taps a blank cell).
        ToastView toast = AddToast(lower, 46f);

        Button submit = BottomButton(root, "Submit", 20, "btn_disabled", "game.submit", T.colors.surface, out TextMeshProUGUI submitLabel);

        // Hard case intro: dimmed screen, a paper slip with a HARD CASE stamp (step 9b). Tapping skips it.
        RectTransform hard = AddRect("HardIntro", root);
        Stretch(hard);
        var hardGroup = hard.gameObject.AddComponent<CanvasGroup>();
        Color veil = T.colors.ink;
        veil.a = 0.72f;
        Image hardDim = AddImage("Dim", hard, veil);
        Stretch(hardDim.rectTransform);
        Button hardSkip = MakeButton(hardDim, press: false);
        RectTransform seal = AddRect("Seal", hard);
        Center(seal, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(760, 280));
        Image slip = AddImage("Slip", seal, Color.white, T.Ui("card_flat"));
        Stretch(slip.rectTransform);
        Image hardStamp = Stamp(seal, "Stamp", 50, 50, 660, 180, "game.hard_case", T.colors.accent, 0f);
        AutoSize(hardStamp.GetComponentInChildren<TextMeshProUGUI>(), 40, 120);

        // The token under the finger while a chip is dragged to the board: the face on a paper disc.
        RectTransform ghost = AddRect("DragGhost", root);
        Center(ghost, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 140));
        var ghostGroup = ghost.gameObject.AddComponent<CanvasGroup>();
        ghostGroup.blocksRaycasts = false;
        ghostGroup.interactable = false;
        Image ghostDisc = AddImage("Disc", ghost, T.colors.surface, T.Ui("circle_white"));
        Stretch(ghostDisc.rectTransform);
        Image ghostRing = AddImage("Ring", ghost, T.colors.ink, T.Ui("ring_white"));
        Stretch(ghostRing.rectTransform);
        Image ghostFace = AddImage("Face", ghost, Color.white);
        ghostFace.preserveAspect = true;
        Stretch(ghostFace.rectTransform, 12, 12, 12, 12);
        ghost.gameObject.SetActive(false);

        BurstView burst = AddBurst(root);
        GuideView guide = AddGuide(root); // on top of everything in the window

        WireWindow(window, UiName.GameScreen, UiLayer.Window, group, null, UiAnimationType.Fade);
        Wire(window, "_topBar", topBar);
        Wire(window, "_undo", undo);
        Wire(window, "_timer", timer);
        Wire(window, "_hearts", hearts);
        Wire(window, "_heartsInfinity", heartsInfinity.gameObject);
        Wire(window, "_settings", settings);
        Wire(window, "_hint", hint);
        Wire(window, "_hintGroup", hintGroup);
        Wire(window, "_hintCount", hintCount);
        Wire(window, "_hintAd", adBadge.gameObject);
        Wire(window, "_hintStrip", hintStrip);
        Wire(window, "_board", board);
        Wire(window, "_lower", lower);
        WireArray(window, "_tools", tools);
        Wire(window, "_chipRoot", chips);
        Wire(window, "_chipPrefab", chip);
        Wire(window, "_clueScroll", scroll);
        Wire(window, "_cluePrefab", clueRow);
        Wire(window, "_submit", submit);
        Wire(window, "_submitBackground", submit.targetGraphic);
        Wire(window, "_submitLabel", submitLabel);
        Wire(window, "_ghost", ghost);
        Wire(window, "_ghostGroup", ghostGroup);
        Wire(window, "_ghostFace", ghostFace);
        Wire(window, "_burst", burst);
        Wire(window, "_hardIntro", hardGroup);
        Wire(window, "_hardSeal", seal);
        Wire(window, "_hardSkip", hardSkip);
        Wire(window, "_toast", toast);
        Wire(window, "_guideView", guide);
        return SavePrefab<GameScreenWindow>(root.gameObject, "GameScreenWindow");
    }

    // The guided first case (F01): four dim panels around a hole, a glowing yellow frame on the hole, a paper bubble
    // and the pointing hand. GuideView places them every frame.
    private static GuideView AddGuide(Transform root)
    {
        RectTransform rect = AddRect("Guide", root);
        Stretch(rect);
        var group = rect.gameObject.AddComponent<CanvasGroup>();
        var view = rect.gameObject.AddComponent<GuideView>();

        Color veil = T.colors.ink;
        veil.a = 0.62f;
        var dims = new List<Object>();
        foreach (string side in new[] { "Top", "Bottom", "Left", "Right" })
        {
            Image dim = AddImage("Dim" + side, rect, veil);
            dim.raycastTarget = true; // taps outside the hole stop here
            dims.Add(dim.rectTransform);
        }
        Image ring = AddImage("Ring", rect, T.colors.sel, T.Ui("frame_white"));

        Image catcherImage = AddImage("Catcher", rect, Color.clear);
        Stretch(catcherImage.rectTransform);
        Button catcher = MakeButton(catcherImage, press: false);

        // The hand's parent sits on the hole's centre, turned so the finger points up and to the left; the art moves
        // along the finger. The art's pivot is the fingertip (ui_hand comes from make_hand in export_unity_art.py:
        // a 336x448 sticker shown in a 168x224 rect, fingertip at x 62, y 10 of that rect).
        RectTransform hand = AddRect("Hand", rect);
        Center(hand, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        hand.localRotation = Quaternion.Euler(0f, 0f, 20f);
        Image handArt = AddImage("Art", hand, Color.white, T.Ui("hand"));
        RectTransform art = handArt.rectTransform;
        art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
        art.sizeDelta = new Vector2(168f, 224f);
        art.pivot = new Vector2(62f / 168f, 1f - 10f / 224f);
        art.anchoredPosition = Vector2.zero;

        Image bubble = AddImage("Bubble", rect, Color.white, T.Ui("card"));
        Center(bubble.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 240f));
        TextMeshProUGUI text = AddText("Text", bubble.transform, FontRole.Body, 36, T.colors.ink, TextAlignmentOptions.TopLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        RectTransform tr = text.rectTransform;
        tr.anchorMin = new Vector2(0f, 1f);
        tr.anchorMax = new Vector2(1f, 1f);
        tr.pivot = new Vector2(0.5f, 1f);
        tr.offsetMin = new Vector2(44f, -640f);
        tr.offsetMax = new Vector2(-44f, -28f);
        TextMeshProUGUI tap = AddText("Tap", bubble.transform, FontRole.BodyBold, 28, T.colors.accent,
            TextAlignmentOptions.Right, "guide.tap");
        RectTransform tapRect = tap.rectTransform;
        tapRect.anchorMin = new Vector2(0f, 0f);
        tapRect.anchorMax = new Vector2(1f, 0f);
        tapRect.pivot = new Vector2(0.5f, 0f);
        tapRect.offsetMin = new Vector2(44f, 30f);
        tapRect.offsetMax = new Vector2(-44f, 72f);

        WireArray(view, "_dims", dims);
        Wire(view, "_group", group);
        Wire(view, "_ring", ring);
        Wire(view, "_bubble", bubble.rectTransform);
        Wire(view, "_text", text);
        Wire(view, "_tapLabel", tap.gameObject);
        Wire(view, "_hand", hand);
        Wire(view, "_handArt", art);
        Wire(view, "_catcher", catcher);
        rect.gameObject.SetActive(false);
        return view;
    }

    // A top-bar card with an icon and a number centred in the space right of it (skin pill(), 112 high).
    private static TextMeshProUGUI GamePill(Transform parent, string name, float x, float w, string icon, Color iconColor,
        out Image card)
    {
        const float s = 56f;
        card = Card(parent, name, x, 0, w, BarHeight, "card");
        Icon(card.transform, icon, 20, (BarHeight - s) / 2f, s, iconColor);
        TextMeshProUGUI value = AddText("Value", card.transform, FontRole.Title, 48, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(value, 24, 48); // "10/10", "1:02:33"
        Place(value, 20 + s + 6, 0, w - (20 + s + 6) - 12, BarHeight);
        return value;
    }

    // S14-G: centred popup over the dimmed game. Rows reuse the Settings sheet's, narrower.
    public static GameMenuWindow BuildMenu()
    {
        const float pw = 940f, ph = 1230f, x = 44f, w = pw - 88f;
        RectTransform root = AddRect("GameMenuWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<GameMenuWindow>();

        Button dim = MenuPopupBuilder.Dim(root);
        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Center(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(pw, ph + ShadowOf("popup")));
        panel.raycastTarget = true; // taps on the panel do not close it
        Transform p = panel.transform;

        TextMeshProUGUI title = AddText("Title", p, FontRole.Title, 60, T.colors.ink, TextAlignmentOptions.Center, "settings.title");
        Place(title, 20, 40, pw - 40, 80);
        Image underline = AddImage("Underline", p, T.colors.accent);
        Place(underline, pw / 2f - 40f, 126, 80, 6);
        TextMeshProUGUI caseLine = AddText("CaseLine", p, FontRole.BodyBold, 32, T.colors.muted, TextAlignmentOptions.Center);
        AutoSize(caseLine, 20, 32);
        Place(caseLine, 40, 148, pw - 80, 44);

        MenuPopupBuilder.Section(p, 226, "game.menu.sound_play", x);
        ToggleView sound = MenuPopupBuilder.Toggle(p, 266, "speaker", "settings.sound", x, w);
        ToggleView haptics = MenuPopupBuilder.Toggle(p, 380, "vibrate", "settings.haptics", x, w);
        ToggleView autoMark = MenuPopupBuilder.Toggle(p, 494, "xmark", "settings.automark", x, w);
        MenuPopupBuilder.Section(p, 628, "game.menu.help", x);
        Button howToPlay = MenuPopupBuilder.Row(p, 668, "question", "settings.how_to_play", out _, x: x, w: w);
        MenuPopupBuilder.Section(p, 802, "game.menu.this_case", x);
        float bw = (w - 24f) / 2f;
        Button replay = IconLabelButton(p, "Replay", x, 842, bw, 120, "btn_secondary", "refresh", "game.menu.replay", T.colors.ink);
        Button home = IconLabelButton(p, "Home", x + bw + 24f, 842, bw, 120, "btn_secondary", "home", "game.menu.home", T.colors.ink);
        TextMeshProUGUI note = AddText("HeartNote", p, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.Center, "game.menu.heart_note");
        note.richText = true;
        AutoSize(note, 20, 30);
        Place(note, x, 980, w, 44);
        Button resume = IconLabelButton(p, "Resume", x, 1050, w, 124, "btn_primary", "play", "game.menu.resume", T.colors.surface);
        Button close = IconButton(p, "Close", pw - 80, -30, 104, "close");

        WireWindow(window, UiName.GameMenu, UiLayer.Popup, group, panel.rectTransform, UiAnimationType.Scale);
        Wire(window, "_dim", dim);
        Wire(window, "_close", close);
        Wire(window, "_caseLine", caseLine);
        Wire(window, "_sound", sound);
        Wire(window, "_haptics", haptics);
        Wire(window, "_autoMark", autoMark);
        Wire(window, "_howToPlay", howToPlay);
        Wire(window, "_replay", replay);
        Wire(window, "_home", home);
        Wire(window, "_heartNote", note.gameObject);
        Wire(window, "_resume", resume);
        return SavePrefab<GameMenuWindow>(root.gameObject, "GameMenuWindow");
    }

    // A button with an icon and a title-font word, centred together (Replay, Home, RESUME).
    private static Button IconLabelButton(Transform parent, string name, float x, float y, float w, float h, string key,
        string icon, string labelKey, Color color)
    {
        Button button = AddButton(parent, name, x, y, w, h, key);
        var row = button.gameObject.AddComponent<HorizontalLayoutGroup>();
        row.childAlignment = TextAnchor.MiddleCenter;
        row.spacing = 14;
        row.padding = new RectOffset(12, 12, 0, (int)ShadowOf(key));
        row.childControlWidth = row.childControlHeight = true;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        Image image = AddImage("Icon", button.transform, color, T.Icon(icon));
        image.preserveAspect = true;
        var iconSize = image.gameObject.AddComponent<LayoutElement>();
        iconSize.preferredWidth = iconSize.preferredHeight = Mathf.Round(h * 0.42f);
        TextMeshProUGUI label = AddText("Label", button.transform, FontRole.Title, 42, color, TextAlignmentOptions.MidlineLeft, labelKey);
        var labelSize = label.gameObject.AddComponent<LayoutElement>();
        labelSize.preferredHeight = h * 0.6f;
        return button;
    }
}
