using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S15 Tutorial: full screen, one page at a time (TutorialWindow). Each page: a title, a picture on a paper card and
// a short text; keys tutorial.N.title / tutorial.N.body. Pictures are drawn with MiniBoardKit, like How to play.
public static class TutorialBuilder
{
    private const float ArtX = 90, ArtY = 520, ArtW = 900, ArtH = 600;

    public static TutorialWindow Build()
    {
        RectTransform root = AddRect("TutorialWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<TutorialWindow>();
        Image bg = AddImage("Bg", root, T.colors.bg);
        bg.raycastTarget = true;
        Stretch(bg.rectTransform);

        Button back = IconButton(root, "Back", 40, 90, 96, "back");
        Button close = IconButton(root, "Close", 944, 90, 96, "close"); // leave on any page
        TextMeshProUGUI header = AddText("Header", root, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.Center, "tutorial.header");
        Place(header, 160, 92, 760, 60);
        TextMeshProUGUI counter = AddText("Counter", root, FontRole.Label, 28, T.colors.muted, TextAlignmentOptions.Center);
        Place(counter, 160, 150, 760, 36);
        Image track = AddImage("Progress", root, T.colors.ink, T.Ui("round_white"));
        Place(track, 290, 196, 500, 24);
        Image trackFace = AddImage("Track", track.transform, T.colors.surface, T.Ui("round_white"));
        Stretch(trackFace.rectTransform, 3, 3, 3, 3);
        Image fill = AddImage("Fill", trackFace.transform, T.colors.ink, T.Ui("round_white"));
        RectTransform f = fill.rectTransform;
        f.anchorMin = Vector2.zero;
        f.anchorMax = new Vector2(1f / 9f, 1f);
        f.offsetMin = f.offsetMax = Vector2.zero;

        RectTransform pageRoot = AddRect("Pages", root);
        Stretch(pageRoot);
        var pages = new Object[9];
        for (int i = 0; i < pages.Length; i++) pages[i] = Page(pageRoot, i + 1);

        Button next = AddButton(root, "Next", 290, 1640, 500, 130, "btn_primary");
        TextMeshProUGUI nextLabel = AddText("Label", next.transform, FontRole.Title, 48, T.colors.surface, TextAlignmentOptions.Center, "tutorial.next");
        AutoSize(nextLabel, 28, 48);
        Stretch(nextLabel.rectTransform, 12, 6, 12, 0);

        WireWindow(window, UiName.Tutorial, UiLayer.Popup, group, null, UiAnimationType.Fade);
        WireArray(window, "_pages", pages);
        Wire(window, "_back", back);
        Wire(window, "_close", close);
        Wire(window, "_next", next);
        Wire(window, "_nextLabel", nextLabel);
        Wire(window, "_counter", counter);
        Wire(window, "_progressFill", f);
        return SavePrefab<TutorialWindow>(root.gameObject, "TutorialWindow");
    }

    private static RectTransform Page(Transform parent, int n)
    {
        RectTransform page = AddRect("Page" + n, parent);
        Stretch(page);
        page.gameObject.AddComponent<CanvasGroup>();
        TextMeshProUGUI title = AddText("Title", page, FontRole.Title, 64, T.colors.ink, TextAlignmentOptions.Center, $"tutorial.{n}.title");
        AutoSize(title, 36, 64);
        Place(title, 60, 400, 960, 96);
        Image card = Card(page, "Art", ArtX, ArtY, ArtW, ArtH, "card");
        TextMeshProUGUI body = AddText("Body", page, FontRole.Body, 38, T.colors.ink2, TextAlignmentOptions.Top, $"tutorial.{n}.body");
        body.textWrappingMode = TextWrappingModes.Normal;
        body.richText = true;
        AutoSize(body, 28, 38);
        Place(body, 90, 1160, 900, 400);
        Art(card.transform, n);
        page.gameObject.SetActive(n == 1);
        return page;
    }

    private static void Art(Transform a, int n)
    {
        switch (n)
        {
            case 1: Suspects(a); break;
            case 2:
                MiniBoard.Draw(a, (ArtW - 520) / 2, 40, 520, "HHHHHH", "HHHHHH", "HHHHHH", "HHHHHH", "HHHHHH", "HHHHHH")
                    .Person(1, 1, "dot")
                    .Cross((1, 0), (1, 2), (1, 3), (1, 4), (1, 5), (0, 1), (2, 1), (3, 1), (4, 1), (5, 1));
                break;
            case 3:
                MiniBoard.Draw(a, (ArtW - 500) / 2, 50, 500, "PPP", "PPP", "PPP")
                    .Item(1, 1, "plant").Tick((0, 1), (1, 0), (1, 2), (2, 1)).Cross((0, 0), (0, 2), (2, 0), (2, 2));
                break;
            case 4:
                MiniBoard.Draw(a, (ArtW - 500) / 2, 50, 500, "KKB", "KKB", "KKB")
                    .Item(1, 1, "plant").Tick((0, 1), (1, 0), (2, 1)).Cross((1, 2));
                break;
            case 5:
                const float s = 220, gap = 60;
                float x0 = (ArtW - 3 * s - 2 * gap) / 2;
                MiniBoard.Furniture(a, x0, 170, s, "rug", "dot", true, "howto.floor", 34);
                MiniBoard.Furniture(a, x0 + s + gap, 170, s, "chair", "bram", true, "howto.seat", 34);
                MiniBoard.Furniture(a, x0 + 2 * (s + gap), 170, s, "fridge", null, false, "howto.block", 34);
                break;
            case 6:
                MiniBoard.Draw(a, (ArtW - 520) / 2, 40, 520, "CCHH", "CCHH", "HHHH", "HHHH")
                    .Person(0, 0, "victim").Person(1, 1, "fizz").Person(2, 3, "dot").Person(3, 2, "nana").MurdererTag(1, 1);
                break;
            case 7: Notebook(a); break;
            case 8: Tools(a); break;
            case 9: Hearts(a); break;
        }
    }

    // Page 1: the suspects' chips with the victim among them, and one clue.
    private static void Suspects(Transform a)
    {
        string[] who = { "bram", "dot", "fizz", "victim", "lou", "otto" };
        const float s = 124, gap = 16;
        float x0 = (ArtW - who.Length * s - (who.Length - 1) * gap) / 2;
        for (int i = 0; i < who.Length; i++)
        {
            bool victim = who[i] == "victim";
            Image chip = Card(a, "Chip" + i, x0 + i * (s + gap), 90, s, s, victim ? "card_sel" : "card");
            Image face = AddImage("Face", chip.transform, Color.white, T.Character(who[i]));
            face.preserveAspect = true;
            Stretch(face.rectTransform, 14, 10, 14, 10);
            if (!victim) continue;
            Image tag = AddImage("VictimTag", a, T.colors.accent, T.Ui("round_white"));
            Place(tag, x0 + i * (s + gap) - 8, 90 + s + 12, s + 16, 34);
            TextMeshProUGUI label = AddText("Label", tag.transform, FontRole.Label, 22, Color.white, TextAlignmentOptions.Center, "game.victim_tag");
            AutoSize(label, 12, 22);
            Stretch(label.rectTransform, 4, 0, 4, 0);
        }
        ClueRow(a, 60, 340, "lou", "tutorial.1.clue", false, false, "plant");
    }

    // Page 7: three clue lines as in the notebook: one plain, one lit up (its person's chip is picked), one crossed out.
    private static void Notebook(Transform a)
    {
        ClueRow(a, 60, 90, "victim", "tutorial.7.row1", false, false);
        ClueRow(a, 60, 230, "dot", "tutorial.7.row2", true, false);
        ClueRow(a, 60, 370, "bram", "tutorial.7.row3", false, true);
    }

    private static void ClueRow(Transform a, float x, float y, string face, string key, bool lit, bool done, string item = null)
    {
        const float w = 780, h = 116;
        Image row = AddImage("Clue", a, lit ? T.colors.sel : T.colors.paper2, T.Ui("round_white"));
        Place(row, x, y, w, h);
        Image f = AddImage("Face", row.transform, Color.white, T.Character(face));
        f.preserveAspect = true;
        Place(f, 20, 16, 84, 84);
        TextMeshProUGUI text = AddText("Text", row.transform, FontRole.Body, 36, T.colors.ink, TextAlignmentOptions.MidlineLeft, key);
        text.richText = true;
        AutoSize(text, 24, 36);
        Place(text, 124, 0, item != null ? 540 : 630, h);
        if (item != null)
        {
            Image icon = AddImage("Item", row.transform, Color.white, T.Item(item));
            icon.preserveAspect = true;
            Place(icon, w - 110, 14, 88, 88);
        }
        if (!done) return;
        row.color = new Color(row.color.r, row.color.g, row.color.b, 0.55f);
        text.color = T.colors.muted;
        Image strike = AddImage("Strike", row.transform, T.colors.ink);
        Place(strike, 120, h / 2 - 2, 420, 4);
    }

    // Page 8: the four tools and what each one leaves on a cell.
    private static void Tools(Transform a)
    {
        (string icon, string key, Color color)[] tools =
        {
            ("pin", "game.tool.place", T.colors.ink), ("pencil", "game.tool.pencil", T.colors.ink),
            ("xmark", "game.tool.mark", T.colors.accent), ("eraser", "game.tool.eraser", T.colors.ink),
        };
        const float w = 196, gap = 12;
        float x0 = (ArtW - 4 * w - 3 * gap) / 2;
        for (int i = 0; i < tools.Length; i++)
        {
            float x = x0 + i * (w + gap);
            Image chip = Card(a, "Tool" + i, x, 160, w, 84, i == 0 ? "card_sel" : "card");
            Icon(chip.transform, tools[i].icon, 14, 24, 36, tools[i].color);
            TextMeshProUGUI label = AddText("Label", chip.transform, FontRole.BodyBold, 30, T.colors.ink, TextAlignmentOptions.MidlineLeft, tools[i].key);
            AutoSize(label, 18, 30);
            Place(label, 58, 0, w - 64, 84);

            const float s = 170;
            Image tile = AddImage("Cell" + i, a, T.colors.ink, T.Ui("round_white"));
            Place(tile, x + (w - s) / 2, 290, s, s);
            Image floor = AddImage("Floor", tile.transform, Color.white, T.Floor("H"));
            Stretch(floor.rectTransform, 5, 5, 5, 5);
            switch (i)
            {
                case 0:
                    Image person = AddImage("Person", tile.transform, Color.white, T.Character("dot"));
                    person.preserveAspect = true;
                    Stretch(person.rectTransform, 22, 18, 22, 10);
                    break;
                case 1:
                    string[] notes = { "bram", "fizz", "nana" };
                    for (int k = 0; k < notes.Length; k++)
                    {
                        Image note = AddImage("Note", tile.transform, Color.white, T.Character(notes[k]));
                        note.preserveAspect = true;
                        Place(note, 12 + k * 50, 14, 48, 48);
                    }
                    break;
                case 2:
                    Image x2 = AddImage("X", tile.transform, T.colors.accent, T.Icon("xmark"));
                    x2.preserveAspect = true;
                    Stretch(x2.rectTransform, 50, 50, 50, 50);
                    break;
            }
        }
    }

    // Page 9: the heart pill as in the header, its refill line and a red -1.
    private static void Hearts(Transform a)
    {
        Image pill = Card(a, "Pill", 250, 200, 400, 160, "card");
        Icon(pill.transform, "heart", 40, 35, 90, T.colors.heart);
        TextMeshProUGUI value = AddText("Value", pill.transform, FontRole.Title, 80, T.colors.ink, TextAlignmentOptions.Center);
        value.richText = true;
        value.text = "9<size=62%><color=#" + ColorUtility.ToHtmlStringRGB(T.colors.muted) + ">/10</color></size>";
        Place(value, 140, 0, 250, 160);
        TextMeshProUGUI refill = AddText("Refill", a, FontRole.Body, 36, T.colors.muted, TextAlignmentOptions.Center, "tutorial.9.refill");
        Place(refill, 150, 380, 600, 50);
        Image minus = AddImage("Minus", a, T.colors.accent, T.Ui("circle_white"));
        Place(minus, 600, 150, 110, 110);
        TextMeshProUGUI minusText = AddText("Text", minus.transform, FontRole.Title, 44, Color.white, TextAlignmentOptions.Center);
        minusText.text = "-1";
        Stretch(minusText.rectTransform, 0, 4, 0, 0);
        minus.rectTransform.localEulerAngles = new Vector3(0f, 0f, -8f);
    }
}
