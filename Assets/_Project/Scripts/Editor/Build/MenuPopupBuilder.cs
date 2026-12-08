using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UiKit;

// S14 Settings and S07 No hints left (bottom sheets), S08 Hearts and S21 Daily reward (popups).
public static class MenuPopupBuilder
{
    public static SettingsWindow BuildSettings()
    {
        RectTransform root = AddRect("SettingsWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<SettingsWindow>();

        Button close = Dim(root);

        Image sheet = AddImage("Sheet", root, Color.white, T.Ui("sheet"));
        RectTransform s = sheet.rectTransform;
        s.anchorMin = new Vector2(0f, 0f);
        s.anchorMax = new Vector2(1f, 0f);
        s.pivot = new Vector2(0.5f, 0f);
        s.sizeDelta = new Vector2(0f, 1820f);
        s.anchoredPosition = new Vector2(0f, -10f);
        sheet.raycastTarget = true; // taps on the sheet do not close it
        Image handle = AddImage("Handle", sheet.transform, T.colors.line, T.Ui("pill_white"));
        Place(handle, 480, 22, 120, 10);

        TextMeshProUGUI title = AddText("Title", sheet.transform, FontRole.Title, 60, T.colors.ink, TextAlignmentOptions.TopLeft, "settings.title");
        Place(title, 60, 60, 800, 80);
        Image underline = AddImage("Underline", sheet.transform, T.colors.accent);
        Place(underline, 60, 142, 64, 6);

        Section(sheet.transform, 200, "settings.preferences");
        Button language = Row(sheet.transform, 240, "globe", "settings.language", out RectTransform languageRight);
        TextMeshProUGUI languageValue = AddText("Value", languageRight, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.MidlineRight);
        Place(languageValue, 0, 0, 240, 96);
        ToggleView sound = Toggle(sheet.transform, 362, "speaker", "settings.sound");
        ToggleView haptics = Toggle(sheet.transform, 484, "vibrate", "settings.haptics");
        ToggleView autoMark = Toggle(sheet.transform, 606, "xmark", "settings.automark");

        Section(sheet.transform, 750, "settings.learn");
        Button howToPlay = Row(sheet.transform, 790, "question", "settings.how_to_play", out _);
        Button tutorial = Row(sheet.transform, 912, "book", "settings.tutorial", out _);

        Section(sheet.transform, 1056, "settings.upgrade");
        Button removeAdsRow = Row(sheet.transform, 1096, "noads", "settings.remove_ads", out RectTransform removeAdsRight, chevron: false);
        TextMeshProUGUI removeAdsPrice = AddText("Value", removeAdsRight, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.MidlineRight);
        Place(removeAdsPrice, 0, 0, 240, 96);
        ProductButton removeAds = ShopPageBuilder.Product(removeAdsRow.gameObject, ShopCatalog.RemoveAdsId, removeAdsRow, removeAdsPrice,
            ownedKey: "settings.owned");
        Button restore = Row(sheet.transform, 1218, "refresh", "settings.restore", out RectTransform restoreRight);
        TextMeshProUGUI restoreValue = AddText("Value", restoreRight, FontRole.Body, 28, T.colors.muted, TextAlignmentOptions.MidlineRight);
        AutoSize(restoreValue, 18, 28);
        Place(restoreValue, 0, 0, 230, 96);

        Section(sheet.transform, 1362, "settings.about");
        Row(sheet.transform, 1402, "info", "settings.version", out RectTransform versionRight, chevron: false, button: false);
        TextMeshProUGUI version = AddText("Value", versionRight, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.MidlineRight);
        Place(version, 0, 0, 240, 96);

        WireWindow(window, UiName.Settings, UiLayer.Popup, group, s, UiAnimationType.Fade);
        Wire(window, "_close", close);
        Wire(window, "_language", language);
        Wire(window, "_languageValue", languageValue);
        Wire(window, "_sound", sound);
        Wire(window, "_haptics", haptics);
        Wire(window, "_autoMark", autoMark);
        Wire(window, "_howToPlay", howToPlay);
        Wire(window, "_tutorial", tutorial);
        Wire(window, "_removeAds", removeAds);
        Wire(window, "_restore", restore);
        Wire(window, "_restoreValue", restoreValue);
        Wire(window, "_version", version);
        return SavePrefab<SettingsWindow>(root.gameObject, "SettingsWindow");
    }

    // S08: hearts popup (Skin A "S08 Hết tim"): countdown, rewarded ad, then refill and unlimited packs.
    public static HeartsWindow BuildHearts()
    {
        RectTransform root = AddRect("HeartsWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<HeartsWindow>();
        Dim(root).interactable = false;

        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Center(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 1110));
        Transform p = panel.transform;
        TextMeshProUGUI title = AddText("Title", p, FontRole.Title, 56, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(title, 30, 56);
        Place(title, 20, 40, 920, 76);
        Image underline = AddImage("Underline", p, T.colors.accent);
        Place(underline, 440, 124, 80, 6);
        Button closeX = IconButton(p, "CloseX", 886, -26, 96, "close");

        Image circle = AddImage("HeartCircle", p, T.colors.paper2, T.Ui("circle_white"));
        Place(circle, 400, 164, 160, 160);
        Image ring = AddImage("Ring", circle.transform, T.colors.ink, T.Ui("ring_white"));
        Stretch(ring.rectTransform);
        Icon(circle.transform, "heart", 44, 26, 72, T.colors.heart);
        TextMeshProUGUI count = AddText("Count", circle.transform, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.Center);
        Place(count, 0, 96, 160, 50);

        TextMeshProUGUI next = AddText("Next", p, FontRole.Title, 46, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(next, 28, 46);
        Place(next, 40, 350, 880, 64);
        TextMeshProUGUI full = AddText("Full", p, FontRole.Body, 28, T.colors.muted, TextAlignmentOptions.Center);
        Place(full, 40, 418, 880, 40);

        Button ad = AddButton(p, "Ad", 60, 490, 840, 110, "btn_primary");
        Icon(ad.transform, "tv", 30, 30, 50, T.colors.sel);
        TextMeshProUGUI adLabel = AddText("Label", ad.transform, FontRole.Title, 40, T.colors.surface, TextAlignmentOptions.MidlineLeft, "hearts.ad");
        AutoSize(adLabel, 24, 40);
        Place(adLabel, 100, 0, 460, 110);
        TextMeshProUGUI adsLeft = AddText("AdsLeft", ad.transform, FontRole.Body, 26, T.colors.surface, TextAlignmentOptions.MidlineRight);
        Place(adsLeft, 560, 0, 250, 110);

        var catalog = new ShopCatalog(System.Array.Empty<StoryData>());
        string[] packKeys = { "hearts.refill", "hearts.unlimited_1h", "hearts.unlimited_24h" };
        var packs = new Object[catalog.HeartPacks.Count];
        for (int i = 0; i < packs.Length; i++)
            packs[i] = PackRow(p, catalog.HeartPacks[i], 60, 624 + i * 110, 840, 96, packKeys[i], null, i == packs.Length - 1);

        Button close = AddButton(p, "Close", 280, 960, 400, 96, "btn_secondary");
        TextMeshProUGUI closeLabel = AddText("Label", close.transform, FontRole.BodyBold, 32, T.colors.ink, TextAlignmentOptions.Center, "hearts.close");
        Stretch(closeLabel.rectTransform, 0, 6, 0, 0);

        WireWindow(window, UiName.Hearts, UiLayer.Popup, group, panel.rectTransform, UiAnimationType.Scale);
        Wire(window, "_title", title);
        Wire(window, "_count", count);
        Wire(window, "_next", next);
        Wire(window, "_full", full);
        Wire(window, "_ad", ad);
        Wire(window, "_adsLeft", adsLeft);
        WireArray(window, "_packs", packs);
        Wire(window, "_close", close);
        Wire(window, "_closeX", closeX);
        return SavePrefab<HeartsWindow>(root.gameObject, "HeartsWindow");
    }

    // S07: no hints left (Skin A frame "S07 Hết hint"): rewarded ad, then the three smallest hint packs.
    public static HintsWindow BuildHints()
    {
        RectTransform root = AddRect("HintsWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<HintsWindow>();
        Button dim = Dim(root);

        Image sheet = AddImage("Sheet", root, Color.white, T.Ui("sheet"));
        RectTransform s = sheet.rectTransform;
        s.anchorMin = new Vector2(0f, 0f);
        s.anchorMax = new Vector2(1f, 0f);
        s.pivot = new Vector2(0.5f, 0f);
        s.sizeDelta = new Vector2(0f, 1010f);
        s.anchoredPosition = new Vector2(0f, -10f);
        sheet.raycastTarget = true; // taps on the sheet do not close it
        Image handle = AddImage("Handle", sheet.transform, T.colors.line, T.Ui("pill_white"));
        Place(handle, 480, 22, 120, 10);

        TextMeshProUGUI title = AddText("Title", sheet.transform, FontRole.Title, 64, T.colors.ink, TextAlignmentOptions.Center, "hints.title");
        AutoSize(title, 36, 64);
        Place(title, 40, 70, 1000, 84);
        TextMeshProUGUI body = AddText("Body", sheet.transform, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.Center, "hints.body");
        AutoSize(body, 20, 30);
        Place(body, 60, 166, 960, 44);

        Button ad = AddButton(sheet.transform, "Ad", 60, 250, 960, 120, "btn_primary");
        Icon(ad.transform, "tv", 36, 32, 50, T.colors.sel);
        TextMeshProUGUI adLabel = AddText("Label", ad.transform, FontRole.Title, 40, T.colors.surface, TextAlignmentOptions.MidlineLeft, "hints.ad");
        AutoSize(adLabel, 24, 40);
        Place(adLabel, 106, 0, 440, 114);
        TextMeshProUGUI adNote = AddText("Note", ad.transform, FontRole.Body, 28, T.colors.surface, TextAlignmentOptions.MidlineRight); // HintsWindow fills it
        AutoSize(adNote, 18, 28);
        Place(adNote, 560, 0, 366, 114);

        TextMeshProUGUI orBuy = AddText("OrBuy", sheet.transform, FontRole.Body, 28, T.colors.muted, TextAlignmentOptions.Center, "hints.or_buy");
        Place(orBuy, 60, 392, 960, 44);
        var catalog = new ShopCatalog(System.Array.Empty<StoryData>());
        var packs = new Object[3];
        for (int i = 0; i < packs.Length; i++)
            packs[i] = PackRow(sheet.transform, catalog.HintPacks[i], 60, 450 + i * 140, 960, 112, null, "bulb", false);

        Button notNow = AddButton(sheet.transform, "NotNow", 340, 880, 400, 96, "btn_secondary");
        TextMeshProUGUI notNowLabel = AddText("Label", notNow.transform, FontRole.BodyBold, 32, T.colors.ink, TextAlignmentOptions.Center, "hints.not_now");
        Stretch(notNowLabel.rectTransform, 0, 6, 0, 0);

        WireWindow(window, UiName.Hints, UiLayer.Popup, group, s, UiAnimationType.Fade);
        Wire(window, "_ad", ad);
        Wire(window, "_adNote", adNote);
        WireArray(window, "_packs", packs);
        Wire(window, "_notNow", notNow);
        Wire(window, "_dim", dim);
        return SavePrefab<HintsWindow>(root.gameObject, "HintsWindow");
    }

    // S21: Daily complete (Skin A "S21 Popup quà Daily"), over the Solved screen.
    public static DailyRewardWindow BuildDailyReward()
    {
        RectTransform root = AddRect("DailyRewardWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<DailyRewardWindow>();
        Dim(root).interactable = false;

        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Center(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 1000));
        Transform p = panel.transform;
        TextMeshProUGUI title = AddText("Title", p, FontRole.Title, 60, T.colors.ink, TextAlignmentOptions.Center, "daily.reward_title");
        AutoSize(title, 32, 60);
        Place(title, 20, 50, 920, 84);
        CenterPivot(title.rectTransform);
        Image underline = AddImage("Underline", p, T.colors.accent);
        Place(underline, 440, 140, 80, 6);
        TextMeshProUGUI day = AddText("Day", p, FontRole.Label, 28, T.colors.muted, TextAlignmentOptions.Center);
        Place(day, 20, 166, 920, 40);

        // Paper sunburst behind the reward circles; the window turns it.
        Color rayColor = T.colors.sel;
        rayColor.a = 0.6f;
        Image rays = AddImage("Rays", p, rayColor, T.Ui("fx_rays"));
        rays.preserveAspect = true;
        Center(rays.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -355f), new Vector2(640, 640));
        rays.transform.SetAsFirstSibling(); // under the title and the rewards

        RectTransform hint = RewardItem(p, "HintItem", T.colors.paper2, "bulb", T.colors.bulb, out TextMeshProUGUI hintText);
        RectTransform unlimited = RewardItem(p, "UnlimitedItem", T.colors.accent, "infinity", T.colors.surface, out TextMeshProUGUI unlimitedText);
        unlimited.anchoredPosition = new Vector2(190f, unlimited.anchoredPosition.y);

        TextMeshProUGUI note = AddText("Note", p, FontRole.BodyItalic, 28, T.colors.muted, TextAlignmentOptions.Center);
        AutoSize(note, 18, 28);
        Place(note, 40, 600, 880, 50);

        Button claim = AddButton(p, "Claim", 180, 800, 600, 110, "btn_gold");
        TextMeshProUGUI claimLabel = AddText("Label", claim.transform, FontRole.Title, 48, T.colors.ink, TextAlignmentOptions.Center, "daily.claim");
        AutoSize(claimLabel, 26, 48);
        Stretch(claimLabel.rectTransform, 8, 6, 8, 0);

        BurstView burst = AddBurst(root);

        WireWindow(window, UiName.DailyReward, UiLayer.Popup, group, panel.rectTransform, UiAnimationType.Scale);
        Wire(window, "_title", title);
        Wire(window, "_day", day);
        Wire(window, "_rays", rays.rectTransform);
        Wire(window, "_burst", burst);
        Wire(window, "_hintItem", hint);
        Wire(window, "_hintText", hintText);
        Wire(window, "_unlimitedItem", unlimited);
        Wire(window, "_unlimitedText", unlimitedText);
        Wire(window, "_note", note);
        Wire(window, "_claim", claim);
        return SavePrefab<DailyRewardWindow>(root.gameObject, "DailyRewardWindow");
    }

    // S23: rank up (Skin A "S23 Popup lên rank"), queued over the Solved screen.
    public static RankUpWindow BuildRankUp()
    {
        RectTransform root = AddRect("RankUpWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<RankUpWindow>();
        Dim(root).interactable = false;

        Image panel = AddImage("Panel", root, Color.white, T.Ui("popup"));
        Center(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960, 860));
        Transform p = panel.transform;
        TextMeshProUGUI title = AddText("Title", p, FontRole.Title, 60, T.colors.ink, TextAlignmentOptions.Center, "rankup.title");
        AutoSize(title, 32, 60);
        Place(title, 20, 50, 920, 84);
        Image underline = AddImage("Underline", p, T.colors.accent);
        Place(underline, 440, 140, 80, 6);

        // Badge: ink disc in a gold ring, gold shield.
        Image badge = AddImage("Badge", p, T.colors.sel, T.Ui("circle_white"));
        Place(badge, 345, 180, 270, 270);
        CenterPivot(badge.rectTransform);
        Image disc = AddImage("Disc", badge.transform, T.colors.ink, T.Ui("circle_white"));
        Stretch(disc.rectTransform, 14, 14, 14, 14);
        Icon(badge.transform, "badge", 60, 60, 150, T.colors.sel);

        TextMeshProUGUI rank = AddText("Rank", p, FontRole.Title, 72, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(rank, 36, 72);
        Place(rank, 40, 480, 880, 96);
        CenterPivot(rank.rectTransform);
        TextMeshProUGUI next = AddText("Next", p, FontRole.Body, 30, T.colors.muted, TextAlignmentOptions.Center);
        AutoSize(next, 18, 30);
        Place(next, 40, 580, 880, 44);

        Button ok = AddButton(p, "Ok", 240, 680, 480, 110, "btn_primary");
        TextMeshProUGUI okLabel = AddText("Label", ok.transform, FontRole.Title, 48, T.colors.surface, TextAlignmentOptions.Center, "rankup.ok");
        Stretch(okLabel.rectTransform, 8, 6, 8, 0);

        BurstView burst = AddBurst(root);

        WireWindow(window, UiName.RankUp, UiLayer.Popup, group, panel.rectTransform, UiAnimationType.Scale);
        Wire(window, "_badge", badge.rectTransform);
        Wire(window, "_rank", rank);
        Wire(window, "_next", next);
        Wire(window, "_ok", ok);
        Wire(window, "_burst", burst);
        return SavePrefab<RankUpWindow>(root.gameObject, "RankUpWindow");
    }

    // A reward circle with its caption, centred on the panel; the window slides it sideways when there are two.
    private static RectTransform RewardItem(Transform parent, string name, Color circleColor, string icon, Color iconColor,
        out TextMeshProUGUI caption)
    {
        RectTransform item = AddRect(name, parent);
        Center(item, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(340, 300));
        Image circle = AddImage("Circle", item, circleColor, T.Ui("circle_white"));
        Place(circle, 65, 0, 210, 210);
        Image ring = AddImage("Ring", circle.transform, T.colors.ink, T.Ui("ring_white"));
        Stretch(ring.rectTransform);
        Icon(circle.transform, icon, 50, 50, 110, iconColor);
        caption = AddText("Caption", item, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.Center);
        AutoSize(caption, 22, 40);
        Place(caption, 0, 226, 340, 60);
        return item;
    }

    // Full-screen ink veil over the screen underneath; also a button so a tap outside can close the popup.
    // Test ad (no Figma frame: PreviewAdService's stand-in for a real ad). Ink screen, what kind of ad and where, a countdown,
    // then Close; a rewarded one also has Skip (no reward) until the countdown ends.
    public static AdPreviewWindow BuildAdPreview()
    {
        RectTransform root = AddRect("AdPreviewWindow", null);
        root.sizeDelta = new Vector2(1080, 1920);
        var group = root.gameObject.AddComponent<CanvasGroup>();
        var window = root.gameObject.AddComponent<AdPreviewWindow>();
        Image background = AddImage("Background", root, T.colors.ink);
        background.raycastTarget = true; // nothing underneath takes taps while the ad is up
        Stretch(background.rectTransform);

        TextMeshProUGUI title = AddText("Title", root, FontRole.Title, 80, T.colors.surface, TextAlignmentOptions.Center, "ad.title");
        AutoSize(title, 40, 80);
        Place(title, 60, 640, 960, 110);
        TextMeshProUGUI kind = AddText("Kind", root, FontRole.Body, 36, T.colors.sel, TextAlignmentOptions.Center);
        AutoSize(kind, 22, 36);
        Place(kind, 60, 760, 960, 56);
        TextMeshProUGUI countdown = AddText("Countdown", root, FontRole.Title, 180, T.colors.surface, TextAlignmentOptions.Center);
        Place(countdown, 0, 860, 1080, 240);
        TextMeshProUGUI note = AddText("Note", root, FontRole.BodyItalic, 28, T.colors.line, TextAlignmentOptions.Center, "ad.note");
        note.textWrappingMode = TextWrappingModes.Normal;
        Place(note, 120, 1140, 840, 90);

        Button close = AddButton(root, "Close", 290, 1400, 500, 110, "btn_gold");
        TextMeshProUGUI closeLabel = AddText("Label", close.transform, FontRole.Title, 44, T.colors.ink, TextAlignmentOptions.Center, "ad.close");
        Stretch(closeLabel.rectTransform, 8, 6, 8, 0);
        Button skip = AddButton(root, "Skip", 600, 90, 440, 84, "btn_secondary");
        TextMeshProUGUI skipLabel = AddText("Label", skip.transform, FontRole.BodyBold, 28, T.colors.ink, TextAlignmentOptions.Center, "ad.skip");
        AutoSize(skipLabel, 16, 28);
        Stretch(skipLabel.rectTransform, 10, 6, 10, 0);

        WireWindow(window, UiName.AdPreview, UiLayer.Popup, group, null, UiAnimationType.Fade);
        Wire(window, "_kind", kind);
        Wire(window, "_countdown", countdown);
        Wire(window, "_close", close);
        Wire(window, "_skip", skip);
        return SavePrefab<AdPreviewWindow>(root.gameObject, "AdPreviewWindow");
    }

    // A product row (S07 hint packs, S08 heart packs): label on the left (a string key, or the pack's count, HINTS and
    // badge when labelKey is null), price on the right. paper2: the darker paper the skin gives the last row.
    private static ProductButton PackRow(Transform parent, ProductDef product, float x, float y, float w, float h,
        string labelKey, string icon, bool paper2)
    {
        Image card = Card(parent, "Pack_" + product.Id, x, y, w, h, paper2 || product.Badge == ProductBadge.BestValue ? "card_paper2" : "card");
        Button b = MakeButton(card);
        float left = 30;
        if (icon != null)
        {
            Icon(card.transform, icon, 30, (h - 46) / 2, 46, T.colors.bulb);
            left = 96;
        }
        if (labelKey != null)
        {
            TextMeshProUGUI label = AddText("Label", card.transform, FontRole.BodyBold, 32, T.colors.ink, TextAlignmentOptions.MidlineLeft, labelKey);
            AutoSize(label, 20, 32);
            Place(label, left, 0, w - left - 220, h);
        }
        else
        {
            // Count, word and badge side by side, each as wide as its text.
            RectTransform line = AddRect("Line", card.transform);
            Place(line, left, 0, w - left - 220, h);
            var row = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 14;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = false;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            TextMeshProUGUI count = AddText("Count", line, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.MidlineLeft);
            count.text = product.Hints.ToString();
            count.rectTransform.sizeDelta = new Vector2(80, h);
            TextMeshProUGUI word = AddText("Word", line, FontRole.Title, 40, T.colors.ink, TextAlignmentOptions.MidlineLeft, "hints.word");
            word.rectTransform.sizeDelta = new Vector2(160, h);
            Image badge = ShopPageBuilder.Badge(line, product.Badge, 23);
            if (badge != null)
            {
                var pad = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
                pad.padding = new RectOffset(10, 10, 0, 0);
                pad.childAlignment = TextAnchor.MiddleCenter;
                pad.childControlWidth = true;
                pad.childControlHeight = false;
                pad.childForceExpandWidth = pad.childForceExpandHeight = false;
            }
        }
        TextMeshProUGUI price = AddText("Price", card.transform, FontRole.Title, 38, T.colors.ink, TextAlignmentOptions.MidlineRight);
        AutoSize(price, 22, 38);
        Place(price, w - 220, 0, 190, h);
        return ShopPageBuilder.Product(card.gameObject, product.Id, b, price);
    }

    public static Button Dim(RectTransform root)
    {
        Color c = T.colors.ink;
        c.a = 0.78f;
        Image dim = AddImage("Dim", root, c);
        Stretch(dim.rectTransform);
        return MakeButton(dim, press: false);
    }

    // x and w: the row's left edge and width inside the parent (the full-width sheet by default; the in-game menu
    // popup is narrower).
    public static void Section(Transform parent, float y, string key, float x = 60f)
    {
        TextMeshProUGUI label = AddText("Section", parent, FontRole.Label, 27, T.colors.muted, TextAlignmentOptions.MidlineLeft, key);
        label.characterSpacing = 6;
        Place(label, x, y - 4, 700, 38);
    }

    // A settings row: round icon, label, and a right-hand area for a value, a switch or a chevron.
    public static Button Row(Transform parent, float y, string icon, string key, out RectTransform right,
        bool chevron = true, bool button = true, float x = 60f, float w = 960f)
    {
        Image card = Card(parent, "Row_" + key, x, y, w, 96, "card");
        Button b = button ? MakeButton(card, press: false) : null;
        Image circle = AddImage("IconRing", card.transform, T.colors.ink, T.Ui("ring_white"));
        Place(circle, 22, 20, 56, 56);
        Icon(circle.transform, icon, 12, 12, 32, T.colors.ink);
        TextMeshProUGUI label = AddText("Label", card.transform, FontRole.BodyBold, 32, T.colors.ink, TextAlignmentOptions.MidlineLeft, key);
        AutoSize(label, 20, 32);
        Place(label, 100, 0, w - 400, 96);
        right = AddRect("Right", card.transform);
        Place(right, w - (chevron ? 310 : 270), 0, 240, 96);
        if (chevron) Icon(card.transform, "chevR", w - 60, 32, 32, T.colors.muted);
        return b;
    }

    public static ToggleView Toggle(Transform parent, float y, string icon, string key, float x = 60f, float w = 960f)
    {
        Row(parent, y, icon, key, out RectTransform right, chevron: false, button: false, x: x, w: w);
        Image track = AddImage("Toggle", right, T.colors.ink, T.Ui("pill_white"));
        Place(track, 120, 22, 96, 52);
        Button button = MakeButton(track, press: false);
        Image knob = AddImage("Knob", track.transform, T.colors.sel, T.Ui("circle_white"));
        Center(knob.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(22f, 0f), new Vector2(40, 40));

        var view = track.gameObject.AddComponent<ToggleView>();
        Wire(view, "_button", button);
        Wire(view, "_track", track);
        Wire(view, "_knob", knob);
        SetColor(view, "_trackOn", T.colors.ink);
        SetColor(view, "_trackOff", T.colors.line);
        SetColor(view, "_knobOn", T.colors.sel);
        SetColor(view, "_knobOff", T.colors.surface);
        return view;
    }

    private static void SetColor(Object target, string field, Color value)
    {
        var so = new UnityEditor.SerializedObject(target);
        Require(so, field).colorValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
