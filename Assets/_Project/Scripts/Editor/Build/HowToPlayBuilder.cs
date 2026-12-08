using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S05 How to play (Home and the in-game Info button): a scrolling list of rule cards, each with a small board drawn
// to show just that rule. Text keys howto.N.title / howto.N.body.
public static class HowToPlayBuilder
{
    private const float CardW = 888, Art = 250, TextX = 292, TextW = 572, Gap = 24;

    public static HowToPlayWindow Build()
    {
        RectTransform root = AddRect("HowToPlayWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<HowToPlayWindow>();
        MenuPopupBuilder.Dim(root).interactable = false; // only the X closes it

        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Center(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 1640));
        TextMeshProUGUI title = AddText("Title", panel.transform, FontRole.Title, 56, T.colors.ink, TextAlignmentOptions.Center, "howto.title");
        Place(title, 20, 40, 920, 76);
        Image underline = AddImage("Underline", panel.transform, T.colors.accent);
        Place(underline, 440, 124, 80, 6);
        Button close = IconButton(panel.transform, "Close", 886, -26, 96, "close");

        ScrollRect scroll = AddScrollView("Rules", panel.transform);
        Place(scroll, 20, 150, 920, 1466);
        var column = scroll.content.GetComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(16, 16, 6, 40);
        column.spacing = Gap;
        AddScrollHint(scroll, T.colors.surface, 90, 56);
        Transform list = scroll.content;

        // 1. One person per row and column: a person, and X's along their row and column.
        MiniBoard.Draw(RuleCard(list, 1, 300), 0, 0, Art, "HHHH", "HHHH", "HHHH", "HHHH")
            .Person(1, 1, "dot").Cross((1, 0), (1, 2), (1, 3), (0, 1), (2, 1), (3, 1));

        // 2. Beside: up, down, left, right; diagonals don't count.
        MiniBoard.Draw(RuleCard(list, 2, 300), 0, 0, Art, "PPP", "PPP", "PPP")
            .Item(1, 1, "plant").Tick((0, 1), (1, 0), (1, 2), (2, 1)).Cross((0, 0), (0, 2), (2, 0), (2, 2));

        // 3. A wall breaks "beside": the cell across the wall is next to the plant but not beside it.
        MiniBoard.Draw(RuleCard(list, 3, 300), 0, 0, Art, "KKB", "KKB", "KKB")
            .Item(1, 1, "plant").Tick((0, 1), (1, 0), (2, 1)).Cross((1, 2));

        // 4. With = same room, not side by side; alone = nobody else in that room.
        MiniBoard.Draw(RuleCard(list, 4, 320), 0, 0, Art, "LLSS", "LLSS", "LLSS", "LLSS")
            .Person(0, 0, "bram").Person(3, 1, "nana").Person(1, 3, "fizz");

        // 5. Furniture: a rug is floor, a chair is a seat, anything else blocks its cell.
        Transform art = RuleCard(list, 5, 400, wideArt: true);
        const float tile = 150, tileGap = 80;
        float x0 = (CardW - 48 - 3 * tile - 2 * tileGap) / 2;
        MiniBoard.Furniture(art, x0, 0, tile, "rug", "dot", true, "howto.floor");
        MiniBoard.Furniture(art, x0 + tile + tileGap, 0, tile, "chair", "bram", true, "howto.seat");
        MiniBoard.Furniture(art, x0 + 2 * (tile + tileGap), 0, tile, "fridge", null, false, "howto.block");

        // 6. The murderer: the only other person in the victim's room.
        MiniBoard.Draw(RuleCard(list, 6, 320), 0, 0, Art, "CCHH", "CCHH", "HHHH", "HHHH")
            .Person(0, 0, "victim").Person(1, 1, "fizz").Person(2, 3, "dot").Person(3, 2, "nana").MurdererTag(1, 1);

        // 7. Above / below / left / right (C22, C23): any row higher up, not only the next one.
        MiniBoard.Draw(RuleCard(list, 7, 320), 0, 0, Art, "HHHH", "HHHH", "HHHH", "HHHH")
            .Person(2, 1, "bram").Tick((0, 0), (0, 2), (0, 3), (1, 0), (1, 2), (1, 3)).Cross((3, 0), (3, 2), (3, 3));

        // 8. Row and column numbers (C17, C18 and the hints): counted from the top-left corner, starting at 1.
        Numbered(RuleCard(list, 8, 300), "dot", 1, 2);

        // 9. Corner of the room (C19, C20) and outer wall (C14): the Kitchen's corners, not its middle cells.
        MiniBoard.Draw(RuleCard(list, 9, 340), 0, 0, Art, "KKKB", "KKKB", "PPPP", "PPPP")
            .Tick((0, 0), (0, 2), (1, 0), (1, 2)).Cross((0, 1), (1, 1));

        // 10. Head counts (C08, C12, C24, C26): the victim is a person too, so this Kitchen has 2 people.
        MiniBoard.Draw(RuleCard(list, 10, 320), 0, 0, Art, "KKBB", "KKBB", "PPPP", "PPPP")
            .Person(0, 0, "victim").Person(1, 1, "dot").Person(2, 3, "bram");

        // 11. Indoors and outdoors (C25): the garden and the pool are outdoors, the kitchen and bedroom are not.
        MiniBoard.Draw(RuleCard(list, 11, 300), 0, 0, Art, "EE44", "EE44", "KKBB", "KKBB")
            .Item(0, 0, "tree").Tick((0, 1), (1, 0), (1, 1), (0, 2), (0, 3), (1, 2), (1, 3))
            .Cross((2, 0), (2, 1), (3, 0), (3, 1), (2, 2), (2, 3), (3, 2), (3, 3));

        // 12. The tools under the board.
        Tools(RuleCard(list, 12, 340)); // taller: the body also explains dragging people on the board

        Wire(window, "_close", close);
        Wire(window, "_scroll", scroll);
        WireWindow(window, UiName.HowToPlay, UiLayer.Popup, group, panel.rectTransform, UiAnimationType.Scale);
        return SavePrefab<HowToPlayWindow>(root.gameObject, "HowToPlayWindow");
    }

