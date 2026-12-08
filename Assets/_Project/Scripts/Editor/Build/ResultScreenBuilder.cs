using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S09 Failed and S10 Solved: one script, two prefabs.
public static class ResultScreenBuilder
{
    public static CaseResultWindow Build(CellView cell, bool solved)
    {
        string name = solved ? "SolvedWindow" : "FailedWindow";
        RectTransform root = WindowRoot(name, out CanvasGroup group);
        var window = root.gameObject.AddComponent<CaseResultWindow>();

        // The case name (left) and the big title (right) each keep their own column and shrink to fit it, so a long
        // name ("DAILY CHALLENGE", "THỬ THÁCH NGÀY") never runs under the title.
        TextMeshProUGUI caseName = AddText("CaseName", root, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.TopLeft);
        AutoSize(caseName, 24, 44);
        Place(caseName, 60, 60, 420, 60);
        TextMeshProUGUI caseInfo = AddText("CaseInfo", root, FontRole.Label, 28, T.colors.muted, TextAlignmentOptions.TopLeft);
        AutoSize(caseInfo, 18, 28);
        Place(caseInfo, 60, 118, 420, 38);
        TextMeshProUGUI title = AddText("Title", root, FontRole.Title, 120, solved ? T.colors.green : T.colors.accent,
            TextAlignmentOptions.TopRight, solved ? "result.solved" : "result.failed");
        AutoSize(title, 60, 120);
        Place(title, 500, 30, 520, 160);

        // Failed: a "-1 heart / N hearts left" card above the board (S09), so everything below moves down.
        TextMeshProUGUI heartsLeft = null;
        Image card = null;
        if (!solved)
        {
            card = Card(root, "HeartCard", 60, 186, 960, 96, "card");
            Icon(card.transform, "heart", 30, 24, 48, T.colors.heart);
            TextMeshProUGUI lost = AddText("Lost", card.transform, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.MidlineLeft,
                "result.heart_lost");
            AutoSize(lost, 24, 40);
            Place(lost, 100, 0, 420, 96);
            heartsLeft = AddText("Left", card.transform, FontRole.Body, 32, T.colors.muted, TextAlignmentOptions.MidlineRight);
            Place(heartsLeft, 520, 0, 410, 96);
        }
        float boardY = solved ? 220 : 310;
        BoardView board = BoardPrefabBuilder.AddBoard(root, cell, boardY, 900);

        TextMeshProUGUI stamp = null;
        CanvasGroup stampGroup = null;
        if (solved)
        {
            stamp = AddText("Stamp", root, FontRole.Label, 56, T.colors.accent, TextAlignmentOptions.Center,
                "result.case_closed");
            AutoSize(stamp, 28, 56);
            Place(stamp, 560, 1000, 400, 90); // inside the board's bottom-right corner, tilt included
            stamp.rectTransform.localEulerAngles = new Vector3(0f, 0f, 8f);
            stamp.alpha = 0.85f;
            stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
        }

        // Failed: the broken rules scroll, so a long list stays readable instead of shrinking or running under the
        // button. Solved: the XP table.
        ScrollRect bodyScroll = null;
        TextMeshProUGUI body = null;
        XpPanelView xp = null;
        if (solved) xp = BuildXpPanel(root, boardY + 930);
        else
        {
            bodyScroll = AddScrollView("BodyScroll", root);
            Place(bodyScroll, 60, boardY + 930, 960, 1756 - (boardY + 930));
            body = AddText("Body", bodyScroll.content, FontRole.Body, 32, T.colors.ink, TextAlignmentOptions.TopLeft);
            body.textWrappingMode = TextWrappingModes.Normal;
            AddScrollHint(bodyScroll, T.colors.bg, 110, 64);
        }

        Button action = BottomButton(root, "Action", 40, "btn_primary", solved ? "result.continue" : "result.try_again",
            T.colors.surface, out _);
        BurstView burst = AddBurst(root);

        // Popup layer: the game screen underneath stops its timer while this is open.
        WireWindow(window, solved ? UiName.Solved : UiName.Failed, UiLayer.Popup, group, null, UiAnimationType.Fade);
        WireBool(window, "_solved", solved);
        Wire(window, "_caseName", caseName);
        Wire(window, "_caseInfo", caseInfo);
        Wire(window, "_board", board);
        Wire(window, "_body", body);
        Wire(window, "_bodyScroll", bodyScroll);
        Wire(window, "_xp", xp);
        Wire(window, "_action", action);
        Wire(window, "_heartsLeft", heartsLeft);
        Wire(window, "_title", title);
        Wire(window, "_heartCard", card != null ? card.rectTransform : null);
        Wire(window, "_stamp", stamp != null ? stamp.rectTransform : null);
        Wire(window, "_stampGroup", stampGroup);
        Wire(window, "_burst", burst);
        return SavePrefab<CaseResultWindow>(root.gameObject, name);
    }

    // S10 XP table (Skin A "S10 Solved"): three rows with an icon, a rule, the total, and the rank bar.
    private static XpPanelView BuildXpPanel(RectTransform root, float top)
    {
        RectTransform panel = AddRect("XpPanel", root);
        Place(panel, 60, top, 960, 470);
        var view = panel.gameObject.AddComponent<XpPanelView>();

        string[] icons = { "star", "clock", "badge" };
        var rows = new Object[3];
        var labels = new Object[3];
        var values = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            RectTransform row = AddRect("Row" + i, panel);
            Place(row, 0, i * 66, 960, 60);
            CenterPivot(row);
            Icon(row, icons[i], 0, 8, 44, T.colors.ink);
            TextMeshProUGUI label = AddText("Label", row, FontRole.Body, 34, T.colors.ink, TextAlignmentOptions.MidlineLeft);
            AutoSize(label, 20, 34);
            Place(label, 64, 0, 560, 60);
            TextMeshProUGUI value = AddText("Value", row, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.MidlineRight);
            Place(value, 640, 0, 320, 60);
            rows[i] = row;
            labels[i] = label;
            values[i] = value;
        }
        Image rule = AddImage("Rule", panel, T.colors.ink);
        Place(rule, 0, 214, 960, 4);
        TextMeshProUGUI total = AddText("Total", panel, FontRole.Title, 84, T.colors.ink, TextAlignmentOptions.TopRight);
        Place(total, 360, 232, 600, 100);

        // Rank bar: ink outline, paper track, yellow fill that grows from the left, the rank and XP on top.
        Image outline = AddImage("RankBar", panel, T.colors.ink, T.Ui("round_white"));
        Place(outline, 0, 360, 960, 64);
        Image track = AddImage("Track", outline.transform, T.colors.paper2, T.Ui("round_white"));
        Stretch(track.rectTransform, 3, 3, 3, 3);
        Image fill = AddImage("Fill", track.transform, T.colors.sel, T.Ui("round_white"));
        RectTransform f = fill.rectTransform;
        f.anchorMin = Vector2.zero;
        f.anchorMax = new Vector2(0.5f, 1f);
        f.offsetMin = f.offsetMax = Vector2.zero;
        TextMeshProUGUI barLabel = AddText("Label", outline.transform, FontRole.BodyBold, 26, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(barLabel, 16, 26);
        Stretch(barLabel.rectTransform, 20, 2, 20, 0);

        WireArray(view, "_rows", rows);
        WireArray(view, "_labels", labels);
        WireArray(view, "_values", values);
        Wire(view, "_total", total);
        Wire(view, "_barFill", f);
        Wire(view, "_barLabel", barLabel);
        return view;
    }
}
