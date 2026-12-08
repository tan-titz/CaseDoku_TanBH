using CaseDoku.Core;
using System.Collections.Generic;
using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// The menu shell (UiName.Main): S01 Home, S02/S03 inside the Story tab, S13 Daily, S12 Stats, S11 Shop (ShopPageBuilder), bottom bar.
public static class MainWindowBuilder
{
    private const float BarHeight = 180f;

    public static MainWindow Build()
    {
        StoryCardView storyCard = BuildStoryCard();
        CaseTileView caseTile = BuildCaseTile();

        RectTransform root = WindowRoot("MainWindow", out CanvasGroup group);
        var window = root.gameObject.AddComponent<MainWindow>();

        // Pages fill the screen above the bottom bar, in tab order: Stats, Story, Home, Daily, Shop.
        RectTransform stats = Page(root, "StatsPage", out CanvasGroup statsGroup);
        RectTransform story = Page(root, "StoryPage", out CanvasGroup storyGroup);
        RectTransform home = Page(root, "HomePage", out CanvasGroup homeGroup);
        RectTransform daily = Page(root, "DailyPage", out CanvasGroup dailyGroup);
        RectTransform shop = Page(root, "ShopPage", out CanvasGroup shopGroup);

        HomePage homePage = BuildHome(home);
        StoryPage storyPage = BuildStory(story, storyCard, caseTile);
        DailyPage dailyPage = BuildDaily(daily);
        StatsPage statsPage = BuildStats(stats);
        ShopPage shopPage = ShopPageBuilder.Build(shop);

        NavBar nav = BuildNavBar(root, new[] { stats, story, home, daily, shop },
            new[] { statsGroup, storyGroup, homeGroup, dailyGroup, shopGroup });

        BurstView burst = AddBurst(root); // over the pages and the bottom bar
        Wire(dailyPage, "_burst", burst);

        WireWindow(window, UiName.Main, UiLayer.Window, group, null, UiAnimationType.Fade);
        Wire(window, "_nav", nav);
        Wire(window, "_home", homePage);
        Wire(window, "_story", storyPage);
        Wire(window, "_daily", dailyPage);
        Wire(window, "_stats", statsPage);
        Wire(window, "_shop", shopPage);
        return SavePrefab<MainWindow>(root.gameObject, "MainWindow");
    }

    private static RectTransform Page(Transform parent, string name, out CanvasGroup group)
    {
        RectTransform page = AddRect(name, parent);
        Stretch(page, 0, BarHeight, 0, 0);
        group = page.gameObject.AddComponent<CanvasGroup>();
        return page;
    }

    // ── S01 Home ──