    // A rule card: art box on the left (or across the top), title and body on the right (or below). Returns the art box.
    private static Transform RuleCard(Transform list, int n, float height, bool wideArt = false)
    {
        Image card = AddImage("Rule" + n, list, Color.white, T.Ui("card_paper2"));
        card.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        RectTransform art = AddRect("Art", card.transform);
        TextMeshProUGUI title = AddText("Title", card.transform, FontRole.Title, 34, T.colors.ink, TextAlignmentOptions.TopLeft, $"howto.{n}.title");
        title.textWrappingMode = TextWrappingModes.Normal;
        TextMeshProUGUI body = AddText("Body", card.transform, FontRole.Body, 30, T.colors.ink2, TextAlignmentOptions.TopLeft, $"howto.{n}.body");
        body.textWrappingMode = TextWrappingModes.Normal;
        body.richText = true;
        if (wideArt)
        {
            Place(title, 28, 22, CardW - 56, 46);
            AutoSize(title, 26, 34);
            Place(art, 24, 80, CardW - 48, 200);
            Place(body, 28, 292, CardW - 56, height - 304);
            AutoSize(body, 24, 30);
        }
        else
        {
            Place(art, 22, (height - Art) / 2f, Art, Art);
            Place(title, TextX, 22, TextW, 92);
            AutoSize(title, 26, 34);
            Place(body, TextX, 108, TextW, height - 120);
            AutoSize(body, 24, 30);
        }
        return art;
    }

    // A 4x4 board with its row numbers down the left and column numbers along the top, one person on it.
    private static void Numbered(Transform art, string person, int row, int col)
    {
        const float label = 34, size = Art - label;
        MiniBoard board = MiniBoard.Draw(art, label, label, size, "PPPP", "PPPP", "PPPP", "PPPP").Person(row, col, person);
        float pad = (size - board.Cs * 4) / 2f;
        for (int i = 0; i < 4; i++)
        {
            string n = (i + 1).ToString();
            TextMeshProUGUI top = AddText("Col" + n, art, FontRole.BodyBold, 26, T.colors.ink2, TextAlignmentOptions.Center);
            top.text = n;
            Place(top, label + pad + i * board.Cs, 0, board.Cs, label);
            TextMeshProUGUI left = AddText("Row" + n, art, FontRole.BodyBold, 26, T.colors.ink2, TextAlignmentOptions.Center);
            left.text = n;
            Place(left, 0, label + pad + i * board.Cs, label, board.Cs);
        }
    }

    // The four tools as small labelled buttons, two by two.
    private static void Tools(Transform art)
    {
        (string icon, string key, Color color)[] tools =
        {
            ("pin", "game.tool.place", T.colors.ink), ("pencil", "game.tool.pencil", T.colors.ink),
            ("xmark", "game.tool.mark", T.colors.accent), ("eraser", "game.tool.eraser", T.colors.ink),
        };
        for (int i = 0; i < tools.Length; i++)
        {
            Image chip = AddImage("Tool" + i, art, Color.white, T.Ui(i == 0 ? "card_sel" : "card"));
            Place(chip, 0, 2 + i * 62, Art, 52);
            Icon(chip.transform, tools[i].icon, 14, 10, 32, tools[i].color);
            TextMeshProUGUI label = AddText("Label", chip.transform, FontRole.BodyBold, 26, T.colors.ink, TextAlignmentOptions.MidlineLeft, tools[i].key);
            AutoSize(label, 16, 26);
            Place(label, 56, 0, Art - 64, 52);
        }
    }
}
