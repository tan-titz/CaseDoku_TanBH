using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// Prefabs and pieces of the board area: cell, board frame, character chip, clue notebook line.
public static class BoardPrefabBuilder
{
    // Nominal 156 px cell; children use fractional anchors so any board size works.
    public static CellView BuildCell()
    {
        RectTransform root = AddRect("CellView", null);
        root.sizeDelta = new Vector2(156f, 156f);
        var view = root.gameObject.AddComponent<CellView>();

        Image floor = AddImage("Floor", root, Color.white);
        floor.raycastTarget = true; // taps
        Frac(floor, 0f, 0f, 1f, 1f);
        // Drop target while a chip is dragged over the board: yellow wash with an ink frame, under the furniture.
        Color wash = T.colors.sel;
        wash.a = 0.5f;
        Image hover = AddImage("Hover", root, wash);
        Frac(hover, 0f, 0f, 1f, 1f);
        Image hoverFrame = AddImage("Frame", hover.transform, T.colors.ink, T.Ui("frame_white"));
        Frac(hoverFrame, 0.04f, 0.04f, 0.92f, 0.92f);
        hover.gameObject.SetActive(false);
        Image rug = AddImage("Rug", root, Color.white);
        rug.preserveAspect = true;
        Frac(rug, 0.04f, 0.04f, 0.92f, 0.92f);
        Image item = AddImage("Item", root, Color.white);
        item.preserveAspect = true;
        Frac(item, 0.16f, 0.27f, 0.68f, 0.68f);
        Image mark = AddImage("Mark", root, Color.white, T.Icon("xmark"));
        Frac(mark, 0.3f, 0.33f, 0.4f, 0.4f);

        var notes = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            Image slot = AddImage("Note" + i, root, T.colors.surface, T.Ui("circle_white"));
            Frac(slot, 0.1f + i % 2 * 0.42f, 0.1f + i / 2 * 0.42f, 0.36f, 0.36f);
            notes[i] = AddImage("Face", slot.transform, Color.white);
            notes[i].preserveAspect = true;
            Frac(notes[i], 0.05f, 0.05f, 0.9f, 0.9f);
        }
        TextMeshProUGUI more = AddText("MoreNotes", root, FontRole.BodyBold, 24, T.colors.ink, TextAlignmentOptions.BottomRight);
        Frac(more, 0.5f, 0.74f, 0.46f, 0.24f);

        Image person = AddImage("Person", root, Color.white);
        person.preserveAspect = true;
        Frac(person, 0.16f, 0.06f, 0.68f, 0.68f);

        // Name tag under the portrait: height follows the cell, width follows the name.
        Image tag = AddImage("PersonTag", root, Color.white, T.Ui("tag"));
        tag.rectTransform.anchorMin = new Vector2(0.5f, 0.06f);
        tag.rectTransform.anchorMax = new Vector2(0.5f, 0.26f);
        tag.rectTransform.sizeDelta = new Vector2(60f, 0f);
        FitWidth(tag.gameObject, 6);
        TextMeshProUGUI name = AddText("Name", tag.transform, FontRole.BodyBold, 21, T.colors.surface, TextAlignmentOptions.Center);

        Image murderer = AddImage("MurdererTag", root, T.colors.accent, T.Ui("round_white"));
        Frac(murderer, 0.08f, 0f, 0.84f, 0.17f);
        TextMeshProUGUI murdererText = AddText("Label", murderer.transform, FontRole.Label, 16, Color.white,
            TextAlignmentOptions.Center, "result.murderer_tag");
        AutoSize(murdererText, 10, 22);
        Stretch(murdererText.rectTransform, 4, 1, 4, 1);