    private static HomePage BuildHome(RectTransform page)
    {
        var view = page.gameObject.AddComponent<HomePage>();
        HeaderView header = Header(page, back: false, hints: true);

        TextMeshProUGUI logo = AddText("Logo", page, FontRole.Title, 116, T.colors.ink, TextAlignmentOptions.Center);
        logo.text = "CASEDOKU";
        Place(logo, 0, 236, 1080, 130);
        TextMeshProUGUI tagline = AddText("Tagline", page, FontRole.Label, 28, T.colors.ink2, TextAlignmentOptions.Center, "home.tagline");
        tagline.characterSpacing = 8;
        Place(tagline, 0, 360, 1080, 40);

        // The case file: manila folder, tab, paper sheet with paperclip-free contents.
        RectTransform dossier = AddRect("Dossier", page);
        Place(dossier, 176, 418, 728, 840);
        Image tab = AddImage("Tab", dossier, T.colors.folderDk, T.Ui("round_white"));
        Place(tab, 0, 0, 320, 70);
        TextMeshProUGUI fileTab = AddText("FileTab", tab.transform, FontRole.Label, 28, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        Place(fileTab, 24, 0, 290, 52); // centred on the part of the tab above the folder
        Image folder = AddImage("Folder", dossier, T.colors.folder, T.Ui("round_white"));
        Place(folder, 0, 52, 728, 788);
        Image paper = AddImage("Paper", dossier, Color.white, T.Ui("card_flat"));
        Place(paper, 20, 72, 688, 744);
        Transform p = paper.transform;

        Image cover = AddImage("Cover", p, Color.white);
        cover.preserveAspect = true;
        Place(cover, 30, 36, 230, 230);
        TextMeshProUGUI storyName = AddText("StoryName", p, FontRole.Title, 50, T.colors.ink, TextAlignmentOptions.TopLeft);
        AutoSize(storyName, 28, 50);
        Place(storyName, 286, 40, 380, 64);
        TextMeshProUGUI meta = AddText("Meta", p, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.TopLeft);
        Place(meta, 286, 110, 380, 40);
        Stamp(p, "Unsolved", 290, 170, 230, 64, "home.unsolved", T.colors.accent, 6f);

        TextMeshProUGUI teaser = AddText("Teaser", p, FontRole.Body, 35, T.colors.ink, TextAlignmentOptions.TopLeft);
        teaser.textWrappingMode = TextWrappingModes.Normal;
        AutoSize(teaser, 28, 35); // three lines at most
        Place(teaser, 30, 300, 628, 130);

        TextMeshProUGUI suspectsLabel = AddText("SuspectsLabel", p, FontRole.Label, 28, T.colors.muted, TextAlignmentOptions.MidlineLeft, "home.suspects");
        suspectsLabel.characterSpacing = 6;
        Place(suspectsLabel, 30, 442, 400, 36);
        var suspects = new Object[6];
        for (int i = 0; i < suspects.Length; i++)
        {
            Image slot = AddImage("Suspect" + i, p, T.colors.paper2, T.Ui("circle_white"));
            Place(slot, 30 + i * 106, 488, 96, 96);
            Image face = AddImage("Face", slot.transform, Color.white);
            face.preserveAspect = true;
            Stretch(face.rectTransform, 6, 6, 6, 6);
            suspects[i] = face;
        }

        Button open = AddButton(p, "OpenCase", 30, 612, 628, 100, "btn_primary");
        TextMeshProUGUI openLabel = AddText("Label", open.transform, FontRole.Title, 40, T.colors.surface, TextAlignmentOptions.Center, "home.open_case");
        Stretch(openLabel.rectTransform, 0, 6, 0, 0);

        TextMeshProUGUI allSolved = AddText("AllSolved", page, FontRole.Body, 34, T.colors.muted, TextAlignmentOptions.Center, "home.all_solved");
        allSolved.textWrappingMode = TextWrappingModes.Normal;
        Place(allSolved, 160, 700, 720, 200); // clear of the How to play button on the right

        Button collection = RoundButton(page, "Collection", 986, 630, 96, "cards", "home.collection");
        RectTransform noAdsRoot = AddRect("NoAds", page); // button and caption hide together once bought
        Stretch(noAdsRoot);
        Button noAdsButton = RoundButton(noAdsRoot, "Button", 94, 790, 96, "noads", "home.no_ads");
        ProductButton noAds = ShopPageBuilder.Product(noAdsRoot.gameObject, ShopCatalog.RemoveAdsId, noAdsButton, null, dim: false);
        Button howToPlay = RoundButton(page, "HowToPlay", 986, 790, 96, "question", "home.how_to_play");
        DailyCardView dailyCard = BuildDailyCard(page);

        Wire(view, "_header", header);
        Wire(view, "_dossier", dossier.gameObject);
        Wire(view, "_fileTab", fileTab);
        Wire(view, "_cover", cover);
        Wire(view, "_storyName", storyName);
        Wire(view, "_meta", meta);
        Wire(view, "_teaser", teaser);
        WireArray(view, "_suspects", suspects);
        Wire(view, "_open", open);
        Wire(view, "_allSolved", allSolved);
        Wire(view, "_howToPlay", howToPlay);
        Wire(view, "_collection", collection);
        Wire(view, "_noAds", noAds);
        Wire(view, "_daily", dailyCard);
        return view;
    }

    // The Daily card under the case file (S01, and frame "S01 Thẻ Daily khi đã xong" for the played state).
    private static DailyCardView BuildDailyCard(RectTransform page)
    {
        Image card = Card(page, "DailyCard", 60, 1290, 960, 300, "card");
        Transform c = card.transform;
        var view = card.gameObject.AddComponent<DailyCardView>();
        TextMeshProUGUI title = AddText("Title", c, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.MidlineLeft, "daily.title");
        AutoSize(title, 28, 44);
        Place(title, 36, 26, 620, 60);

        RectTransform todo = AddRect("Todo", c);
        Stretch(todo);
        TextMeshProUGUI today = AddText("Today", todo, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.MidlineLeft);
        AutoSize(today, 20, 30);
        Place(today, 36, 90, 620, 40);
        var ticks = new Object[7];
        for (int i = 0; i < ticks.Length; i++)
        {
            Image dot = AddImage("Dot" + i, todo, T.colors.surface, T.Ui("circle_white"));
            Place(dot, 36 + i * 70, 146, 56, 56);
            Image ring = AddImage("Ring", dot.transform, T.colors.ink, T.Ui("ring_white"));
            Stretch(ring.rectTransform);
            Image tick = AddImage("Tick", dot.transform, T.colors.ink, T.Ui("circle_white"));
            Stretch(tick.rectTransform);
            Icon(tick.transform, "check", 12, 12, 32, T.colors.surface);
            ticks[i] = tick.gameObject;
        }
        TextMeshProUGUI streakLine = AddText("StreakLine", todo, FontRole.BodyBold, 30, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        AutoSize(streakLine, 20, 30);
        Place(streakLine, 36, 222, 600, 36);
        Button play = AddButton(todo, "Play", 680, 124, 240, 110, "btn_primary");
        TextMeshProUGUI playLabel = AddText("Label", play.transform, FontRole.Title, 44, T.colors.surface, TextAlignmentOptions.Center, "daily.play");
        AutoSize(playLabel, 24, 44);
        Stretch(playLabel.rectTransform, 8, 6, 8, 0);

        RectTransform done = AddRect("Done", c);
        Stretch(done);
        TextMeshProUGUI nextIn = AddText("NextIn", done, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.MidlineLeft);
        AutoSize(nextIn, 20, 30);
        Place(nextIn, 36, 90, 880, 40);
        Image streakCircle = AddImage("StreakCircle", done, T.colors.ink, T.Ui("circle_white"));
        Place(streakCircle, 36, 146, 120, 120);
        TextMeshProUGUI streak = AddText("Streak", streakCircle.transform, FontRole.Title, 60, T.colors.surface, TextAlignmentOptions.Center);
        AutoSize(streak, 30, 60);
        Stretch(streak.rectTransform, 8, 6, 8, 0);
        TextMeshProUGUI streakWord = AddText("StreakWord", done, FontRole.Title, 52, T.colors.ink, TextAlignmentOptions.MidlineLeft, "daily.day_streak");
        AutoSize(streakWord, 28, 52);
        Place(streakWord, 184, 156, 420, 100);
        Stamp(done, "DoneStamp", 660, 166, 220, 80, "daily.done", T.colors.green, 6f);

        Wire(view, "_todo", todo.gameObject);
        Wire(view, "_today", today);
        WireArray(view, "_ticks", ticks);
        Wire(view, "_streakLine", streakLine);
        Wire(view, "_play", play);
        Wire(view, "_done", done.gameObject);
        Wire(view, "_nextIn", nextIn);
        Wire(view, "_streak", streak);
        return view;
    }

    // ── S13 Daily tab ──

    private static DailyPage BuildDaily(RectTransform page)
    {
        var view = page.gameObject.AddComponent<DailyPage>();
        HeaderView header = Header(page, back: false, hints: true);
        TextMeshProUGUI title = AddText("Title", page, FontRole.Title, 76, T.colors.ink, TextAlignmentOptions.Center, "daily.title");
        AutoSize(title, 40, 76);
        Place(title, 40, 230, 1000, 110);

        Image card = Card(page, "TodayCard", 60, 352, 960, 290, "card");
        Transform c = card.transform;
        TextMeshProUGUI date = AddText("Date", c, FontRole.BodyItalic, 30, T.colors.muted, TextAlignmentOptions.MidlineLeft);
        Place(date, 40, 26, 880, 44);
        TextMeshProUGUI today = AddText("Today", c, FontRole.Title, 52, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        AutoSize(today, 30, 52);
        Place(today, 40, 74, 880, 70);
        Button play = AddButton(c, "Play", 40, 160, 880, 106, "btn_primary");
        Icon(play.transform, "play", 318, 30, 46, T.colors.sel);
        TextMeshProUGUI playLabel = AddText("Label", play.transform, FontRole.Title, 48, T.colors.surface, TextAlignmentOptions.MidlineLeft, "daily.play");
        AutoSize(playLabel, 24, 48);
        Place(playLabel, 382, 0, 440, 106);
        RectTransform doneRow = AddRect("DoneRow", c);
        Place(doneRow, 40, 160, 880, 106);
        TextMeshProUGUI nextIn = AddText("NextIn", doneRow, FontRole.Body, 32, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        AutoSize(nextIn, 20, 32);
        Place(nextIn, 0, 0, 600, 106);
        Image doneStamp = Stamp(doneRow, "DoneStamp", 640, 14, 220, 80, "daily.done", T.colors.green, 6f);
        CenterPivot(doneStamp.rectTransform);

        TextMeshProUGUI streakTitle = AddText("StreakTitle", page, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.MidlineLeft, "daily.streak");
        AutoSize(streakTitle, 26, 44);
        Place(streakTitle, 60, 680, 900, 60);
        var checks = new Object[7];
        var circles = new Object[7];
        var todayTags = new Object[7];
        var dayLabels = new Object[7];
        var rewards = new Object[7];
        for (int i = 0; i < 7; i++)
        {
            bool last = i == 6;
            Image tile = Card(page, "Day" + i, 60 + i * 139, 756, 126, 196, "card");
            CenterPivot(tile.rectTransform); // pops in place
            Transform t = tile.transform;
            TextMeshProUGUI dayLabel = AddText("DayLabel", t, FontRole.Label, 26, T.colors.ink, TextAlignmentOptions.Center);
            AutoSize(dayLabel, 18, 26);
            Place(dayLabel, 4, 10, 118, 34);
            Image circle = AddImage("Circle", t, T.colors.paper2, T.Ui("circle_white"));
            Place(circle, 21, 48, 84, 84);
            Image ring = AddImage("Ring", circle.transform, T.colors.ink, T.Ui("ring_white"));
            Stretch(ring.rectTransform);
            Icon(circle.transform, last ? "infinity" : "bulb", 19, 19, 46, last ? T.colors.surface : T.colors.bulb);
            TextMeshProUGUI reward = AddText("Reward", t, FontRole.Title, 32, T.colors.ink, TextAlignmentOptions.Center);
            AutoSize(reward, 18, 32);
            Place(reward, 6, 138, 114, 46);
            Image check = AddImage("Check", t, T.colors.green, T.Ui("circle_white"));
            Place(check, 92, -16, 46, 46);
            CenterPivot(check.rectTransform);
            Icon(check.transform, "check", 9, 9, 28, Color.white);
            Image tag = AddImage("TodayTag", t, Color.white, T.Ui("tag"));
            Place(tag, 3, 182, 120, 38);
            TextMeshProUGUI tagLabel = AddText("Label", tag.transform, FontRole.Label, 16, T.colors.surface, TextAlignmentOptions.Center, "daily.today_tag");
            AutoSize(tagLabel, 14, 22);
            Stretch(tagLabel.rectTransform, 4, 0, 4, 0);
            checks[i] = check.gameObject;
            circles[i] = circle;
            todayTags[i] = tag.gameObject;
            dayLabels[i] = dayLabel;
            rewards[i] = reward;
        }

        // Leaderboard: Everyone only. Rows are filled from AppServices.Leaderboard (offline: the player's own time).
        Image everyone = Card(page, "Everyone", 60, 1010, 960, 70, "card");
        TextMeshProUGUI everyoneLabel = AddText("Label", everyone.transform, FontRole.BodyBold, 30, T.colors.ink, TextAlignmentOptions.Center, "daily.everyone");
        Stretch(everyoneLabel.rectTransform, 0, 6, 0, 0);
        Image board = Card(page, "Leaderboard", 60, 1110, 960, 420, "card");
        LeaderboardView boardView = BuildLeaderboard(board.transform);

        Wire(view, "_header", header);
        Wire(view, "_date", date);
        Wire(view, "_today", today);
        Wire(view, "_play", play);
        Wire(view, "_doneRow", doneRow.gameObject);
        Wire(view, "_nextIn", nextIn);
        Wire(view, "_doneStamp", doneStamp.rectTransform);
        WireArray(view, "_checks", checks);
        WireArray(view, "_circles", circles);
        WireArray(view, "_todayTags", todayTags);
        WireArray(view, "_dayLabels", dayLabels);
        WireArray(view, "_rewards", rewards);
        Wire(view, "_board", boardView);
        return view;
    }

    // Five rows (rank, name, time) and a status line; LeaderboardView hides the rows it has nothing for.
    private static LeaderboardView BuildLeaderboard(Transform card)
    {
        var view = card.gameObject.AddComponent<LeaderboardView>();
        TextMeshProUGUI head = AddText("Heading", card, FontRole.Label, 24, T.colors.muted, TextAlignmentOptions.MidlineLeft, "daily.board_heading");
        head.characterSpacing = 4;
        Place(head, 40, 16, 880, 36);
        const int rows = 5;
        var rowObjects = new UnityEngine.Object[rows];
        var backs = new UnityEngine.Object[rows];
        var ranks = new UnityEngine.Object[rows];
        var names = new UnityEngine.Object[rows];
        var times = new UnityEngine.Object[rows];
        for (int i = 0; i < rows; i++)
        {
            Image row = AddImage("Row" + (i + 1), card, T.colors.paper2, T.Ui("round_white"));
            Place(row, 30, 58 + i * 56, 900, 50);
            TextMeshProUGUI rank = AddText("Rank", row.transform, FontRole.Title, 30, T.colors.ink, TextAlignmentOptions.Center);
            Place(rank, 10, 0, 70, 50);
            TextMeshProUGUI name = AddText("Name", row.transform, FontRole.BodyBold, 30, T.colors.ink, TextAlignmentOptions.MidlineLeft);
            AutoSize(name, 18, 30);
            Place(name, 96, 0, 560, 50);
            TextMeshProUGUI time = AddText("Time", row.transform, FontRole.Title, 30, T.colors.ink, TextAlignmentOptions.MidlineRight);
            Place(time, 670, 0, 200, 50);
            rowObjects[i] = row.gameObject;
            backs[i] = row;
            ranks[i] = rank;
            names[i] = name;
            times[i] = time;
        }
        TextMeshProUGUI status = AddText("Status", card, FontRole.Body, 26, T.colors.muted, TextAlignmentOptions.Center);
        status.textWrappingMode = TextWrappingModes.Normal;
        AutoSize(status, 18, 26);
        Place(status, 40, 340, 880, 64);
        WireArray(view, "_rows", rowObjects);
        WireArray(view, "_rowBacks", backs);
        WireArray(view, "_ranks", ranks);
        WireArray(view, "_names", names);
        WireArray(view, "_times", times);
        Wire(view, "_status", status);
        return view;
    }

    // ── S02 / S03 Story tab ──

    private static StoryPage BuildStory(RectTransform page, StoryCardView storyCard, CaseTileView caseTile)
    {
        var view = page.gameObject.AddComponent<StoryPage>();

        // S02 list
        RectTransform list = AddRect("StoryList", page);
        Stretch(list);
        HeaderView listHeader = Header(list, back: false, hints: false);
        ScrollRect scroll = AddScrollView("Stories", list);
        Stretch((RectTransform)scroll.transform, 0, 0, 0, 220);
        var column = scroll.content.GetComponent<VerticalLayoutGroup>();
        column.spacing = 36;
        column.padding = new RectOffset(0, 0, 10, 130); // the raised Story tab sticks up over the list's bottom

        // S03 case select
        RectTransform cases = AddRect("CaseSelect", page);
        Stretch(cases);
        HeaderView caseHeader = Header(cases, back: true, hints: false);
        Image box = Card(cases, "StoryBox", 60, 226, 960, 300, "card");
        TextMeshProUGUI storyName = AddText("StoryName", box.transform, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.TopLeft);
        AutoSize(storyName, 26, 44);
        Place(storyName, 32, 26, 460, 56);
        Image cover = AddImage("Cover", box.transform, Color.white);
        cover.preserveAspect = true;
        Place(cover, 32, 96, 420, 180);
        var difficulty = new List<Object>();
        string[] keys = { "difficulty.easy", "difficulty.medium", "difficulty.hard" };
        for (int i = 0; i < 3; i++)
        {
            Button b = AddButton(box.transform, "Difficulty" + i, 500, 28 + i * 86, 428, 66, "card");
            TextMeshProUGUI label = AddText("Label", b.transform, FontRole.BodyBold, 30, T.colors.ink, TextAlignmentOptions.Center, keys[i]);
            Stretch(label.rectTransform, 0, 6, 0, 0);
            difficulty.Add(b);
        }

        RectTransform tiles = AddRect("Tiles", cases);
        Place(tiles, 60, 580, 960, 900);
        var grid = tiles.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(150, 150);
        grid.spacing = new Vector2(86, 70);
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        TextMeshProUGUI noCases = AddText("NoCases", cases, FontRole.Body, 34, T.colors.muted, TextAlignmentOptions.Center, "story.no_cases");
        Place(noCases, 60, 700, 960, 60);

        Wire(view, "_listPanel", list.gameObject);
        Wire(view, "_listHeader", listHeader);
        Wire(view, "_storyRoot", scroll.content);
        Wire(view, "_storyPrefab", storyCard);
        Wire(view, "_casePanel", cases.gameObject);
        Wire(view, "_caseHeader", caseHeader);
        Wire(view, "_cover", cover);
        Wire(view, "_storyName", storyName);
        WireArray(view, "_difficultyButtons", difficulty);
        Wire(view, "_tileRoot", tiles);
        Wire(view, "_tilePrefab", caseTile);
        Wire(view, "_noCases", noCases);
        return view;
    }

    private static StoryCardView BuildStoryCard()
    {
        RectTransform root = AddRect("StoryCardView", null);
        root.sizeDelta = new Vector2(1080, 500);
        root.gameObject.AddComponent<LayoutElement>().preferredHeight = 500;
        var view = root.gameObject.AddComponent<StoryCardView>();

        Image tab = AddImage("Tab", root, T.colors.folderDk, T.Ui("round_white"));
        Place(tab, 228, 0, 300, 66);
        TextMeshProUGUI name = AddText("Name", tab.transform, FontRole.Label, 26, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        AutoSize(name, 16, 26);
        Place(name, 22, 4, 270, 54);
        Image folder = AddImage("Folder", root, T.colors.folder, T.Ui("round_white"));
        Place(folder, 228, 48, 624, 440);
        Button button = MakeButton(folder);
        Image paper = AddImage("Paper", folder.transform, Color.white, T.Ui("card_flat"));
        Place(paper, 16, 16, 592, 408);

        Image cover = AddImage("Cover", paper.transform, Color.white);
        Place(cover, 20, 20, 552, 300);
        Image pill = AddImage("Progress", paper.transform, Color.white, T.Ui("card"));
        Place(pill, 412, 262, 150, 62);
        TextMeshProUGUI progress = AddText("Value", pill.transform, FontRole.Title, 30, T.colors.ink, TextAlignmentOptions.Center);
        Stretch(progress.rectTransform, 0, 6, 0, 0);

        RectTransform locked = AddRect("Lock", paper.transform);
        Place(locked, 20, 20, 552, 300);
        Color shade = T.colors.ink;
        shade.a = 0.55f;
        Image dim = AddImage("Shade", locked, shade);
        Stretch(dim.rectTransform);
        Image circle = AddImage("Circle", locked, T.colors.surface, T.Ui("circle_white"));
        Place(circle, 228, 102, 96, 96);
        Icon(circle.transform, "lock", 24, 22, 48, T.colors.ink);

        Image soonStamp = Stamp(paper.transform, "SoonStamp", 330, 44, 236, 62, "story.coming_soon_stamp", T.colors.accent, -8f);

        TextMeshProUGUI lockedText = AddText("LockedText", paper.transform, FontRole.BodyItalic, 30, T.colors.muted, TextAlignmentOptions.MidlineLeft);
        AutoSize(lockedText, 20, 30);
        Place(lockedText, 24, 336, 544, 56);

        Wire(view, "_button", button);
        Wire(view, "_name", name);
        Wire(view, "_cover", cover);
        Wire(view, "_lock", locked.gameObject);
        Wire(view, "_progress", progress);
        Wire(view, "_lockedText", lockedText);
        Wire(view, "_soonStamp", soonStamp.gameObject);
        return SavePrefab<StoryCardView>(root.gameObject, "StoryCardView");
    }

    private static CaseTileView BuildCaseTile()
    {
        Image root = AddImage("CaseTileView", null, Color.white, T.Ui("card"));
        root.rectTransform.sizeDelta = new Vector2(150, 150);
        Button button = MakeButton(root);
        var view = root.gameObject.AddComponent<CaseTileView>();

        Image folderTab = AddImage("FolderTab", root.transform, T.colors.folderDk, T.Ui("round_white"));
        folderTab.transform.SetAsFirstSibling();
        Place(folderTab, 20, -18, 60, 26);
        TextMeshProUGUI number = AddText("Number", root.transform, FontRole.Title, 70, T.colors.ink, TextAlignmentOptions.Center);
        Stretch(number.rectTransform, 0, 8, 0, 0);
        Image lockIcon = AddImage("Lock", root.transform, T.colors.muted, T.Icon("lock"));
        Place(lockIcon, 47, 44, 56, 56);

        Image check = AddImage("Check", root.transform, T.colors.green, T.Ui("circle_white"));
        Center(check.rectTransform, new Vector2(1f, 1f), new Vector2(-8f, -2f), new Vector2(50f, 50f));
        Image tick = AddImage("Icon", check.transform, Color.white, T.Icon("check"));
        Stretch(tick.rectTransform, 9, 9, 9, 9);

        Image next = AddImage("Next", root.transform, Color.white, T.Ui("tag"));
        Center(next.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(100f, 38f));
        TextMeshProUGUI nextText = AddText("Label", next.transform, FontRole.Label, 18, T.colors.surface, TextAlignmentOptions.Center, "caseselect.next");
        AutoSize(nextText, 14, 24);
        Stretch(nextText.rectTransform, 4, 0, 4, 0);

        Wire(view, "_button", button);
        Wire(view, "_background", root);
        Wire(view, "_number", number);
        Wire(view, "_check", check.gameObject);
        Wire(view, "_lock", lockIcon.gameObject);
        Wire(view, "_nextTag", next.gameObject);
        return SavePrefab<CaseTileView>(root.gameObject, "CaseTileView");
    }

    // ── S12 Stats ──
    // Header, then the sections in a vertical scroll (more stories make Performance taller).

    private static StatsPage BuildStats(RectTransform page)
    {
        var view = page.gameObject.AddComponent<StatsPage>();
        HeaderView header = Header(page, back: false, hints: true);
        ScrollRect scroll = AddScrollView("Sections", page);
        Stretch((RectTransform)scroll.transform, 0, 0, 0, 232); // below the heart timer under the header
        var column = scroll.content.GetComponent<VerticalLayoutGroup>();
        column.padding = new RectOffset(0, 0, 0, 120); // the selected tab's raised tile pokes 54 px above the bar

        // Overview: four figures with an icon each.
        RectTransform overview = Section(scroll.content, "Overview", "stats.overview", 310, out _);
        Image overviewCard = Card(overview, "Card", 60, 84, 960, 196, "card");
        (string icon, Color color, string key)[] figures =
        {
            ("badge", T.colors.ink, "stats.cases"), ("cal", T.colors.ink, "stats.days"),
            ("star", T.colors.ink, "stats.rank"), ("coin", T.colors.bulb, "stats.xp"),
        };
        var values = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++)
        {
            float x = 36 + i % 2 * 470, y = 18 + i / 2 * 86;
            Icon(overviewCard.transform, figures[i].icon, x, y + 16, 48, figures[i].color);
            values[i] = AddText("Value", overviewCard.transform, FontRole.Title, 42, T.colors.ink, TextAlignmentOptions.TopLeft);
            AutoSize(values[i], 24, 42);
            Place(values[i], x + 66, y, 360, 50);
            TextMeshProUGUI label = AddText("Label", overviewCard.transform, FontRole.Body, 28, T.colors.muted,
                TextAlignmentOptions.TopLeft, figures[i].key);
            AutoSize(label, 20, 28);
            Place(label, x + 66, y + 48, 380, 36);
        }

        // Play streak: current and best tiles, then this week Monday to Sunday.
        RectTransform streak = Section(scroll.content, "Streak", "stats.streak", 430, out _);
        Image streakCard = Card(streak, "Card", 60, 84, 960, 316, "card");
        TextMeshProUGUI current = StreakTile(streakCard.transform, 30, "stats.current");
        TextMeshProUGUI best = StreakTile(streakCard.transform, 490, "stats.best");
        var circles = new Object[7];
        var checks = new Object[7];
        var dayLabels = new Object[7];
        for (int i = 0; i < 7; i++)
        {
            Image circle = AddImage("Day" + i, streakCard.transform, T.colors.surface, T.Ui("circle_white"));
            Place(circle, 40 + i * 135, 190, 70, 70); // the row of 7 is centred in the 960 card
            CenterPivot(circle.rectTransform);
            Image ring = AddImage("Ring", circle.transform, T.colors.ink, T.Ui("ring_white"));
            Stretch(ring.rectTransform);
            Image check = Icon(circle.transform, "check", 17, 17, 36, Color.white);
            TextMeshProUGUI label = AddText("Label", streakCard.transform, FontRole.Label, 26, T.colors.ink, TextAlignmentOptions.Center);
            Place(label, 15 + i * 135, 264, 120, 34);
            circles[i] = circle;
            checks[i] = check.gameObject;
            dayLabels[i] = label;
        }

        // Play activity: one column per week, Monday at the top.
        int weeks = StatsPage.ActivityWeeks;
        const float cell = 36, step = 43;
        float gridWidth = weeks * step - (step - cell);
        float gridHeight = 7 * step - (step - cell);
        RectTransform activity = Section(scroll.content, "Activity", "stats.activity", 84 + gridHeight + 48 + 40, out _);
        Image activityCard = Card(activity, "Card", 60, 84, 960, gridHeight + 48, "card");
        var cells = new Object[weeks * 7];
        for (int w = 0; w < weeks; w++)
        for (int d = 0; d < 7; d++)
        {
            Image c = AddImage("Cell", activityCard.transform, T.colors.paper2);
            Place(c, (960 - gridWidth) / 2 + w * step, 24 + d * step, cell, cell);
            cells[w * 7 + d] = c;
        }

        // Performance: difficulty tabs, then one progress row per story (rows are made at runtime).
        RectTransform performance = Section(scroll.content, "Performance", "stats.performance", 400, out LayoutElement performanceSize);
        Image performanceCard = Card(performance, "Card", 60, 84, 960, 300, "card");
        string[] levels = { "difficulty.easy", "difficulty.medium", "difficulty.hard" };
        var buttons = new Object[3];
        for (int i = 0; i < 3; i++)
        {
            Button b = AddButton(performanceCard.transform, "Level" + i, 30 + i * 306, 24, 288, 80, "card");
            TextMeshProUGUI label = AddText("Label", b.transform, FontRole.BodyBold, 30, T.colors.ink, TextAlignmentOptions.Center, levels[i]);
            Stretch(label.rectTransform, 0, 6, 0, 0);
            buttons[i] = b;
        }
        StoryProgressRow template = BuildStoryRow(performanceCard.transform);

        Wire(view, "_header", header);
        WireArray(view, "_sections", new Object[] { overview, streak, activity, performance });
        Wire(view, "_cases", values[0]);
        Wire(view, "_days", values[1]);
        Wire(view, "_rank", values[2]);
        Wire(view, "_xp", values[3]);
        Wire(view, "_current", current);
        Wire(view, "_best", best);
        WireArray(view, "_weekCircles", circles);
        WireArray(view, "_weekChecks", checks);
        WireArray(view, "_weekLabels", dayLabels);
        WireArray(view, "_activity", cells);
        WireArray(view, "_difficultyButtons", buttons);
        Wire(view, "_rowRoot", performanceCard.rectTransform);
        Wire(view, "_rowTemplate", template);
        Wire(view, "_performance", performanceSize);
        Wire(view, "_performanceCard", performanceCard.rectTransform);
        return view;
    }

    // A Stats section: a title with the red underline; the caller adds the card below it.
    internal static RectTransform Section(Transform parent, string name, string titleKey, float height, out LayoutElement size)
    {
        RectTransform section = AddRect(name, parent);
        size = section.gameObject.AddComponent<LayoutElement>();
        size.preferredHeight = height;
        TextMeshProUGUI title = AddText("Title", section, FontRole.Title, 52, T.colors.ink, TextAlignmentOptions.TopLeft, titleKey);
        AutoSize(title, 30, 52);
        Place(title, 60, 4, 900, 64);
        Image underline = AddImage("Underline", section, T.colors.accent);
        Place(underline, 60, 68, 80, 6);
        return section;
    }

    private static TextMeshProUGUI StreakTile(Transform card, float x, string labelKey)
    {
        Image tile = Card(card, "Tile", x, 24, 440, 140, "card_paper2");
        TextMeshProUGUI label = AddText("Label", tile.transform, FontRole.Label, 26, T.colors.muted, TextAlignmentOptions.Top, labelKey);
        Place(label, 0, 12, 440, 34);
        TextMeshProUGUI value = AddText("Value", tile.transform, FontRole.Title, 72, T.colors.ink, TextAlignmentOptions.Top);
        Place(value, 0, 46, 440, 84);
        return value;
    }

    // Performance row template (inactive): story name, then an outlined bar with its count on top.
    private static StoryProgressRow BuildStoryRow(Transform card)
    {
        RectTransform row = AddRect("RowTemplate", card);
        Place(row, 0, 130, 960, 70);
        var view = row.gameObject.AddComponent<StoryProgressRow>();
        TextMeshProUGUI name = AddText("Name", row, FontRole.BodyBold, 30, T.colors.ink, TextAlignmentOptions.MidlineLeft);
        AutoSize(name, 18, 30);
        Place(name, 30, 0, 330, 60);
        Image outline = AddImage("Bar", row, T.colors.ink, T.Ui("round_white"));
        Place(outline, 360, 4, 470, 52);
        Button plot = AddButton(row, "Plot", 850, -2, 80, 64, "card");
        Icon(plot.transform, "book", 18, 12, 44, T.colors.ink);
        Image track = AddImage("Track", outline.transform, T.colors.paper2, T.Ui("round_white"));
        Stretch(track.rectTransform, 3, 3, 3, 3);
        Image fill = AddImage("Fill", track.transform, T.colors.sel, T.Ui("round_white"));
        RectTransform f = fill.rectTransform;
        f.anchorMin = Vector2.zero;
        f.anchorMax = new Vector2(0.5f, 1f);
        f.offsetMin = f.offsetMax = Vector2.zero;
        TextMeshProUGUI count = AddText("Count", outline.transform, FontRole.BodyBold, 29, T.colors.ink, TextAlignmentOptions.Center);
        Stretch(count.rectTransform, 0, 2, 0, 0);
        Wire(view, "_name", name);
        Wire(view, "_fill", f);
        Wire(view, "_count", count);
        Wire(view, "_plot", plot);
        return view;
    }

    // ── Bottom bar ──
    // Five equal tabs. One raised yellow tile (the selector) sits behind the selected tab and slides between them;
    // the selected tab's icon and label lift onto it (owner's request 2026-10-15: every tab rises like HOME).

    private const float SlotWidth = 216f;

    private static NavBar BuildNavBar(RectTransform root, RectTransform[] pages, CanvasGroup[] groups)
    {
        RectTransform bar = AddRect("NavBar", root);
        bar.anchorMin = new Vector2(0f, 0f);
        bar.anchorMax = new Vector2(1f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.sizeDelta = new Vector2(0f, BarHeight);
        bar.anchoredPosition = Vector2.zero;
        Image background = AddImage("Background", bar, T.colors.ink);
        background.raycastTarget = true;
        Stretch(background.rectTransform);
        var nav = bar.gameObject.AddComponent<NavBar>();

        // Raised tile: pokes 54 px above the bar, like the HOME tile in the skin.
        Image selector = AddImage("Selector", bar, T.colors.sel, T.Ui("card_white"));
        RectTransform sel = selector.rectTransform;
        sel.anchorMin = sel.anchorMax = new Vector2(0f, 1f);
        sel.pivot = new Vector2(0.5f, 1f);
        sel.sizeDelta = new Vector2(200f, 196f + ShadowOf("card_white"));
        sel.anchoredPosition = new Vector2(SlotWidth * 2.5f, 54f);

        (string icon, string key)[] defs = { ("stats", "nav.stats"), ("book", "nav.story"), ("home", "nav.home"), ("cal", "nav.daily"), ("bag", "nav.shop") };
        var so = new SerializedObject(nav);
        SerializedProperty list = Require(so, "_tabs");
        list.arraySize = defs.Length;
        for (int i = 0; i < defs.Length; i++)
        {
            Image slot = AddImage("Tab_" + defs[i].icon, bar, Color.clear);
            RectTransform r = slot.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(SlotWidth, BarHeight);
            r.anchoredPosition = new Vector2(SlotWidth * (i + 0.5f), 0f);
            Button button = MakeButton(slot, press: false);

            RectTransform content = AddRect("Content", slot.transform);
            Center(content, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotWidth, 150f));
            Image icon = Icon(content, defs[i].icon, 78, 14, 60, T.colors.surface);
            CenterPivot(icon.rectTransform); // bounces in place
            TextMeshProUGUI label = AddText("Label", content, FontRole.BodyBold, 26, T.colors.surface, TextAlignmentOptions.Center, defs[i].key);
            AutoSize(label, 16, 26);
            Place(label, 8, 86, SlotWidth - 16, 40);

            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("Button").objectReferenceValue = button;
            e.FindPropertyRelative("Page").objectReferenceValue = pages[i];
            e.FindPropertyRelative("Group").objectReferenceValue = groups[i];
            e.FindPropertyRelative("Content").objectReferenceValue = content;
            SerializedProperty tinted = e.FindPropertyRelative("Tinted");
            tinted.arraySize = 2;
            tinted.GetArrayElementAtIndex(0).objectReferenceValue = icon;
            tinted.GetArrayElementAtIndex(1).objectReferenceValue = label;
        }
        Require(so, "_selector").objectReferenceValue = sel;
        Require(so, "_tintOff").colorValue = T.colors.surface;
        Require(so, "_tintOn").colorValue = T.colors.ink;
        so.ApplyModifiedPropertiesWithoutUndo();
        return nav;
    }
}