        // Room name: top-left corner, clear of the wall line. BoardView moves it to its label layer and places it.
        // Slab bold in the room's own casing reads better on a phone than the spaced mono capitals.
        Image roomTag = AddImage("RoomTag", root, Color.white, T.Ui("tag"));
        RectTransform rt = roomTag.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(6f, -6f);
        FitWidth(roomTag.gameObject, 10, fitHeight: true);
        var roomGroup = roomTag.gameObject.AddComponent<CanvasGroup>();
        TextMeshProUGUI room = AddText("Name", roomTag.transform, FontRole.BodyBold, 26, T.colors.surface, TextAlignmentOptions.Center);

        Wire(view, "_floor", floor);
        Wire(view, "_hover", hover.gameObject);
        Wire(view, "_hoverFrame", hoverFrame);
        Wire(view, "_rug", rug);
        Wire(view, "_item", item);
        Wire(view, "_mark", mark);
        WireArray(view, "_notes", notes);
        Wire(view, "_moreNotes", more);
        Wire(view, "_person", person);
        Wire(view, "_personTag", tag.gameObject);
        Wire(view, "_personName", name);
        Wire(view, "_murdererTag", murderer.gameObject);
        Wire(view, "_roomTag", roomTag.gameObject);
        Wire(view, "_roomName", room);
        Wire(view, "_roomGroup", roomGroup);
        return SavePrefab<CellView>(root.gameObject, "CellView");
    }

    // Ink frame plus a cell root. Not a prefab: each window gets its own copy wired to the cell prefab.
    public static BoardView AddBoard(Transform parent, CellView cell, float y, float size)
    {
        RectTransform root = AddRect("Board", parent);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
        root.sizeDelta = new Vector2(size, size);
        root.anchoredPosition = new Vector2(0f, -y);
        var board = root.gameObject.AddComponent<BoardView>();

        Image frame = AddImage("Frame", root, T.colors.ink, T.Ui("round_white"));
        Stretch(frame.rectTransform);
        RectTransform cells = AddRect("Cells", root);
        Stretch(cells);

        Wire(board, "_cellPrefab", cell);
        Wire(board, "_cellRoot", cells);
        Wire(board, "_frame", frame);
        return board;
    }

    public static ChipView BuildChip()
    {
        // Clear root: the layout slot and the tap area. The card (Body) lifts out of it when selected.
        Image root = AddImage("ChipView", null, Color.clear);
        root.rectTransform.sizeDelta = new Vector2(150f, 164f);
        Button button = MakeButton(root);
        var view = root.gameObject.AddComponent<ChipView>();
        Image body = AddImage("Body", root.transform, Color.white, T.Ui("card"));
        Stretch(body.rectTransform);

        RectTransform content = AddRect("Content", body.transform);
        Stretch(content);
        var group = content.gameObject.AddComponent<CanvasGroup>();
        Image portrait = AddImage("Portrait", content, Color.white);
        portrait.preserveAspect = true;
        Frac(portrait, 0.12f, 0.05f, 0.76f, 0.6f);
        TextMeshProUGUI name = AddText("Name", content, FontRole.BodyBold, 28, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(name, 16, 28);
        Frac(name, 0.08f, 0.66f, 0.84f, 0.24f); // clear of the card border on the narrow 7-chip row

        Image victim = AddImage("VictimTag", body.transform, T.colors.accent, T.Ui("round_white"));
        Center(victim.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(104f, 30f));
        TextMeshProUGUI victimText = AddText("Label", victim.transform, FontRole.Label, 16, Color.white,
            TextAlignmentOptions.Center, "game.victim_tag");
        AutoSize(victimText, 10, 20);
        Stretch(victimText.rectTransform, 4, 0, 4, 0);

        Image check = AddImage("Check", body.transform, T.colors.ink, T.Ui("circle_white"));
        Center(check.rectTransform, new Vector2(1f, 1f), new Vector2(-22f, -14f), new Vector2(40f, 40f)); // low enough that a lifted chip clears the tool row
        Image tick = AddImage("Icon", check.transform, Color.white, T.Icon("check"));
        Stretch(tick.rectTransform, 8, 8, 8, 8);

        Wire(view, "_button", button);
        Wire(view, "_body", body.rectTransform);
        Wire(view, "_background", body);
        Wire(view, "_content", group);
        Wire(view, "_portrait", portrait);
        Wire(view, "_name", name);
        Wire(view, "_victimTag", victim.gameObject);
        Wire(view, "_check", check.gameObject);
        return SavePrefab<ChipView>(root.gameObject, "ChipView");
    }

    // A revealed hint above the board: paper chip, bulb, the fact. Width is set per sentence by HintChipView.
    public static HintChipView BuildHintChip()
    {
        Image root = AddImage("HintChipView", null, Color.white, T.Ui("card_flat"));
        root.rectTransform.sizeDelta = new Vector2(400f, HintChipView.Height);
        var view = root.gameObject.AddComponent<HintChipView>();
        Icon(root.transform, "bulb", 16, 13, 34, T.colors.bulb);
        TextMeshProUGUI text = AddText("Text", root.transform, FontRole.Body, 31, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        text.richText = true;
        text.fontSizeMin = 20; // used only when a long fact has to shrink to the strip's width
        text.fontSizeMax = 31;
        Stretch(text.rectTransform, 58, 4, 20, 0);
        Wire(view, "_text", text);
        return SavePrefab<HintChipView>(root.gameObject, "HintChipView");
    }

    public static ClueRowView BuildClueRow()
    {
        // S04-T notebook (2026-11-05): 84 px lines, 36 px text, each face on a paper disc left of the red margin.
        RectTransform root = AddRect("ClueRowView", null);
        root.sizeDelta = new Vector2(928f, ClueRowView.MinHeight);
        var view = root.gameObject.AddComponent<ClueRowView>();
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var layout = root.gameObject.AddComponent<LayoutElement>();
        layout.preferredHeight = ClueRowView.MinHeight;

        Color sel = T.colors.sel;
        sel.a = 0.45f;
        Image highlight = AddImage("Highlight", root, sel, T.Ui("round_white"));
        Stretch(highlight.rectTransform, 0, 2, 0, 2);

        Color blue = T.colors.blue;
        blue.a = 0.6f;
        Image rule = AddImage("Rule", root, blue);
        rule.rectTransform.anchorMin = new Vector2(0f, 0f);
        rule.rectTransform.anchorMax = new Vector2(1f, 0f);
        rule.rectTransform.pivot = new Vector2(0.5f, 0f);
        rule.rectTransform.sizeDelta = new Vector2(0f, 2f);

        // Faces sit on paper discs centred on the row's height; ClueRowView spreads them by how many the clue names.
        var faces = new Image[2];
        for (int i = 0; i < faces.Length; i++)
        {
            Image disc = AddImage("Face" + i, root, T.colors.paper2, T.Ui("circle_white"));
            RectTransform d = disc.rectTransform;
            d.anchorMin = d.anchorMax = new Vector2(0f, 0.5f);
            d.pivot = new Vector2(0.5f, 0.5f); // centred so a finished clue's faces squash in place
            d.sizeDelta = new Vector2(62f, 62f);
            Image ring = AddImage("Ring", disc.transform, T.colors.line, T.Ui("ring_white"));
            Stretch(ring.rectTransform);
            faces[i] = AddImage("Face", disc.transform, Color.white);
            faces[i].preserveAspect = true;
            Stretch(faces[i].rectTransform, 3, 3, 3, 3);
        }

        TextMeshProUGUI text = AddText("Text", root, FontRole.Body, 36, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        text.textWrappingMode = TextWrappingModes.Normal;
        text.richText = true;
        Stretch(text.rectTransform, ClueRowView.TextLeft, 4, 16, 4);

        Wire(view, "_highlight", highlight);
        WireArray(view, "_faces", faces);
        Wire(view, "_text", text);
        Wire(view, "_group", group);
        Wire(view, "_layout", layout);
        return SavePrefab<ClueRowView>(root.gameObject, "ClueRowView");
    }
}
